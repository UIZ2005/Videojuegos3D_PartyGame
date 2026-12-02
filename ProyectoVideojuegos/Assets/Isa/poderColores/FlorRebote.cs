using UnityEngine;


public class FlorRebote : MonoBehaviour
{
    
    [SerializeField] private Transform visual;

    [Header("Rebote (resorte)")]
    [SerializeField] private float rigidez = 120f;          
    [SerializeField] private float amortiguacion = 7f;      
    [SerializeField] private float fuerzaAplaste = 0.45f;  
    [SerializeField] private float aplasteMax = 0.3f;      
    [SerializeField] private float hundimientoConPeso = 0.06f; 

    [Header("Inclinación hacia donde cae el jugador")]
    [SerializeField] private float fuerzaInclinacion = 4f;  
    [SerializeField] private float inclinacionMax = 15f;

   

    [Header("Vaivén con el viento")]
    [SerializeField] private float vaivenGrados = 2f;
    [SerializeField] private float vaivenVelocidad = 1.2f;

    public enum ModoBrillo { Ninguno, DestelloIntensidad, ColorConPulso }

    [Header("Brillo")]
    
    [SerializeField] private ModoBrillo modoBrillo = ModoBrillo.DestelloIntensidad;

    
    [SerializeField] private string propiedadIntensidad = "_GlowStrength";
   
    [SerializeField] private float multiplicadorGolpe = 3f;
  
    [SerializeField] private float velocidadApagado = 2f;

   
    [SerializeField] private string propiedadColor = "_EmissionColor";
    [ColorUsage(false, true)]
    [SerializeField] private Color colorBrillo = new Color(0.4f, 0.9f, 1f);
    [SerializeField] private float brilloBase = 0.6f;
    [SerializeField] private float brilloGolpe = 3f;
    [SerializeField] private float pulsoVelocidad = 1.5f;

    [Header("Efectos al caer")]
   
    [SerializeField] private AudioSource fuenteAudio;
    [SerializeField] private AudioClip sonidoRebote;
   
    [SerializeField] private float velocidadMinima = 0.3f;
 
    [SerializeField, Range(0f, 1f)] private float volumenMinimo = 0.6f;
 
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

  
    [SerializeField] private float anguloMaxEncima = 60f;

  
   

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

       

        if (velocidad >= velocidadMinima && Time.time - ultimoEfecto >= tiempoEntreEfectos)
        {
            ultimoEfecto = Time.time;
            destello = 1f;

            

            if (fuenteAudio != null && sonidoRebote != null)
            {
                fuenteAudio.pitch = Random.Range(0.9f, 1.15f);
                float volumen = Mathf.Lerp(volumenMinimo, 1f, Mathf.Clamp01(velocidad / 8f));
                fuenteAudio.PlayOneShot(sonidoRebote, volumen);
            }

           
        }
    }

    void OnCollisionStay(Collision col)
    {
        if (EsJugadorEncima(col, false, out _, out _))
            ultimoContacto = Time.time;
    }

   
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

            
            Vector3 n = c.normal;
            if (Vector3.Dot(n, centroJugador - c.point) < 0f) n = -n;

            if (n.y >= minimoArriba)
            {
                punto = c.point;
                miCollider = c.thisCollider;
                return true;
            }
        }

        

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