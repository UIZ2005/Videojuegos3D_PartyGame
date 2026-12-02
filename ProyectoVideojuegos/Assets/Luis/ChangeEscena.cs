using UnityEngine;
using UnityEngine.SceneManagement;

public class ChangeEscena : MonoBehaviour
{
    public string Escena;
    void Start()
    {
        SceneManager.LoadScene(Escena);
    }
}
