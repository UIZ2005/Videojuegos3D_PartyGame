using UnityEngine;
using System.Collections;

public class Bomba : PowerUp
{
    [SerializeField] GameObject modelo, particulasExplosion;
    [SerializeField] float fuerzaExplosion;
    [SerializeField] float radioExplosion;
    [SerializeField] LayerMask capasExplosion;
    [SerializeField] float escalaPequena = 0.5f; 
    [SerializeField] float TiempoStun = 2f; 

    private Rigidbody rb;
    private Collider col;
    private bool estaSostenida = false;
    private bool fueLanzada = false;
    private bool yaExplotando = false;
    private Vector3 escalaOriginal;
    private Diamante diamante;
    private GameObject actplayer;
    private audiomanager Audiomanager;
    
    void Awake()
    {
        Audiomanager = FindAnyObjectByType<audiomanager>();
        diamante = FindAnyObjectByType<Diamante>();
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        escalaOriginal = transform.localScale;
        
        // Se achica para estar en el suelo
        transform.localScale = escalaOriginal * escalaPequena;
    }

    protected override void Start()
    {
        // Guarda la escala pequeña como centro de la animación
        base.Start(); 
    }

    public override bool PuedeSerRecogido()
    {
        return !estaSostenida && !fueLanzada && !yaExplotando;
    }

    public override void SerRecogido(Transform puntoAgarre)
    {
        if(Audiomanager!=null)
            Audiomanager.seleccionAudio(0);

        if (puntoAgarre.parent != null)
        {
            actplayer = puntoAgarre.parent.gameObject;
        }

        estaSostenida = true;
        apareciendo = false; // APAGAMOS LA ANIMACIÓN

        rb.isKinematic = true; 
        col.isTrigger = true;  

        transform.position = puntoAgarre.position;
        transform.SetParent(puntoAgarre);
        
        // Vuelve a su tamaño normal en la mano
        transform.localScale = escalaOriginal; 
    }

    public override void Usar(Vector3 fuerzaParabola)
    {
        estaSostenida = false;
        fueLanzada = true;
        
        transform.SetParent(null);
        rb.isKinematic = false;
        col.isTrigger = false;
        
        rb.AddForce(fuerzaParabola, ForceMode.Impulse);
    }

    public void Explosion()
    {
        if (yaExplotando) return; 
        yaExplotando = true;

        if (particulasExplosion != null)
        {
            particulasExplosion.transform.SetParent(null);
            particulasExplosion.transform.localScale = Vector3.one; 
            particulasExplosion.SetActive(true);
            Destroy(particulasExplosion, 0.75f);
        }

        Collider[] objetosColisionados = Physics.OverlapSphere(
            transform.position, radioExplosion, capasExplosion
        );

        foreach (var item in objetosColisionados)
        {
            if (item.TryGetComponent(out Rigidbody rigidColisionado))
            {
                if (diamante != null)
                {
                    if (item.CompareTag("Player") && item.gameObject.GetComponent<movePlayer>().condiamante)
                        diamante.soltardiamante();
                }

                if (item.CompareTag("Player"))
                {
                    actplayer.GetComponent<movePlayer>().celebrar();
                    item.gameObject.GetComponent<StunSystem>().AplicarStun(TiempoStun);
                }

                rigidColisionado.AddExplosionForce(
                    fuerzaExplosion, transform.position, radioExplosion, 2, ForceMode.Impulse
                );
            }
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioExplosion);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (fueLanzada && !yaExplotando)
        {
            if (collision.gameObject != actplayer)
            {
                Explosion();
            }
           
        }
    }
}