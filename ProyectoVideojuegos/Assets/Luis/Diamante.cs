
using System.Collections;
using UnityEngine;

public class Diamante : MonoBehaviour
{
    [Header("Movimiento")]
    public float relentizacion = 2f;
    public float fuerzaSalida = 10f;
    public float fuerzaSalidaup = 5f;
    public float tiempodeespera;

    [Header("Jugadores")]
    public movePlayer[] jugadores;

    private Vector3 escalaOriginal;
    private bool inplayer = false;
    private Transform playertransfomr;
    private Rigidbody rb;
    private BoxCollider col;

    private bool soltando = false;

    private void Awake()
    {
        escalaOriginal = transform.localScale;
        rb = GetComponent<Rigidbody>();
        col = GetComponent<BoxCollider>();
    }

    private void Start()
    {
        ActualizarObjetivosSoltada();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || inplayer || soltando)
            return;

        movePlayer jugador = other.GetComponent<movePlayer>();

        if (jugador == null)
            return;

        inplayer = true;
        playertransfomr = other.transform;

        col.isTrigger = true;
        rb.isKinematic = true;

        Transform agarreDiamante = jugador.diamante;
        jugadores = FindObjectsByType<movePlayer>(FindObjectsSortMode.None);
        jugadores = FindObjectsByType<movePlayer>(FindObjectsSortMode.None);
        jugador.speed -= relentizacion;
        jugador.condiamante = true;
        jugador.ReproducirRecogerGema(true);

        transform.position = agarreDiamante.position;
        transform.SetParent(agarreDiamante);
        transform.localScale = escalaOriginal;

        ActualizarObjetivosRecogida(jugador);
    }

    private void ActualizarObjetivosRecogida(movePlayer jugadorConDiamante)
    {
        foreach (movePlayer jugador in jugadores)
        {
            if (jugador == null)
                continue;

            jugador.canvaObj.SetActive(true);

            if (jugador == jugadorConDiamante)
            {
                jugador.textoObjetivo.text =
                    "Llevar el diamante al punto de extracción";
            }
            else
            {
                jugador.textoObjetivo.text =
                    "Recuperar el diamante del " +
                    ObtenerNombreEspiritu(jugadorConDiamante.numplayer);
            }
        }
    }

    private void ActualizarObjetivosSoltada()
    {
       

        foreach (movePlayer jugador in jugadores)
        {
            if (jugador == null)
                continue;

            jugador.canvaObj.SetActive(true);

            jugador.textoObjetivo.text = "¡Se ha soltado la gema!";
        }
    }

    private string ObtenerNombreEspiritu(int numeroJugador)
    {
        switch (numeroJugador)
        {
            case 1: return "Espíritu de agua";
            case 2: return "Espíritu de fuego";
            case 3: return "Espíritu de viento";
            case 4: return "Espíritu de rayo";
            default: return "otro jugador";
        }
    }

    public void soltardiamante()
    {
        if (!inplayer || playertransfomr == null || soltando)
            return;

        StartCoroutine(hitdiamon());
    }

    IEnumerator hitdiamon()
    {
        soltando = true;

        movePlayer jugadorAnterior =
            playertransfomr.GetComponent<movePlayer>();

        jugadorAnterior.condiamante = false;
        jugadorAnterior.ReproducirRecogerGema(false);
        jugadorAnterior.speed += relentizacion;

        rb.isKinematic = false;
        col.isTrigger = false;

        Vector3 direccionSoltar =
            (-playertransfomr.forward * fuerzaSalida) +
            (Vector3.up * fuerzaSalidaup);

        transform.SetParent(null);
        rb.AddForce(direccionSoltar, ForceMode.Impulse);

        inplayer = false;
        playertransfomr = null;

        ActualizarObjetivosSoltada();

        yield return new WaitForSeconds(tiempodeespera);

        soltando = false;
    }
}
