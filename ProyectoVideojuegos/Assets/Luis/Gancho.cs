using System.Collections;
using UnityEngine;

public class Gancho : PowerUp
{
    [Header("Gancho")]
    [SerializeField] private float alcance = 20f;
    [SerializeField] private float velocidadAtraccion = 15f;
    [SerializeField] private LayerMask capasEnganchables;
    private AudioSource audioitem;
    public AudioClip clip;

    [Header("Visual")]
    [SerializeField] private Transform modeloLiana;
    [SerializeField] private float longitudModeloLiana = 1f;
    [SerializeField] float escalaPequena = 0.5f;

    private audiomanager Audiomanager;

    private Vector3 escalaOriginal;
    private Vector3 escalaOriginalLiana;

    private Rigidbody rb;
    private Collider col;

    private Transform jugador;
    private movePlayer movimientoJugador;

    private bool estaSostenido = false;
    private bool yaUsado = false;

    private Diamante diamante;

    private void Awake()
    {
        audioitem = GetComponent<AudioSource>();
        Audiomanager = FindAnyObjectByType<audiomanager>();
        escalaOriginal = transform.localScale;
        diamante = FindAnyObjectByType<Diamante>();

        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();

        if (modeloLiana != null)
        {
            escalaOriginalLiana = modeloLiana.localScale;
            modeloLiana.gameObject.SetActive(false);
        }
    }

    protected override void Start()
    {
        // Inicia la animación de respirar
        base.Start();
    }

    public override bool PuedeSerRecogido()
    {
        return !estaSostenido && !yaUsado;
    }

    public override void SerRecogido(Transform puntoAgarre)
    {
        if (Audiomanager != null)
            Audiomanager.seleccionAudio(0);

        estaSostenido = true;
        apareciendo = false; // APAGAMOS LA ANIMACIÓN

        jugador = puntoAgarre.root;
        movimientoJugador = jugador.GetComponent<movePlayer>();

        rb.isKinematic = true;
        col.isTrigger = true;

        transform.SetParent(puntoAgarre);
        transform.position = puntoAgarre.position;
        transform.localRotation = Quaternion.identity;
        
        transform.localScale = escalaOriginal * escalaPequena;
    }


    public override void Usar(Vector3 direccionUso)
    {
        if (yaUsado)
            return;

        audioitem.PlayOneShot(clip);
        yaUsado = true;
        estaSostenido = false;

        transform.SetParent(null);

        rb.isKinematic = true;
        col.isTrigger = true;

        direccionUso = movimientoJugador.camara.transform.forward;

        if (direccionUso.sqrMagnitude < 0.01f)
        {
            DestruirGancho();
            return;
        }

        direccionUso.Normalize();

        RaycastHit hit;

        if (Physics.Raycast(
            jugador.position,
            direccionUso,
            out hit,
            alcance,
            capasEnganchables
        ))
        {
            if (diamante != null)
            {
                if (hit.collider.CompareTag("Player") &&
                    hit.collider.gameObject
                        .GetComponent<movePlayer>()
                        .condiamante)
                {
                    diamante.soltardiamante();
                }
            }

            StartCoroutine(
                AtraerJugador(hit.point)
            );
        }
        else
        {
            Debug.Log(
                "El gancho no encontró ningún objetivo."
            );

            DestruirGancho();
        }
    }

    private IEnumerator AtraerJugador(Vector3 puntoObjetivo)
    {
        if (jugador == null)
        {
            DestruirGancho();
            yield break;
        }

        Rigidbody jugadorRb = jugador.GetComponent<Rigidbody>();

        if (jugadorRb == null)
        {
            DestruirGancho();
            yield break;
        }

        if (movimientoJugador != null)
        {
            movimientoJugador.activarquieto();
        }

        // Evitar que la gravedad afecte la trayectoria.
        bool gravedadOriginal = jugadorRb.useGravity;
        jugadorRb.useGravity = false;

        jugadorRb.linearVelocity = Vector3.zero;

        if (modeloLiana != null)
        {
            modeloLiana.gameObject.SetActive(true);
        }

        float distanciaFinal = 1.5f;

        while (Vector3.Distance(jugadorRb.position, puntoObjetivo) > distanciaFinal)
        {
            Vector3 nuevaPosicion = Vector3.MoveTowards(
                jugadorRb.position,
                puntoObjetivo,
                velocidadAtraccion * Time.fixedDeltaTime
            );

            jugadorRb.MovePosition(nuevaPosicion);

            ActualizarLiana(
                jugadorRb.position,
                puntoObjetivo
            );

            yield return new WaitForFixedUpdate();
        }

        jugadorRb.linearVelocity = Vector3.zero;

        // Restaurar gravedad.
        jugadorRb.useGravity = gravedadOriginal;

        if (movimientoJugador != null)
        {
            movimientoJugador.desactivarquieto();
        }

        DestruirGancho();
    }

    private void ActualizarLiana(
        Vector3 puntoInicio,
        Vector3 puntoFinal
    )
    {
        if (modeloLiana == null)
            return;

        Vector3 direccion =
            puntoFinal - puntoInicio;

        float distancia =
            direccion.magnitude;

        if (distancia <= 0.01f)
            return;

        modeloLiana.position =
            puntoInicio;

        modeloLiana.rotation =
            Quaternion.FromToRotation(
                Vector3.up,
                direccion.normalized
            );

        Vector3 escala =
            escalaOriginalLiana;

        escala.y =
            escalaOriginalLiana.y *
            (distancia / longitudModeloLiana);

        modeloLiana.localScale =
            escala;
    }

    private void DestruirGancho()
    {
        //Sonido de que el gancho no pego

        if (modeloLiana != null)
        {
            modeloLiana.gameObject.SetActive(false);
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawRay(
            transform.position,
            transform.forward * alcance
        );
    }
}