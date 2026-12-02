using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class dashFuego : PoderElemental
{
    [Header("Dash")]
    [SerializeField] private float fuerzaDash = 30f;     // velocidad
    [SerializeField] private float duracionDash = 0.35f;

    [Header("Golpe")]
    [SerializeField] private float radioGolpe = 1.2f;
    [SerializeField] private float fuerzaEmpuje = 14f;
    [SerializeField] private float fuerzaArriba = 4f;
    [SerializeField] private float tiempoAturdido = 1.5f;
    [Tooltip("Déjalo en Everything: quién se quema lo deciden los tags de abajo")]
    [SerializeField] private LayerMask capasGolpe = ~0;
    [Tooltip("Solo lo que tenga uno de estos tags recibe el golpe y se queda ardiendo")]
    [SerializeField] private string[] tagsQuemables = { "Player", "Roca" };

    [Header("Efectos")]
    [SerializeField] private GameObject particulasFuegoPrefab; // llamas sobre el atacante durante el dash
    [SerializeField] private GameObject impactoFuegoPrefab;    // explosioncita donde golpea
    [SerializeField] private GameObject quemaduraPrefab;       // llamas que se quedan en lo golpeado
    [SerializeField] private float tiempoQuemaduraObjetos = 2f;   // cuánto arden los objetos
    [SerializeField] private float tiempoQuemaduraJugadores = 2.5f; // cuánto arden los jugadores (mínimo lo que dura el aturdimiento)
    [Tooltip("Si está marcado, el fuego crece o se encoge según el tamaño de lo golpeado")]
    [SerializeField] private bool quemaduraSegunTamano = true;
    [Tooltip("Tamaño (radio aproximado) de un objeto que arde con el prefab a tamaño normal; 0.6 ? un jugador")]
    [SerializeField] private float radioReferencia = 0.6f;
    [SerializeField] private Vector2 escalaQuemaduraMinMax = new Vector2(0.6f, 3f);

    [Header("Sonido (Audio Source 2D en la skin de fuego)")]
    [SerializeField] private AudioSource fuenteAudio;
    [SerializeField] private AudioClip sonidoDash; 
    [SerializeField] private AudioClip vozDash;

    [SerializeField] private AudioClip sonidoImpacto;

    [Header("Transformación")]
    [SerializeField] private bool ocultarPersonaje = true;   // el personaje "se convierte" en la bola de fuego
    private Renderer[] cuerpo;
    private bool[] estabaVisible;

    private Diamante diamante;
    private GameObject llamas;
    private bool gravedadOriginal = true;
    private bool enDash = false;

    protected override void Awake()
    {
        base.Awake();
        diamante = FindAnyObjectByType<Diamante>();

        // Guarda los renderers del modelo de esta skin para poder ocultarlos durante el dash
        cuerpo = GetComponentsInChildren<Renderer>(true);
        estabaVisible = new bool[cuerpo.Length];
    }

    protected override IEnumerator Ejecutar()
    {
        enDash = true;
        jugador.BloquearMovimiento(true);
        jugador.AnimacionTrigger("dash");

        if (fuenteAudio != null && sonidoDash != null && vozDash != null)
            fuenteAudio.PlayOneShot(sonidoDash);
            fuenteAudio.PlayOneShot(vozDash);

        if (particulasFuegoPrefab != null)
            llamas = Instantiate(particulasFuegoPrefab, jugador.transform.position,
                                 jugador.transform.rotation, jugador.transform);

        if (ocultarPersonaje) MostrarCuerpo(false);

        Vector3 direccion = jugador.DireccionInput();
        rb.MoveRotation(Quaternion.LookRotation(direccion, Vector3.up));

        // Vuela en línea recta: sin gravedad durante el dash
        gravedadOriginal = rb.useGravity;
        rb.useGravity = false;

        var golpeados = new HashSet<Transform>(); // cada cosa recibe un solo golpe por dash
        float t = 0f;
        while (t < duracionDash)
        {
            rb.linearVelocity = direccion * fuerzaDash;
            Golpear(direccion, golpeados);

            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
        }

        rb.linearVelocity = direccion * jugador.speed; // sale sin frenazo
        Terminar();
    }

    private void Golpear(Vector3 direccion, HashSet<Transform> golpeados)
    {
        Collider[] tocados = Physics.OverlapSphere(
            jugador.transform.position + Vector3.up * 0.5f, radioGolpe, capasGolpe,
            QueryTriggerInteraction.Ignore);

        foreach (Collider col in tocados)
        {
            // Ignora al propio atacante (su Rigidbody y cualquier collider de sus skins)
            if (col.attachedRigidbody == rb || col.transform.IsChildOf(jugador.transform)) continue;

            Rigidbody otro = col.attachedRigidbody;
            Transform objetivo = otro != null ? otro.transform : col.transform;

            // Solo afecta a lo que tenga un tag de la lista (Player, Roca...)
            if (!TieneTagQuemable(col.transform) && !TieneTagQuemable(objetivo)) continue;

            if (golpeados.Contains(objetivo)) continue;
            golpeados.Add(objetivo);

            Vector3 lateral = objetivo.position - jugador.transform.position;
            lateral.y = 0f;
            Vector3 dirEmpuje = (direccion + lateral.normalized * 0.5f).normalized;
            Vector3 fuerza = dirEmpuje * fuerzaEmpuje + Vector3.up * fuerzaArriba;

            float tiempoQuemadura = tiempoQuemaduraObjetos;

            if (objetivo.TryGetComponent(out movePlayer victima))
            {
                // Es un jugador: suelta la gema, sale volando y queda aturdido
                if (victima.condiamante && diamante != null)
                    diamante.soltardiamante();

                victima.RecibirEmpuje(fuerza, tiempoAturdido);

                if (victima.TryGetComponent(out StunSystem stun))
                    stun.AplicarStun(tiempoAturdido);

                tiempoQuemadura = Mathf.Max(tiempoQuemaduraJugadores, tiempoAturdido);
            }
            else if (otro != null && !otro.isKinematic)
            {
                // Objeto con física: lo empuja
                otro.AddForce(fuerza, ForceMode.VelocityChange);
            }
            // Objetos sin Rigidbody (rocas, árboles...): no se mueven, pero sí se queman

            // Llamas que se quedan pegadas a lo golpeado
            if (quemaduraPrefab != null)
            {
                Vector3 centro = col.bounds.center;
                GameObject quemadura = Instantiate(quemaduraPrefab, centro, Quaternion.identity, objetivo);
                AjustarEscalaQuemadura(quemadura.transform, objetivo, col);
                ApagarYDestruir(quemadura, tiempoQuemadura);
            }

            // Explosioncita en el punto del golpe
            if (impactoFuegoPrefab != null)
            {
                Vector3 punto = col.bounds.ClosestPoint(jugador.transform.position + Vector3.up * 0.5f);
                GameObject impacto = Instantiate(impactoFuegoPrefab, punto, Quaternion.identity);
                Destroy(impacto, 1.5f);
            }

            if (fuenteAudio != null && sonidoImpacto != null)
                fuenteAudio.PlayOneShot(sonidoImpacto);
        }
    }

    // La quemadura es hija de lo golpeado y heredaría su escala (un hongo con Scale 0.3
    // la encogería). Aquí se cancela esa escala y, si se quiere, se ajusta al tamaño del objeto.
    private void AjustarEscalaQuemadura(Transform quemadura, Transform padre, Collider col)
    {
        float tamano = 1f;
        if (quemaduraSegunTamano && radioReferencia > 0f)
        {
            Vector3 e = col.bounds.extents;
            float radioObjeto = (e.x + e.y + e.z) / 3f;
            tamano = Mathf.Clamp(radioObjeto / radioReferencia, escalaQuemaduraMinMax.x, escalaQuemaduraMinMax.y);
        }

        Vector3 lp = padre.lossyScale;
        quemadura.localScale = new Vector3(
            tamano / (Mathf.Abs(lp.x) > 0.0001f ? lp.x : 1f),
            tamano / (Mathf.Abs(lp.y) > 0.0001f ? lp.y : 1f),
            tamano / (Mathf.Abs(lp.z) > 0.0001f ? lp.z : 1f));
    }

    private bool TieneTagQuemable(Transform t)
    {
        foreach (string tag in tagsQuemables)
            if (!string.IsNullOrEmpty(tag) && t.tag == tag) return true;
        return false;
    }

    // Deja arder el efecto un tiempo, luego deja de emitir y lo borra cuando las llamas terminan
    private void ApagarYDestruir(GameObject efecto, float despues)
    {
        StartCoroutine(RutinaApagar(efecto, despues));
    }

    private IEnumerator RutinaApagar(GameObject efecto, float despues)
    {
        yield return new WaitForSeconds(despues);
        if (efecto == null) yield break;

        foreach (ParticleSystem ps in efecto.GetComponentsInChildren<ParticleSystem>())
        {
            var emission = ps.emission;
            emission.enabled = false;
        }
        Destroy(efecto, 1.5f);
    }

    private void Terminar()
    {
        if (!enDash) return;
        enDash = false;

        rb.useGravity = gravedadOriginal;
        jugador.BloquearMovimiento(false);

        if (ocultarPersonaje) MostrarCuerpo(true);

        // Deja de emitir y deja que las llamas que ya salieron terminen solas
        if (llamas != null)
        {
            llamas.transform.SetParent(null);
            foreach (ParticleSystem ps in llamas.GetComponentsInChildren<ParticleSystem>())
            {
                var emission = ps.emission;
                emission.enabled = false;
            }
            Destroy(llamas, 2f);
            llamas = null;
        }
    }

    // Oculta o vuelve a mostrar el modelo del personaje (no toca las partículas)
    private void MostrarCuerpo(bool mostrar)
    {
        if (cuerpo == null) return;

        for (int i = 0; i < cuerpo.Length; i++)
        {
            Renderer r = cuerpo[i];
            if (r == null || r is ParticleSystemRenderer || r is TrailRenderer) continue;

            if (!mostrar)
            {
                estabaVisible[i] = r.enabled;   // recuerda cómo estaba
                r.enabled = false;
            }
            else
            {
                r.enabled = estabaVisible[i];   // lo deja como estaba antes
            }
        }
    }

    protected override void AlInterrumpir() => Terminar();

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, radioGolpe);
    }
}