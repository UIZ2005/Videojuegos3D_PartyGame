using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// ==========================================
// PLAYER SELECTION MANAGER
// ==========================================

public class PlayerSelectionManager : MonoBehaviour
{
    // ==========================================
    // CLASE: INTERFAZ DE CADA JUGADOR
    // ==========================================

    [System.Serializable]
    public class PlayerCardUI
    {
        [Header("Panel principal")]
        public GameObject panel;

        [Header("Estado visual")]
        [Tooltip("CanvasGroup del panel, controla la opacidad.")]
        public CanvasGroup canvasGroup;

        [Tooltip("Imagen de marco (hijo del panel) que se enciende al explorar o confirmar.")]
        public Image borde;

        [Tooltip("Opcional: texto o imagen 'LISTO' que aparece al confirmar.")]
        public GameObject etiquetaListo;

        [Header("Elementos gráficos RawImage")]
        public RawImage personaje;
        public RawImage nombre;

        public RawImage iconoHabilidad1;
        public TMP_Text textoHabilidad1;

        public RawImage iconoHabilidad2;
        public TMP_Text textoHabilidad2;
    }

    // ==========================================
    // CLASE: RECURSOS DE CADA PERSONAJE
    // ==========================================

    [System.Serializable]
    public class CharacterVisuals
    {
        [Header("Identificación")]
        public string nombrePersonaje;

        [Header("Color del elemento")]
        public Color colorElemento = Color.white;

        [Header("Recursos gráficos - Sprite")]
        public Sprite personaje;
        public Sprite nombre;

        public Sprite iconoHabilidad1;
        [TextArea(2, 5)] public string textoHabilidad1;

        public Sprite iconoHabilidad2;
        [TextArea(2, 5)] public string textoHabilidad2;

        [Header("Fondo de la tarjeta")]
        public Sprite fondo;

        [Header("Recursos para el videojuego")]
        public GameObject characterPrefab;
    }

    // ==========================================
    // CLASE: ESTADO DE CADA JUGADOR
    // ==========================================

    private class PlayerSlot
    {
        public bool active;
        public bool confirmed;

        public InputDevice device;

        public int characterIndex;

        public int lastHorizontalDirection;

        public float lastStepTime = -10f;

        public int joinedFrame;
    }

    // ==========================================
    // CONFIGURACIÓN DEL INSPECTOR
    // ==========================================

    [Header("TARJETAS DE LOS JUGADORES")]

    [Tooltip("Orden: Player 1, Player 2, Player 3 y Player 4.")]
    public PlayerCardUI[] playerCards = new PlayerCardUI[4];

    [Header("RECURSOS GRÁFICOS DE LOS PERSONAJES")]

    [Tooltip("Orden: Agua, Fuego, Viento y Rayo.")]
    public CharacterVisuals[] characterVisuals = new CharacterVisuals[4];

    [Header("BOTÓN DE INICIAR")]
    public GameObject btnIniciar;

    [Header("EFECTOS DE SELECCIÓN")]
    public float escalaExplorando = 1f;
    public float escalaConfirmado = 1.06f;
    public float alphaExplorando = 0.75f;
    public float alphaConfirmado = 1f;
    public float velocidadAnimacion = 12f;
    public float velocidadPulso = 4f;

    [Header("NAVEGACIÓN")]
    [Tooltip("Tiempo mínimo entre un cambio de personaje y el siguiente. Evita que una sola pulsación avance dos personajes.")]
    public float tiempoEntrePasos = 0.2f;

    [Tooltip("Muestra en la consola cada cambio de personaje (para depurar).")]
    public bool mostrarMensajesNavegacion = false;

    [Header("SONIDOS DE SELECCIÓN")]

    [Tooltip("AudioSource que reproducirá los sonidos del menú.")]
    public AudioSource audioSourceSonidos;

    [Tooltip("Sonido que se reproduce al cambiar de personaje.")]
    public AudioClip sonidoCambioPersonaje;

    [Tooltip("Sonido que se reproduce al confirmar un personaje.")]
    public AudioClip sonidoConfirmacion;

    [Range(0f, 1f)]
    public float volumenSonidos = 1f;

    // ==========================================
    // VARIABLES INTERNAS
    // ==========================================

    private PlayerSlot[] players = new PlayerSlot[4];

    public static List<GameObject> SelectedPlayerPrefabs =
        new List<GameObject>();

    public static List<Sprite> SelectedPlayerSprites =
        new List<Sprite>();

    public static List<InputDevice> SelectedPlayerDevices =
        new List<InputDevice>();

