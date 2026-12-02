using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class FinCinematica : MonoBehaviour
{
    [SerializeField] private PlayableDirector director;
    
    [SerializeField] private string escenaJuego = "EscenaJuego";

    [Header("Saltar")]
    [SerializeField] private bool permitirSaltar = true;
    
    [SerializeField] private float saltarAlSegundo = -1f;

    private bool cargando = false;

    void Start()
    {
        if (director == null) director = GetComponent<PlayableDirector>();
        director.extrapolationMode = DirectorWrapMode.None; // que se detenga al final
        director.stopped += AlTerminar;
    }

    void Update()
    {
        if (!permitirSaltar || cargando) return;

        bool saltar =
            (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame ||
                                          Keyboard.current.enterKey.wasPressedThisFrame)) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        if (!saltar) return;

        if (saltarAlSegundo >= 0f && director.time < saltarAlSegundo)
            director.time = saltarAlSegundo;   // va directo al fundido a negro
        else
            CargarJuego();
    }

    private void AlTerminar(PlayableDirector d) => CargarJuego();

    
    public void CargarJuego()
    {
        if (cargando) return;
        cargando = true;
        director.stopped -= AlTerminar;
        SceneManager.LoadScene(escenaJuego);
    }
}
