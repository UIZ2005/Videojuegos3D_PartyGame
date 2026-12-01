
using System.Collections;
using UnityEngine;

public class Respawn : MonoBehaviour
{
    public Transform[] spawns;
    public Transform diamanteSpawn;

    private void OnTriggerEnter(Collider other)
    {
        Diamante diamante = other.GetComponent<Diamante>();

        if (diamante != null)
        {
            diamante.soltardiamante();
            Rigidbody rb = diamante.GetComponent<Rigidbody>();

            rb.isKinematic=true;
            rb.position = diamanteSpawn.position;
            rb.rotation = diamanteSpawn.rotation;
            rb.isKinematic = false;
        }

        movePlayer jugador = other.GetComponentInParent<movePlayer>();

        if (jugador == null)
            return;
        jugador.caer();
        reAparecer(jugador);
    }

    public void reAparecer(movePlayer jugador)
    {
        jugador.activarquieto();
        if (spawns == null || spawns.Length == 0)
        {
            Debug.LogWarning("No hay puntos de respawn asignados.");
            return;
        }
        int indiceAleatorio = Random.Range(0, spawns.Length);
        Transform spawnSeleccionado = spawns[indiceAleatorio];

        if (spawnSeleccionado == null)
            return;

        Rigidbody rb = jugador.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        else
        {
            jugador.transform.SetPositionAndRotation(
                spawnSeleccionado.position,
                spawnSeleccionado.rotation
            );
        }
        StartCoroutine(apareciendo(jugador, spawnSeleccionado));
    }
    IEnumerator apareciendo(movePlayer jugador, Transform spawnSeleccionado)
    {
        yield return new WaitForSeconds(0.5f);

        jugador.transform.SetPositionAndRotation(
                spawnSeleccionado.position,
                spawnSeleccionado.rotation
            );
        yield return new WaitForSeconds(2f);
        jugador.desactivarquieto();

        Rigidbody rb = jugador.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = false;
        }
        yield return null;
    }
}