    private InputSystem_Actions controls;

    // ==========================================
    // CONTADORES
    // ==========================================

    public int ActivePlayerCount
    {
        get
        {
            int count = 0;

            for (int i = 0; i < players.Length; i++)
            {
                if (players[i].active)
                    count++;
            }

            return count;
        }
    }

    public int ConfirmedPlayerCount
    {
        get
        {
            int count = 0;

            for (int i = 0; i < players.Length; i++)
            {
                if (players[i].active && players[i].confirmed)
                    count++;
            }

            return count;
        }
    }

    // ==========================================
    // INICIALIZACIÓN
    // ==========================================

    private void Awake()
    {
        for (int i = 0; i < players.Length; i++)
        {
            players[i] = new PlayerSlot();
            players[i].characterIndex = -1;

            ClearPlayerUI(i);
            ResetCardVisual(i);

            PlayerCardUI card = GetCard(i);

            if (card != null && card.panel != null)
                card.panel.SetActive(false);
        }

        SelectedPlayerPrefabs.Clear();
        SelectedPlayerSprites.Clear();
        SelectedPlayerDevices.Clear();

        UpdateStartButton();
    }

    // ==========================================
    // INPUT SYSTEM
    // ==========================================

    private void OnEnable()
    {
        if (controls == null)
            controls = new InputSystem_Actions();

        controls.Menu.Join.performed += OnJoinPerformed;
        controls.Menu.Navigate.performed += OnNavigatePerformed;
        controls.Menu.Navigate.canceled += OnNavigateCanceled;
        controls.Menu.Confirm.performed += OnConfirmPerformed;
        controls.Menu.Cancel.performed += OnCancelPerformed;

        controls.Menu.Enable();
    }

    private void OnDisable()
    {
        if (controls == null)
            return;

        controls.Menu.Join.performed -= OnJoinPerformed;
        controls.Menu.Navigate.performed -= OnNavigatePerformed;
        controls.Menu.Navigate.canceled -= OnNavigateCanceled;
        controls.Menu.Confirm.performed -= OnConfirmPerformed;
        controls.Menu.Cancel.performed -= OnCancelPerformed;

        controls.Menu.Disable();
    }

    // ==========================================
    // ANIMACIÓN DE LAS TARJETAS
    // ==========================================

    private void Update()
    {
        for (int i = 0; i < players.Length; i++)
            AnimateCard(i);
    }

    private void AnimateCard(int i)
    {
        PlayerCardUI card = GetCard(i);

        if (card == null || card.panel == null || !card.panel.activeSelf)
            return;

        PlayerSlot slot = players[i];
        bool confirmed = slot.confirmed;

        float targetScale = confirmed ? escalaConfirmado : escalaExplorando;
        float targetAlpha = confirmed ? alphaConfirmado : alphaExplorando;

        Color targetBorder = Color.white;

        if (characterVisuals != null &&
            slot.characterIndex >= 0 &&
            slot.characterIndex < characterVisuals.Length)
        {
            targetBorder =
                characterVisuals[slot.characterIndex].colorElemento;
        }

        // Confirmado: borde sólido.
        // Explorando: borde que pulsa suavemente.
        targetBorder.a = confirmed
            ? 1f
            : 0.35f + 0.25f *
              (Mathf.Sin(Time.unscaledTime * velocidadPulso) * 0.5f + 0.5f);

        float t = Time.unscaledDeltaTime * velocidadAnimacion;

        card.panel.transform.localScale = Vector3.Lerp(
            card.panel.transform.localScale,
            Vector3.one * targetScale,
            t);

        if (card.canvasGroup != null)
        {
            card.canvasGroup.alpha = Mathf.Lerp(
                card.canvasGroup.alpha,
                targetAlpha,
                t);
        }

        if (card.borde != null)
        {
            card.borde.color = Color.Lerp(
                card.borde.color,
                targetBorder,
                t);
        }

        if (card.etiquetaListo != null)
            card.etiquetaListo.SetActive(confirmed);
    }

    private void ResetCardVisual(int i)
    {
        PlayerCardUI card = GetCard(i);

        if (card == null)
            return;

        if (card.panel != null)
            card.panel.transform.localScale =
                Vector3.one * escalaExplorando;

        if (card.canvasGroup != null)
            card.canvasGroup.alpha = alphaExplorando;

        if (card.borde != null)
            card.borde.color = new Color(1f, 1f, 1f, 0f);

        if (card.etiquetaListo != null)
            card.etiquetaListo.SetActive(false);
    }

