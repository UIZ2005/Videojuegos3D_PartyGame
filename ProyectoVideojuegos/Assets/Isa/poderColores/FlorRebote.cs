using UnityEngine;

// Hace que una flor/hoja-plataforma reaccione cuando un jugador cae encima:
// se hunde y rebota como un resorte, se inclina hacia donde cayó, se mece con el viento,
// brilla al recibir el golpe y suelta polen.
// Va en el objeto que tiene el COLLIDER de la flor. El modelo que se anima es "visual".
public class FlorRebote : MonoBehaviour
{
    [Header("Partes")]
    [Tooltip("El modelo de la flor (hijo). Se anima este, no el collider. Si queda vacío se anima este mismo objeto.")]
    [SerializeField] private Transform visual;

    [Header("Rebote (resorte)")]
    [SerializeField] private float rigidez = 120f;          // más alto = rebota más rápido
    [SerializeField] private float amortiguacion = 7f;      // más alto = deja de rebotar antes
    [SerializeField] private float fuerzaAplaste = 0.45f;   // cuánto se hunde según la velocidad de caída
    [SerializeField] private float aplasteMax = 0.3f;       // máximo que se aplasta (0.3 = 30%)
    [SerializeField] private float hundimientoConPeso = 0.06f; // cuánto se queda hundida con alguien encima

    [Header("Inclinación hacia donde cae el jugador")]
    [SerializeField] private float fuerzaInclinacion = 4f;  // grados por cada m/s de caída
    [SerializeField] private float inclinacionMax = 15f;

    [Header("Impulso al jugador (opcional)")]
    [Tooltip("0 = no lo impulsa. Prueba 3 a 5 para que la flor lo lance un poco hacia arriba.")]
    [SerializeField] private float impulsoJugador = 0f;

    [Header("Vaivén con el viento")]
    [SerializeField] private float vaivenGrados = 2f;
    [SerializeField] private float vaivenVelocidad = 1.2f;

    public enum ModoBrillo { Ninguno, DestelloIntensidad, ColorConPulso }

    [Header("Brillo")]
    [Tooltip("DestelloIntensidad: usa el brillo y el parpadeo de TU shader y solo lo sube un momento al caer.\n" +
             "ColorConPulso: el script controla el color y el parpadeo (para materiales URP normales con Emission).")]
    [SerializeField] private ModoBrillo modoBrillo = ModoBrillo.DestelloIntensidad;

    [Tooltip("Modo DestelloIntensidad: nombre de la propiedad de intensidad del shader")]
    [SerializeField] private string propiedadIntensidad = "_GlowStrength";
    [Tooltip("Cuánto se multiplica el brillo en el momento del golpe (3 = el triple)")]
    [SerializeField] private float multiplicadorGolpe = 3f;
    [Tooltip("Qué tan rápido vuelve al brillo normal después del golpe (más alto = más rápido)")]
    [SerializeField] private float velocidadApagado = 2f;

    [Tooltip("Modo ColorConPulso: nombre de la propiedad de color de brillo")]
    [SerializeField] private string propiedadColor = "_EmissionColor";
    [ColorUsage(false, true)]
    [SerializeField] private Color colorBrillo = new Color(0.4f, 0.9f, 1f);
    [SerializeField] private float brilloBase = 0.6f;
    [SerializeField] private float brilloGolpe = 3f;
    [SerializeField] private float pulsoVelocidad = 1.5f;

    [Header("Efectos al caer")]
    [SerializeField] private ParticleSystem particulasPolen; // hijo, con Play On Awake desmarcado
    [SerializeField] private AudioSource fuenteAudio;
    [SerializeField] private AudioClip sonidoRebote;
    [Tooltip("Desde qué velocidad de caída salen brillo, polen y sonido. 0.3 = casi cualquier salto (pero no al caminar encima)")]
    [SerializeField] private float velocidadMinima = 0.3f;
    [Tooltip("Volumen mínimo del sonido aunque la caída sea suave (0 a 1)")]
    [SerializeField, Range(0f, 1f)] private float volumenMinimo = 0.6f;
    [Tooltip("Tiempo mínimo entre efectos, para que no se repitan dos veces en el mismo aterrizaje")]
    [SerializeField] private float tiempoEntreEfectos = 0.15f;

