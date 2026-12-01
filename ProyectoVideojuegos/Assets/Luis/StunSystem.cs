using UnityEngine;

public class StunSystem : MonoBehaviour
{
    [Header("Stun")]
    public bool estaStuneado = false;

    private float tiempoStun = 0f;

    private movePlayer jugador;
    private AudioSource audioSource;
    public AudioClip audioClip;
    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        jugador = GetComponent<movePlayer>();
    }

    public void AplicarStun(float duracion)
    {
        if (estaStuneado) return;

        estaStuneado = true;
        tiempoStun = duracion;
        audioSource.PlayOneShot(audioClip);
        jugador.anim.SetBool("stun", true);
        jugador.activarquieto();
    }

    private void Update()
    {
        if (!estaStuneado)
            return;

        tiempoStun -= Time.deltaTime;

        if (tiempoStun <= 0f)
        {
            TerminarStun();
        }
    }

    private void TerminarStun()
    {
        estaStuneado = false;
        tiempoStun = 0f;

        jugador.anim.SetBool("stun", false);
        jugador.desactivarquieto();
    }
}