    // ==========================================
    // OBTENER TARJETA
    // ==========================================

    private PlayerCardUI GetCard(int playerIndex)
    {
        if (playerCards == null ||
            playerIndex < 0 ||
            playerIndex >= playerCards.Length)
        {
            return null;
        }

        return playerCards[playerIndex];
    }

    // ==========================================
    // SONIDOS
    // ==========================================

    private void ReproducirSonido(AudioClip clip)
    {
        if (audioSourceSonidos == null || clip == null)
            return;

        audioSourceSonidos.PlayOneShot(clip, volumenSonidos);
    }

    // ==========================================
    // CONVERSIÓN SPRITE A RAWIMAGE
    // ==========================================

    private void SetSprite(RawImage target, Sprite sprite)
    {
        if (target == null)
            return;

        target.texture = sprite != null ? sprite.texture : null;

        // Si el Sprite ocupa toda la textura,
        // no es necesario modificar los UV.
        // Para sprites recortados de atlas,
        // se debe utilizar otra configuración.
    }

    // ==========================================
    // ASIGNAR TEXTO A TEXTMESHPRO
    // ==========================================

    private void SetTexto(TMP_Text target, string texto)
    {
        if (target == null)
            return;

        target.text = texto ?? string.Empty;
    }

    // ==========================================
    // LIMPIAR INTERFAZ
    // ==========================================

    private void ClearPlayerUI(int playerIndex)
    {
        PlayerCardUI card = GetCard(playerIndex);

        if (card == null)
            return;

        SetSprite(card.personaje, null);
        SetSprite(card.nombre, null);

        SetSprite(card.iconoHabilidad1, null);
        SetTexto(card.textoHabilidad1, "");

        SetSprite(card.iconoHabilidad2, null);
        SetTexto(card.textoHabilidad2, "");

        if (card.panel != null)
        {
            Image background = card.panel.GetComponent<Image>();

            if (background != null)
                background.sprite = null;
        }
    }

    // ==========================================
    // UNIR JUGADORES
    // ==========================================

    private void OnJoinPerformed(InputAction.CallbackContext context)
    {
        InputDevice device = context.control.device;

        if (!(device is Gamepad) && !(device is Keyboard))
            return;

        if (FindPlayerByDevice(device) >= 0)
            return;

        int slot = FindFreePlayerSlot();

        if (slot < 0)
            return;

        Debug.Log($"Jugador {slot} unido con {device.displayName}");

        PlayerCardUI card = GetCard(slot);

        if (card == null || card.panel == null)
            return;

        players[slot].active = true;
        players[slot].device = device;
        players[slot].joinedFrame = Time.frameCount;
        players[slot].characterIndex = FindFirstAvailableCharacter();

        ResetCardVisual(slot);
        card.panel.SetActive(true);

        RefreshPlayerUI(slot);
        RefreshStoredSelections();
        UpdateStartButton();
    }

    // ==========================================
    // NAVEGACIÓN DE PERSONAJES
    // ==========================================

    private void OnNavigatePerformed(InputAction.CallbackContext context)
    {
        int playerIndex = FindPlayerByDevice(context.control.device);

        if (playerIndex < 0 || players[playerIndex].confirmed)
            return;

        Vector2 movement = context.ReadValue<Vector2>();
        float x = movement.x;
        int direction;

        // Zona muerta con "histéresis": hay que pasar de 0.6 para avanzar
        // y volver por debajo de 0.3 para poder avanzar otra vez.
        // Así el temblor de un stick o eventos repetidos no cuentan como otra pulsación.
        if (x < -0.6f)
            direction = -1;
        else if (x > 0.6f)
            direction = 1;
        else
        {
            if (Mathf.Abs(x) < 0.3f)
                players[playerIndex].lastHorizontalDirection = 0;
            return;
        }

        if (direction == players[playerIndex].lastHorizontalDirection)
            return;

        players[playerIndex].lastHorizontalDirection = direction;

        // Si llega otro evento casi al mismo tiempo (doble disparo), se ignora
        if (Time.unscaledTime - players[playerIndex].lastStepTime < tiempoEntrePasos)
            return;

        players[playerIndex].lastStepTime = Time.unscaledTime;
        NavigateCharacter(playerIndex, direction);
    }

    private void OnNavigateCanceled(
        InputAction.CallbackContext context)
    {
        int playerIndex = FindPlayerByDevice(context.control.device);

        if (playerIndex >= 0)
            players[playerIndex].lastHorizontalDirection = 0;
    }

    // ==========================================
    // CONFIRMAR CON INPUT
    // ==========================================

