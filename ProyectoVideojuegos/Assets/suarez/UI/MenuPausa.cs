using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// ==========================================
// MENÚ DE PAUSA
// ==========================================
// IMPORTANTE: este script va en un objeto que SIEMPRE esté activo
// (por ejemplo CanvasPausa). El objeto que se activa y desactiva
// (PanelPausa) se arrastra al campo "Panel Pausa".
// Si el script estuviera en el panel desactivado, Update no se
// ejecutaría y Escape nunca abriría el menú.

public class MenuPausa : MonoBehaviour
{
    // ==========================================
    // ESTADO GLOBAL
    // ==========================================

    // Otros scripts (personajes, enemigos, etc.) pueden consultar
    // MenuPausa.IsPaused para ignorar su input mientras hay pausa.
    public static bool IsPaused { get; private set; }

    // ==========================================
    // CONFIGURACIÓN DEL INSPECTOR
    // ==========================================

    [Header("MENÚ")]

    [Tooltip("Panel que se muestra al pausar (PanelPausa).")]
    public GameObject panelPausa;

    [Header("ENTRADA")]

    [Tooltip("Permite abrir y cerrar el menú también con el botón Start de un control.")]
    public bool usarBotonStartDelControl = true;

    [Header("PAUSA")]

    [Tooltip("Pausa también los sonidos y la música mientras el menú está abierto.")]
    public bool pausarAudioAlPausar = true;

    [Tooltip("Muestra y libera el cursor al pausar, y lo deja como estaba al reanudar.")]
    public bool gestionarCursor = true;

    [Header("SONIDO")]

    [Tooltip("Se muestran cuando el sonido está ACTIVO. Ejemplo: SoundOn y ButtonSoundOn.")]
    public GameObject[] objetosSonidoActivo;

    [Tooltip("Se muestran cuando el sonido está SILENCIADO. Ejemplo: SoundOff y ButtonSoundOff.")]
    public GameObject[] objetosSonidoSilenciado;

    [Header("ESCENAS")]

    [Tooltip("Nombre exacto de la escena del lobby (debe estar en Build Settings).")]
    public string escenaLobby = "Lobby";

    // ==========================================
    // VARIABLES INTERNAS
    // ==========================================

    private const string ClaveSonido = "SonidoActivo";

    private bool sonidoActivo = true;

    private CursorLockMode cursorLockPrevio;
    private bool cursorVisiblePrevio;

    // ==========================================
    // INICIALIZACIÓN
    // ==========================================

    private void Awake()
    {
        IsPaused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (panelPausa != null)
            panelPausa.SetActive(false);

        // Recupera la preferencia de sonido guardada.
        sonidoActivo = PlayerPrefs.GetInt(ClaveSonido, 1) == 1;

        AplicarSonido(sonidoActivo);
    }

    private void OnDestroy()
    {
        // Si la escena se destruye estando en pausa,
        // el tiempo no se queda congelado en la siguiente.
        RestaurarEstadoGlobal();
    }

    // ==========================================
    // ENTRADA
    // ==========================================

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

    // ==========================================
    // PAUSAR / REANUDAR
    // (se pueden llamar desde el OnClick de un botón)
    // ==========================================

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

    // ==========================================
    // SONIDO
    // ==========================================

    // Botón "ON" (visible cuando hay sonido): lo desactiva.
    public void DesactivarSonido()
    {
        AplicarSonido(false);
    }

    // Botón "OFF" (visible cuando está silenciado): lo activa.
    public void ActivarSonido()
    {
        AplicarSonido(true);
    }

    // Alternativa: un solo botón que alterna.
    public void AlternarSonido()
    {
        AplicarSonido(!sonidoActivo);
    }

    private void AplicarSonido(bool activo)
    {
        sonidoActivo = activo;

        // Silencia o restaura TODOS los sonidos del juego.
        AudioListener.volume = activo ? 1f : 0f;

        PlayerPrefs.SetInt(ClaveSonido, activo ? 1 : 0);

        ActualizarVisualSonido();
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

    // ==========================================
    // ESCENAS
    // ==========================================

    // Para el OnClick del botón Home sin parámetro:
    // carga la escena escrita en "Escena Lobby".
    public void IrAlLobby()
    {
        CargarEscena(escenaLobby);
    }

    // Para el OnClick con parámetro: en el Inspector del botón
    // escribes el nombre de la escena en el campo de texto.
    public void CargarEscena(string nombreEscena)
    {
        if (string.IsNullOrEmpty(nombreEscena))
        {
            Debug.LogWarning("MenuPausa: el nombre de la escena está vacío.");
            return;
        }

        // Muy importante: si no se restaura el tiempo,
        // la nueva escena empieza congelada.
        RestaurarEstadoGlobal();

        SceneManager.LoadScene(nombreEscena);
    }

    // ==========================================
    // UTILIDAD
    // ==========================================

    private void RestaurarEstadoGlobal()
    {
        IsPaused = false;

        Time.timeScale = 1f;

        AudioListener.pause = false;
    }
}