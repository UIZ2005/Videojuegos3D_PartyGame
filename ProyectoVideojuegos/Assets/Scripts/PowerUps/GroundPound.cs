using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class GroundPound : PowerUp
{
    [Header("Salto inicial")]
    [SerializeField] private float fuerzaSaltoBomba = 15f;
    [SerializeField] private float alturaSaltoBomba = 3f;

    [Header("Ground Pound")]
    [SerializeField] private float velocidadCaida = 20f;
    public GameObject visualPowerup;

    [Header("Onda de choque")]
    [SerializeField] private float radioImpacto = 5f;
    [SerializeField] private float fuerzaEmpuje = 10f;
    [SerializeField] private float fuerzaEmpujeVertical = 5f;
    [SerializeField] private float tiempoAturdimiento = 2f;
    [SerializeField] private LayerMask capasImpacto;

    private bool estaSostenido = false;
    private bool yaUsado = false;

    private audiomanager Audiomanager;

    private movePlayer jugador;

    private Rigidbody rb;

    private BoxCollider col;

    protected override void Start()
    {
        // 1. Iniciamos la animación de aparición heredada de PowerUp.cs
        base.Start();

        // 2. Ejecutamos la lógica original de GroundPound
        rb = GetComponent<Rigidbody>();
        col = GetComponent<BoxCollider>();
        Audiomanager = FindAnyObjectByType<audiomanager>();   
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
        apareciendo = false; // APAGAMOS LA ANIMACIÓN al recogerlo

        transform.position = puntoAgarre.position;
        transform.SetParent(puntoAgarre);
        
        // Lo devolvemos a su tamaño normal en caso de que lo hayan recogido a mitad de animación
        transform.localScale = escalaFinal; 

        rb.isKinematic = true;
        col.isTrigger = true;
        jugador = puntoAgarre.GetComponentInParent<movePlayer>();
    }

    public override void Usar(Vector3 direccionUso)
    {
        if (yaUsado || jugador == null)
            return;

        estaSostenido = false;
        yaUsado = true;

        transform.SetParent(null);
        if (jugador.estaPiso)
        {
            StartCoroutine(jumpPund());
        }
        else
        {
            jugador.IniciarGroundPound(velocidadCaida,this);
        }


        visualPowerup.SetActive(false);
        Destroy(gameObject, tiempoAturdimiento);
    }

    public void EjecutarImpacto(Vector3 posicionImpacto)
    {
        Collider[] objetosAfectados = Physics.OverlapSphere(
            posicionImpacto,
            radioImpacto,
            capasImpacto
        );

        foreach (Collider objeto in objetosAfectados)
        {
            movePlayer jugadorAfectado =
                objeto.GetComponentInParent<movePlayer>();

            if (jugadorAfectado == null)
                continue;

            if (jugadorAfectado == jugador)
                continue;

            AplicarEfectosJugador(
                jugadorAfectado,
                posicionImpacto
            );
        }
    }

    private void AplicarEfectosJugador(movePlayer jugadorAfectado,Vector3 posicionImpacto)
    {
        Rigidbody rbJugador =
            jugadorAfectado.GetComponent<Rigidbody>();

        if (rbJugador != null)
        {
            Vector3 direccionEmpuje =
                (jugadorAfectado.transform.position - posicionImpacto).normalized;

            direccionEmpuje.y = 0f;

            Vector3 fuerza =
                (direccionEmpuje * fuerzaEmpuje) +
                (Vector3.up * fuerzaEmpujeVertical);

            rbJugador.AddForce(
                fuerza,
                ForceMode.Impulse
            );
        }

        // Aturdir
        jugadorAfectado.activarquieto();

        StartCoroutine(
            QuitarAturdimiento(jugadorAfectado)
        );

        // SOLTAR DIAMANTE
        if (jugadorAfectado.condiamante)
        {
            Diamante diamante =
                FindAnyObjectByType<Diamante>();

            if (diamante != null)
            {
                diamante.soltardiamante();
            }
        }
    }

    private IEnumerator QuitarAturdimiento(movePlayer jugadorAfectado)
    {
        yield return new WaitForSeconds(tiempoAturdimiento);

        if (jugadorAfectado != null)
        {
            jugadorAfectado.desactivarquieto();
           
        }
    }

    private IEnumerator jumpPund()
    {
        Rigidbody pjRb = jugador.GetComponent<Rigidbody>();

        if (pjRb == null)
            yield break;

        // Reiniciar la velocidad vertical.
        Vector3 velocidad = pjRb.linearVelocity;
        velocidad.y = 0f;
        pjRb.linearVelocity = velocidad;

        // Guardar la posición inicial.
        float alturaInicial = pjRb.position.y;

        // Ejecutar el salto.
        pjRb.AddForce(
            Vector3.up * fuerzaSaltoBomba,
            ForceMode.Impulse
        );

        // Esperar hasta alcanzar la altura deseada.
        while (pjRb.position.y < alturaInicial + alturaSaltoBomba)
        {
            yield return new WaitForFixedUpdate();
        }

        // Iniciar la caída.
        jugador.IniciarGroundPound(velocidadCaida, this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioImpacto);
    }
}