    private void OnConfirmPerformed(
        InputAction.CallbackContext context)
    {
        int playerIndex = FindPlayerByDevice(context.control.device);

        if (playerIndex < 0)
            return;

        if (players[playerIndex].joinedFrame == Time.frameCount)
            return;

        ConfirmCharacter(playerIndex);
    }

    // ==========================================
    // CANCELAR / SALIR
    // ==========================================

    private void OnCancelPerformed(
        InputAction.CallbackContext context)
    {
        int playerIndex = FindPlayerByDevice(context.control.device);

        if (playerIndex < 0)
            return;

        // Si estaba confirmado, vuelve a seleccionar.
        if (players[playerIndex].confirmed)
        {
            players[playerIndex].confirmed = false;

            RefreshStoredSelections();
            UpdateStartButton();

            return;
        }

        PlayerCardUI card = GetCard(playerIndex);

        if (card != null && card.panel != null)
            card.panel.SetActive(false);

        ClearPlayerUI(playerIndex);
        ResetCardVisual(playerIndex);

        players[playerIndex] = new PlayerSlot();
        players[playerIndex].characterIndex = -1;

        RefreshStoredSelections();
        UpdateStartButton();
    }

    // ==========================================
    // BUSCAR JUGADORES
    // ==========================================

    private int FindPlayerByDevice(InputDevice device)
    {
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i].active && players[i].device == device)
                return i;
        }

        return -1;
    }

    private int FindFreePlayerSlot()
    {
        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].active)
                return i;
        }

        return -1;
    }

    // ==========================================
    // DISPONIBILIDAD DE PERSONAJES
    // ==========================================

    private int FindFirstAvailableCharacter()
    {
        if (characterVisuals == null)
            return -1;

        for (int i = 0; i < characterVisuals.Length; i++)
        {
            if (IsCharacterAvailable(i, -1))
                return i;
        }

        return -1;
    }

    private bool IsCharacterAvailable(
        int characterIndex,
        int requestingPlayer)
    {
        if (characterVisuals == null ||
            characterIndex < 0 ||
            characterIndex >= characterVisuals.Length)
        {
            return false;
        }

        for (int i = 0; i < players.Length; i++)
        {
            if (i != requestingPlayer &&
                players[i].active &&
                players[i].confirmed &&
                players[i].characterIndex == characterIndex)
            {
                return false;
            }
        }

        return true;
    }

    // ==========================================
    // CAMBIAR PERSONAJE
    // ==========================================

    private void NavigateCharacter(int playerIndex, int direction)
    {
        if (players[playerIndex].confirmed)
            return;

        if (characterVisuals == null || characterVisuals.Length == 0)
            return;

        int count = characterVisuals.Length;
        int currentIndex = players[playerIndex].characterIndex;

        if (currentIndex < 0)
        {
            currentIndex = FindFirstAvailableCharacter();

            if (currentIndex < 0)
                return;
        }

        for (int i = 0; i < count; i++)
        {
            currentIndex += direction;

            if (currentIndex < 0)
                currentIndex = count - 1;
            else if (currentIndex >= count)
                currentIndex = 0;

            if (IsCharacterAvailable(currentIndex, playerIndex))
            {
                int indiceAnterior =
                    players[playerIndex].characterIndex;

                players[playerIndex].characterIndex = currentIndex;
                RefreshPlayerUI(playerIndex);

                if (mostrarMensajesNavegacion)
                    Debug.Log($"[Selección] Jugador {playerIndex + 1} ({players[playerIndex].device.displayName}) " +
                              $"dirección {direction} → personaje {currentIndex} ({characterVisuals[currentIndex].nombrePersonaje})");

                // Suena solo cuando la carta cambia realmente.
                if (currentIndex != indiceAnterior)
                    ReproducirSonido(sonidoCambioPersonaje);

                return;
            }
        }
    }

    // ==========================================
    // ACTUALIZAR TARJETA COMPLETA
    // ==========================================

    private void RefreshPlayerUI(int playerIndex)
    {
        PlayerCardUI card = GetCard(playerIndex);

        if (card == null)
            return;

        int characterIndex = players[playerIndex].characterIndex;

        if (characterVisuals == null ||
            characterIndex < 0 ||
            characterIndex >= characterVisuals.Length)
        {
            ClearPlayerUI(playerIndex);
            return;
        }

        CharacterVisuals character =
            characterVisuals[characterIndex];

        if (character == null)
            return;

        SetSprite(card.personaje, character.personaje);
        SetSprite(card.nombre, character.nombre);

        SetSprite(card.iconoHabilidad1, character.iconoHabilidad1);
        SetTexto(card.textoHabilidad1, character.textoHabilidad1);

        SetSprite(card.iconoHabilidad2, character.iconoHabilidad2);
        SetTexto(card.textoHabilidad2, character.textoHabilidad2);

        if (card.panel != null)
        {
            Image background =
                card.panel.GetComponent<Image>();

            if (background != null)
                background.sprite = character.fondo;
        }
    }

    // ==========================================
    // CONFIRMAR PERSONAJE
    // ==========================================

    private void ConfirmCharacter(int playerIndex)
    {
        if (players[playerIndex].confirmed)
            return;

        int characterIndex =
            players[playerIndex].characterIndex;

        if (characterIndex < 0 ||
            characterIndex >= characterVisuals.Length)
        {
            return;
        }

        if (!IsCharacterAvailable(characterIndex, playerIndex))
        {
            int nuevoIndice = FindFirstAvailableCharacter();

            players[playerIndex].characterIndex = nuevoIndice;
            RefreshPlayerUI(playerIndex);

            if (nuevoIndice >= 0 && nuevoIndice != characterIndex)
                ReproducirSonido(sonidoCambioPersonaje);

            return;
        }

        CharacterVisuals character =
            characterVisuals[characterIndex];

        if (character.characterPrefab == null ||
            character.personaje == null)
        {
            return;
        }

        players[playerIndex].confirmed = true;

        ReproducirSonido(sonidoConfirmacion);

        RefreshStoredSelections();
        RefreshOtherPlayerSelections();
        UpdateStartButton();
    }

    // ==========================================
    // ACTUALIZAR SELECCIONES DE OTROS JUGADORES
    // ==========================================

    private void RefreshOtherPlayerSelections()
    {
        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].active || players[i].confirmed)
                continue;

            int currentIndex = players[i].characterIndex;

            if (!IsCharacterAvailable(currentIndex, i))
            {
                players[i].characterIndex =
                    FindFirstAvailableCharacter();

                RefreshPlayerUI(i);
            }
        }
    }

    // ==========================================
    // GUARDAR SELECCIONES
    // ==========================================

    private void RefreshStoredSelections()
    {
        SelectedPlayerPrefabs.Clear();
        SelectedPlayerSprites.Clear();
        SelectedPlayerDevices.Clear();

        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].active || !players[i].confirmed)
                continue;

            int characterIndex =
                players[i].characterIndex;

            if (characterIndex < 0 ||
                characterIndex >= characterVisuals.Length)
            {
                continue;
            }

            CharacterVisuals character =
                characterVisuals[characterIndex];

            SelectedPlayerPrefabs.Add(character.characterPrefab);
            SelectedPlayerSprites.Add(character.personaje);
            SelectedPlayerDevices.Add(players[i].device);
        }
    }

    // ==========================================
    // PREPARAR PARTIDA
    // ==========================================

    public bool PrepareMatchConfiguration()
    {
        int activePlayers = 0;
        int confirmedPlayers = 0;

        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].active)
                continue;

            activePlayers++;

            if (players[i].confirmed)
                confirmedPlayers++;

            int characterIndex = players[i].characterIndex;

            if (characterVisuals == null ||
                characterIndex < 0 ||
                characterIndex >= characterVisuals.Length)
            {
                return false;
            }

            CharacterVisuals character =
                characterVisuals[characterIndex];

            if (character.characterPrefab == null ||
                character.personaje == null)
            {
                return false;
            }
        }

        if (activePlayers < 2 ||
            activePlayers > 4 ||
            confirmedPlayers != activePlayers)
        {
            return false;
        }

        return true;
    }

    // ==========================================
    // INICIAR PARTIDA
    // ==========================================

    public void OnConfirmSelectionButton()
    {
        if (!PrepareMatchConfiguration())
            return;

        SceneManager.LoadScene("CinematicaInicial");
    }

    // ==========================================
    // BOTÓN DE INICIAR
    // ==========================================

    private void UpdateStartButton()
    {
        if (btnIniciar == null)
            return;

        Button button = btnIniciar.GetComponent<Button>();

        if (button == null)
            return;

        int activePlayers = 0;
        int confirmedPlayers = 0;

        for (int i = 0; i < players.Length; i++)
        {
            if (players[i].active)
            {
                activePlayers++;

                if (players[i].confirmed)
                    confirmedPlayers++;
            }
        }

        button.interactable =
            activePlayers >= 2 &&
            confirmedPlayers == activePlayers;
    }
}