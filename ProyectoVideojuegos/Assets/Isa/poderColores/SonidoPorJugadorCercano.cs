using UnityEngine;

public class SonidoPorJugadorCercano : MonoBehaviour
{
    
    [SerializeField] private Collider zona;

    [SerializeField] private float distanciaMin = 4f;    // hasta aquí suena al máximo
    [SerializeField] private float distanciaMax = 25f;   // desde aquí ya no suena
    [SerializeField, Range(0f, 1f)] private float volumenMax = 0.8f;
    [SerializeField] private float suavizado = 2f;

    private AudioSource fuente;
    private movePlayer[] jugadores = new movePlayer[0];
    private float siguienteBusqueda;

    void Awake()
    {
        fuente = GetComponent<AudioSource>();
        fuente.spatialBlend = 0f;
        fuente.loop = true;
        fuente.volume = 0f;
        if (!fuente.isPlaying) fuente.Play();
    }

    void Update()
    {
        if (Time.time >= siguienteBusqueda)
        {
            jugadores = FindObjectsByType<movePlayer>(FindObjectsSortMode.None);
            siguienteBusqueda = Time.time + 1f;
        }

        float distancia = float.MaxValue;
        foreach (var j in jugadores)
        {
            if (j == null) continue;
            Vector3 p = j.transform.position;
            Vector3 punto = zona != null ? zona.ClosestPoint(p) : transform.position;
            distancia = Mathf.Min(distancia, Vector3.Distance(punto, p));
        }

        float t = Mathf.InverseLerp(distanciaMax, distanciaMin, distancia);
        float objetivo = volumenMax * t * t;
        fuente.volume = Mathf.MoveTowards(fuente.volume, objetivo, suavizado * Time.deltaTime);
    }

    void OnDrawGizmosSelected()
    {
        if (zona != null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, distanciaMin);
        Gizmos.color = new Color(0f, 0.5f, 1f);
        Gizmos.DrawWireSphere(transform.position, distanciaMax);
    }
}
