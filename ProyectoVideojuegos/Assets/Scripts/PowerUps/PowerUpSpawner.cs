using UnityEngine;

public class PowerUpSpawner : MonoBehaviour
{
    [Header("Configuración del Spawner")]
    [SerializeField] private PowerUpFactory factory;
    [SerializeField] private PowerUpType tipoDePoder;
    [SerializeField] private float alturaSobreFlor = 1.2f;
    [SerializeField] private float tiempoEntreSpawns = 15f;
    [SerializeField] private bool spawnearAlIniciar = true;

    private PowerUp poderActual;
    private float temporizador;

    private void Start()
    {
        if (spawnearAlIniciar)
        {
            GenerarPoder();
        }
    }

    private void Update()
    {
        if (poderActual != null)
        {
            temporizador = 0f;
            return;
        }

        temporizador += Time.deltaTime;

        if (temporizador >= tiempoEntreSpawns)
        {
            GenerarPoder();
            temporizador = 0f;
        }
    }

    private void GenerarPoder()
    {
        if (factory == null) return;

        Vector3 posicionSpawn = transform.position + Vector3.up * alturaSobreFlor;
        poderActual = factory.CrearPowerUp(tipoDePoder, posicionSpawn);
    }

    private void OnDrawGizmos()
    {
        Vector3 posicionSpawn = transform.position + Vector3.up * alturaSobreFlor;

        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(transform.position, posicionSpawn);
        Gizmos.DrawWireSphere(posicionSpawn, 0.35f);
    }
}