using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MenuPausa : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("MENÚ")]
    [Tooltip("Panel que se muestra al pausar.")]
    public GameObject panelPausa;

    [Header("ENTRADA")]
    public bool usarBotonStartDelControl = true;

    [Header("PAUSA")]
    [Tooltip("Pausa el audio del juego mientras el menú está abierto.")]
    public bool pausarAudioAlPausar = true;

    [Tooltip("Muestra y libera el cursor al pausar.")]
    public bool gestionarCursor = true;

    [Header("SONIDO")]
    public GameObject[] objetosSonidoActivo;
    public GameObject[] objetosSonidoSilenciado;

    [Tooltip("Fuentes del menú que están fuera de CanvasPausa. Las fuentes dentro de CanvasPausa se detectan automáticamente.")]
    public AudioSource[] fuentesSonidoMenuAdicionales;

    [Tooltip("Fuente que reproducirá el sonido de apertura. Si se deja vacía, se usará la primera fuente del menú detectada.")]
    public AudioSource fuenteSonidoApertura;

    [Tooltip("Clip que se reproduce al abrir el menú.")]
    public AudioClip sonidoApertura;

    [Range(0f, 1f)]
    public float volumenSonidoApertura = 1f;

    [Header("ESCENAS")]
    public string escenaLobby = "Lobby";

    private const string ClaveSonido = "SonidoActivo";

    private bool sonidoActivo = true;
    private CursorLockMode cursorLockPrevio;
    private bool cursorVisiblePrevio;

    private readonly List<AudioSource> fuentesSonidoMenu = new List<AudioSource>();

    private void Awake()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (panelPausa != null)
            panelPausa.SetActive(false);

        RegistrarFuentesSonidoMenu();

        sonidoActivo = PlayerPrefs.GetInt(ClaveSonido, 1) == 1;
        AplicarSonido(sonidoActivo);
    }

    private void OnDestroy()
    {
        RestaurarEstadoGlobal();
    }

    private void Update()
    {
        if (SePresionoPausa())
            AlternarPausa();
    }

    private bool SePresionoPausa()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            return true;

        if (usarBotonStartDelControl)
        {
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                if (Gamepad.all[i].startButton.wasPressedThisFrame)
                    return true;
            }
        }

        return false;
    }

    public void AlternarPausa()
    {
        if (IsPaused)
            Reanudar();
        else
            Pausar();
    }

    public void Pausar()
    {
        if (IsPaused)
            return;

        RegistrarFuentesSonidoMenu();

        IsPaused = true;

        if (panelPausa != null)
            panelPausa.SetActive(true);

        Time.timeScale = 0f;

        if (pausarAudioAlPausar)
            AudioListener.pause = true;

        if (gestionarCursor)
        {
            cursorLockPrevio = Cursor.lockState;
            cursorVisiblePrevio = Cursor.visible;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        ReproducirSonidoApertura();
    }

    public void Reanudar()
    {
        if (!IsPaused)
            return;

        IsPaused = false;

        if (panelPausa != null)
            panelPausa.SetActive(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (gestionarCursor)
        {
            Cursor.lockState = cursorLockPrevio;
            Cursor.visible = cursorVisiblePrevio;
        }
    }

    public void DesactivarSonido()
    {
        AplicarSonido(false);
    }

    public void ActivarSonido()
    {
        AplicarSonido(true);
    }

    public void AlternarSonido()
    {
        AplicarSonido(!sonidoActivo);
    }

    private void AplicarSonido(bool activo)
    {
        sonidoActivo = activo;

        // Este control silencia o restaura todo el audio, incluido el menú.
        AudioListener.volume = activo ? 1f : 0f;

        PlayerPrefs.SetInt(ClaveSonido, activo ? 1 : 0);
        PlayerPrefs.Save();

        ActualizarVisualSonido();
    }

    private void RegistrarFuentesSonidoMenu()
    {
        fuentesSonidoMenu.Clear();

        // Busca fuentes en CanvasPausa y sus hijos, incluidos los objetos inactivos.
        AudioSource[] fuentesEnCanvas = GetComponentsInChildren<AudioSource>(true);

        for (int i = 0; i < fuentesEnCanvas.Length; i++)
            AgregarFuenteMenu(fuentesEnCanvas[i]);

        // Permite incluir fuentes que estén fuera de CanvasPausa.
        if (fuentesSonidoMenuAdicionales != null)
        {
            for (int i = 0; i < fuentesSonidoMenuAdicionales.Length; i++)
                AgregarFuenteMenu(fuentesSonidoMenuAdicionales[i]);
        }

        AgregarFuenteMenu(fuenteSonidoApertura);

        // Estas fuentes pueden reproducirse aunque AudioListener.pause esté activo.
        for (int i = 0; i < fuentesSonidoMenu.Count; i++)
            fuentesSonidoMenu[i].ignoreListenerPause = true;
    }

    private void AgregarFuenteMenu(AudioSource fuente)
    {
        if (fuente != null && !fuentesSonidoMenu.Contains(fuente))
            fuentesSonidoMenu.Add(fuente);
    }

    private void ReproducirSonidoApertura()
    {
        if (sonidoApertura == null)
            return;

        AudioSource fuente = fuenteSonidoApertura;

        if (fuente == null && fuentesSonidoMenu.Count > 0)
            fuente = fuentesSonidoMenu[0];

        if (fuente == null)
        {
            Debug.LogWarning(
                "MenuPausa: asigna una fuente de audio para reproducir el sonido de apertura."
            );
            return;
        }

        // Se aplica también aquí por si la fuente fue asignada en tiempo de ejecución.
        fuente.ignoreListenerPause = true;
        fuente.PlayOneShot(sonidoApertura, volumenSonidoApertura);
    }

    private void ActualizarVisualSonido()
    {
        SetActivos(objetosSonidoActivo, sonidoActivo);
        SetActivos(objetosSonidoSilenciado, !sonidoActivo);
    }

    private void SetActivos(GameObject[] objetos, bool activo)
    {
        if (objetos == null)
            return;

        for (int i = 0; i < objetos.Length; i++)
        {
            if (objetos[i] != null)
                objetos[i].SetActive(activo);
        }
    }

    public void IrAlLobby()
    {
        CargarEscena(escenaLobby);
    }

    public void CargarEscena(string nombreEscena)
    {
        if (string.IsNullOrEmpty(nombreEscena))
        {
            Debug.LogWarning("MenuPausa: el nombre de la escena está vacío.");
            return;
        }

        RestaurarEstadoGlobal();
        SceneManager.LoadScene(nombreEscena);
    }

    private void RestaurarEstadoGlobal()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
    public void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // en el editor, detiene el Play
#else
        Application.Quit();                              // en el juego compilado, cierra el juego
#endif
    }
}