using UnityEngine;
using System.Collections;

public abstract class PoderElemental : MonoBehaviour
{
    [SerializeField] protected string nombrePoder;
    [SerializeField] protected float cooldown = 4f;

    protected movePlayer jugador;
    protected Rigidbody rb;
    private bool disponible = true;

    public bool Disponible => disponible;
    public string ObtenerNombre() => nombrePoder;

    protected virtual void Awake()
    {
        jugador = GetComponentInParent<movePlayer>();
        rb = jugador.GetComponent<Rigidbody>();
    }

    public void IntentarActivar()
    {
        Debug.Log("Q presionada. Disponible: " + disponible + " | Puede usar poder: " + jugador.PuedeUsarPoder);
        if (!disponible || !jugador.PuedeUsarPoder) return;
        StartCoroutine(Ciclo());
    }

    private IEnumerator Ciclo()
    {
        disponible = false;
        jugador.NotificarEstadoPoder(false);   // el ícono se pone gris

        yield return Ejecutar();
        yield return new WaitForSeconds(cooldown);

        disponible = true;
        jugador.NotificarEstadoPoder(true);    // el ícono vuelve a su color
    }



    // Lo que hace el poder (el cooldown empieza cuando termina)
    protected abstract IEnumerator Ejecutar();

    // Si el objeto se desactiva a mitad del poder, deja todo como estaba
    protected virtual void AlInterrumpir() { }

    protected virtual void OnDisable()
    {
        StopAllCoroutines();
        disponible = true;
        if (jugador != null) jugador.NotificarEstadoPoder(true);
        AlInterrumpir();
    }
}
