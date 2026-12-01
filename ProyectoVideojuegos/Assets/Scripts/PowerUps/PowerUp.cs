using UnityEngine;

public abstract class PowerUp : MonoBehaviour
{
    [SerializeField] protected string nombrePoder;

    [Header("Animación de Aparición")]
    public float duracionAnimacion = 0.5f;
    protected bool apareciendo = true;
    protected Vector3 escalaFinal;
    private float tiempoActual = 0f;

    [Header("Animación Flotar y Rotar")]
    public float velocidadRotacion = 60f;
    public float velocidadFlotacion = 2.5f;
    public float amplitudFlotacion = 0.15f;

    private Vector3 posicionBase;
    private Rigidbody rbBase;

    protected virtual void Start()
    {
        escalaFinal = transform.localScale;
        transform.localScale = Vector3.zero;
        apareciendo = true;
        tiempoActual = 0f;

        posicionBase = transform.position;

        rbBase = GetComponent<Rigidbody>();
        if (rbBase != null)
        {
            rbBase.isKinematic = true;
        }
    }

    protected virtual void Update()
    {
        if (apareciendo)
        {
            tiempoActual += Time.deltaTime;
            float progreso = tiempoActual / duracionAnimacion;
            float progresoSuave = Mathf.SmoothStep(0f, 1f, progreso);

            transform.localScale = Vector3.Lerp(Vector3.zero, escalaFinal, progresoSuave);

            if (progreso >= 1f)
            {
                transform.localScale = escalaFinal;
                apareciendo = false;
            }
        }

        if (PuedeSerRecogido())
        {
            transform.Rotate(Vector3.up, velocidadRotacion * Time.deltaTime, Space.World);

            float desplazamientoY = Mathf.Sin(Time.time * velocidadFlotacion) * amplitudFlotacion;
            transform.position = posicionBase + new Vector3(0f, desplazamientoY, 0f);
        }
    }

    public string ObtenerNombre()
    {
        return nombrePoder;
    }

    public abstract bool PuedeSerRecogido();
    public abstract void SerRecogido(Transform puntoAgarre);
    public abstract void Usar(Vector3 direccionUso);
    public virtual bool SigueEnManoTrasUsar() => false;
}