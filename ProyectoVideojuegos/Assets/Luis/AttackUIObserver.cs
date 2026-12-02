
using UnityEngine;
using UnityEngine.UI;

public class AttackUIObserver : MonoBehaviour
{
    [Header("Referencia al jugador")]
    public movePlayer jugador;

    [Header("Elemento visual")]
    public Image iconoAtaque;

    [Header("Colores")]
    public Color colorDisponible = Color.white;
    public Color colorCooldown = Color.gray;

    private void OnEnable()
    {
        if (jugador == null) return;

        // Suscribirse al evento
        jugador.OnAttackStateChanged += ActualizarEstado;

        // Consultar el estado actual al activarse
        ActualizarEstado(jugador.AtaqueDisponible);
    }

    private void OnDisable()
    {
        if (jugador == null) return;

        // Cancelar suscripción
        jugador.OnAttackStateChanged -= ActualizarEstado;
    }

    private void ActualizarEstado(bool disponible)
    {
        if (iconoAtaque == null) return;

        iconoAtaque.color = disponible
            ? colorDisponible
            : colorCooldown;
    }
}