    private Vector3 escalaBase;
    private Quaternion rotacionBase;
    private float aplaste, velAplaste;
    private Vector2 inclinacion, velInclinacion;
    private float destello;
    private float fase;
    private float ultimoContacto = -1f;
    private float ultimoEfecto = -10f;

    private Renderer[] renders;
    private MaterialPropertyBlock mpb;
    private int idColor;
    private int idIntensidad;
    private float[] intensidadBase;

    [Tooltip("Qué tan inclinada puede estar la superficie donde cae para contar como 'encima' (en grados). 60 = casi cualquier parte de arriba")]
    [SerializeField] private float anguloMaxEncima = 60f;

    [Header("Depuración")]
    [SerializeField] private bool mostrarMensajes = false;

    void Awake()
    {
        if (visual == null) visual = transform;
        escalaBase = visual.localScale;
        rotacionBase = visual.localRotation;
        renders = visual.GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
        idColor = Shader.PropertyToID(propiedadColor);
        idIntensidad = Shader.PropertyToID(propiedadIntensidad);

        // Guarda la intensidad original de cada material para volver a ella después del destello
        intensidadBase = new float[renders.Length];
        for (int i = 0; i < renders.Length; i++)
        {
            Material m = renders[i] != null ? renders[i].sharedMaterial : null;
            intensidadBase[i] = (m != null && m.HasProperty(idIntensidad)) ? m.GetFloat(idIntensidad) : -1f;
        }
        fase = Random.Range(0f, 100f); // cada flor se mece distinto
    }

    void OnCollisionEnter(Collision col)
    {
        if (mostrarMensajes)
            Debug.Log($"[FlorRebote] {name} tocó a {col.gameObject.name} (vel {col.relativeVelocity.y:0.0})");

        if (!EsJugadorEncima(col, true, out Vector3 punto, out Collider miCollider)) return;

        float velocidad = Mathf.Abs(col.relativeVelocity.y);

        // Se hunde según qué tan fuerte cayó
        velAplaste += velocidad * fuerzaAplaste;

        // Se inclina hacia el lado donde cayó (si cae en el borde, se inclina más)
        Vector3 desdeCentro = punto - miCollider.bounds.center;
        Transform espacio = visual.parent != null ? visual.parent : visual;
        Vector3 local = espacio.InverseTransformDirection(desdeCentro);
        Vector3 extension = miCollider.bounds.extents;
        float radio = Mathf.Max(0.01f, Mathf.Max(extension.x, extension.z));
        Vector2 lado = Vector2.ClampMagnitude(new Vector2(local.z, -local.x) / radio, 1f);
        velInclinacion += lado * velocidad * fuerzaInclinacion * 10f;

        if (mostrarMensajes)
            Debug.Log($"[FlorRebote] Caída a {velocidad:0.0} m/s " +
                      (velocidad >= velocidadMinima ? "→ efectos ✔" : $"→ muy suave (mínimo {velocidadMinima})"));

        if (velocidad >= velocidadMinima && Time.time - ultimoEfecto >= tiempoEntreEfectos)
        {
            ultimoEfecto = Time.time;
            destello = 1f;

            if (particulasPolen != null)
            {
                particulasPolen.transform.position = punto;
                particulasPolen.Play();
            }

            if (fuenteAudio != null && sonidoRebote != null)
            {
                fuenteAudio.pitch = Random.Range(0.9f, 1.15f);
                float volumen = Mathf.Lerp(volumenMinimo, 1f, Mathf.Clamp01(velocidad / 8f));
                fuenteAudio.PlayOneShot(sonidoRebote, volumen);
            }

            if (impulsoJugador > 0f)
            {
                Vector3 v = col.rigidbody.linearVelocity;
                v.y = Mathf.Max(v.y, impulsoJugador);
                col.rigidbody.linearVelocity = v;
            }
        }
    }

