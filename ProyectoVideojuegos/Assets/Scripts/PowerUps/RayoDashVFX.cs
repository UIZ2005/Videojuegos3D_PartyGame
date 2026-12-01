using System.Collections;
using UnityEngine;

public class RayoDashVFX : MonoBehaviour
{
    [Header("Configuración del Rayo")]
    public int segmentos = 14;
    public float amplitudPrincipal = 0.45f;
    public float amplitudSecundaria = 0.75f;
    public float frecuenciaCambio = 0.025f;
    public float tiempoDesvanecimiento = 0.25f;

    private LineRenderer[] lineas;
    private Vector3 puntoInicio;
    private Transform objetivo;
    private float temporizador;
    private bool siguiendo = false;
    private Vector3 ultimoPuntoFin;

    private void Awake()
    {
        // Detecta el LineRenderer principal y los secundarios hijos
        lineas = GetComponentsInChildren<LineRenderer>();
        foreach (var lr in lineas)
        {
            lr.useWorldSpace = true;
            lr.positionCount = segmentos;
        }
    }

    public void Iniciar(Vector3 inicio, Transform jugador)
    {
        puntoInicio = inicio;
        objetivo = jugador;
        ultimoPuntoFin = inicio + jugador.forward * 0.5f;
        siguiendo = true;
        ActualizarTodasLasLineas();
    }

    private void Update()
    {
        if (lineas == null || lineas.Length == 0) return;

        if (siguiendo && objetivo != null)
        {
            ultimoPuntoFin = objetivo.position + Vector3.up * 0.6f;
        }

        temporizador += Time.deltaTime;
        if (temporizador >= frecuenciaCambio)
        {
            temporizador = 0f;
            ActualizarTodasLasLineas();
        }
    }

    private void ActualizarTodasLasLineas()
    {
        Vector3 direccion = ultimoPuntoFin - puntoInicio;
        float distancia = direccion.magnitude;
        if (distancia < 0.01f) return;

        Vector3 adelante = direccion / distancia;
        Vector3 derecha = Vector3.Cross(adelante, Vector3.up).normalized;
        if (derecha.sqrMagnitude < 0.001f) derecha = Vector3.right;
        Vector3 arriba = Vector3.Cross(derecha, adelante).normalized;

        for (int l = 0; l < lineas.Length; l++)
        {
            LineRenderer lr = lineas[l];
            lr.positionCount = segmentos;
            lr.SetPosition(0, puntoInicio);
            lr.SetPosition(segmentos - 1, ultimoPuntoFin);

            // El primer LineRenderer es el rayo central; los demás son arcos más abiertos
            float amplitudActual = (l == 0) ? amplitudPrincipal : amplitudSecundaria;

            for (int i = 1; i < segmentos - 1; i++)
            {
                float t = (float)i / (segmentos - 1);
                Vector3 posBase = Vector3.Lerp(puntoInicio, ultimoPuntoFin, t);

                // Reduce el zigzag cerca de los extremos para que conecte limpio
                float envolvente = Mathf.Sin(t * Mathf.PI);
                Vector3 desplazamiento = (derecha * Random.Range(-amplitudActual, amplitudActual)
                                        + arriba * Random.Range(-amplitudActual, amplitudActual)) * envolvente;

                lr.SetPosition(i, posBase + desplazamiento);
            }
        }
    }

    public void FinalizarYDesvanecer()
    {
        siguiendo = false;
        transform.SetParent(null);

        foreach (var ps in GetComponentsInChildren<ParticleSystem>())
        {
            var emission = ps.emission;
            emission.enabled = false;
        }

        StartCoroutine(RutinaDesvanecer());
    }

    private IEnumerator RutinaDesvanecer()
    {
        float tiempo = 0f;

        while (tiempo < tiempoDesvanecimiento)
        {
            tiempo += Time.deltaTime;
            float alpha = 1f - (tiempo / tiempoDesvanecimiento);

            foreach (var lr in lineas)
            {
                Color cInicio = lr.startColor;
                Color cFin = lr.endColor;
                cInicio.a = alpha;
                cFin.a = alpha;
                lr.startColor = cInicio;
                lr.endColor = cFin;
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}