    void OnCollisionStay(Collision col)
    {
        if (EsJugadorEncima(col, false, out _, out _))
            ultimoContacto = Time.time;
    }

    // ¿Es un jugador y está tocando la parte de arriba de la flor?
    // Mira hacia dónde apunta la superficie en el punto de contacto: si apunta hacia arriba,
    // el jugador está encima (funciona con cualquier forma de collider, incluso pétalos inclinados).
    private bool EsJugadorEncima(Collision col, bool registrar, out Vector3 punto, out Collider miCollider)
    {
        punto = Vector3.zero;
        miCollider = null;
        if (col.rigidbody == null || !col.rigidbody.TryGetComponent(out movePlayer _)) return false;

        Vector3 centroJugador = col.collider.bounds.center;
        float minimoArriba = Mathf.Cos(anguloMaxEncima * Mathf.Deg2Rad);

        for (int i = 0; i < col.contactCount; i++)
        {
            ContactPoint c = col.GetContact(i);

            // La normal puede venir en un sentido u otro: la orientamos hacia el jugador
            Vector3 n = c.normal;
            if (Vector3.Dot(n, centroJugador - c.point) < 0f) n = -n;

            if (n.y >= minimoArriba)
            {
                punto = c.point;
                miCollider = c.thisCollider;
                return true;
            }
        }

        if (registrar && mostrarMensajes)
            Debug.Log($"[FlorRebote] {name}: el jugador tocó la flor de lado o por debajo");

        return false;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // Resorte vertical: con alguien encima se queda un poco hundida
        float objetivo = Time.time - ultimoContacto < 0.1f ? hundimientoConPeso : 0f;
        float fuerza = -rigidez * (aplaste - objetivo) - amortiguacion * velAplaste;
        velAplaste += fuerza * dt;
        aplaste = Mathf.Clamp(aplaste + velAplaste * dt, -aplasteMax, aplasteMax);

        // Resorte de inclinación
        Vector2 fuerzaInc = -rigidez * inclinacion - amortiguacion * velInclinacion;
        velInclinacion += fuerzaInc * dt;
        inclinacion = Vector2.ClampMagnitude(inclinacion + velInclinacion * dt, inclinacionMax);

        // Vaivén suave con el viento
        float t = (Time.time + fase) * vaivenVelocidad;
        float vaivenX = Mathf.Sin(t) * vaivenGrados;
        float vaivenZ = Mathf.Cos(t * 0.8f) * vaivenGrados * 0.6f;

        visual.localRotation = rotacionBase * Quaternion.Euler(inclinacion.x + vaivenX, 0f, inclinacion.y + vaivenZ);
        visual.localScale = Vector3.Scale(escalaBase,
            new Vector3(1f + aplaste * 0.5f, 1f - aplaste, 1f + aplaste * 0.5f));

        // Brillo
        destello = Mathf.MoveTowards(destello, 0f, dt * velocidadApagado);

        if (modoBrillo == ModoBrillo.DestelloIntensidad)
        {
            // Solo multiplica la intensidad de TU shader un momento; su color y parpadeo no se tocan
            float factor = 1f + destello * (multiplicadorGolpe - 1f);
            for (int i = 0; i < renders.Length; i++)
            {
                Renderer r = renders[i];
                if (r == null || r is ParticleSystemRenderer || intensidadBase[i] < 0f) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetFloat(idIntensidad, intensidadBase[i] * factor);
                r.SetPropertyBlock(mpb);
            }
        }
        else if (modoBrillo == ModoBrillo.ColorConPulso)
        {
            float pulso = brilloBase * (0.75f + 0.25f * Mathf.Sin((Time.time + fase) * pulsoVelocidad));
            Color c = colorBrillo * (pulso + destello * brilloGolpe);
            foreach (Renderer r in renders)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(idColor, c);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}