using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class movePlayer : MonoBehaviour
{
    private Vector2 moveInput;
    private Vector2 lookInput;

    [Header("Movimiento")]
    public float speed = 5f;
    public float jumpForce = 5f;
    public float dashForce = 12f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 1f;

    private bool haciendoDash = false;
    private bool dashDisponible = true;

    [Header("Sonido Pasos")]
    public AudioClip sonidoPasos;
    [Range(0f, 1f)] public float volumenPasos = 1f;
    private AudioSource pasosAudioSource;

    [Header("Cooldown Ataque")]
    public float attackCooldown = 3f;
    private bool ataqueDisponible = true;
    // Evento Observer
    public event Action<bool> OnAttackStateChanged;
    // Permite consultar el estado actual
    public bool AtaqueDisponible => ataqueDisponible;

    [Header("Burbuja (Player 1)")]
    public GameObject burbujaPrefab;
    public Transform puntoAtaque;

    [Header("viento (Player 3)")]
    private bool segundoSalto = true;
    public GameObject tornado;

    [Header("Rayo (Player 4)")]
    public float rayoDashForce = 80f;
    public float rayoDashDuration = 0.2f;
    public GameObject particulasRayoPrefab;
    public AudioClip sonidoDashRayo;

    [Header("Mira")]
    public float rotationSpeed = 15f;
    public Camera camara;
    public bool apuntar = false;

    [Header("Objetivos")]
    public GameObject canvaObj;
    public TextMeshProUGUI textoObjetivo;

    private Rigidbody rb;

    [Header("Salto")]
    public Transform puntoPiso;
    public float groundCheckRadius = 0.2f;
    public LayerMask piso;
    public bool estaPiso;

    [Header("Paredes (evitar pegarse o trepar)")]
    public float maxPendiente = 50f;
    public float radioCuerpo = 0.4f;
    public float alturaCuerpo = 1.2f;
    public float distanciaPared = 0.15f;
    public LayerMask capasParedes;

    [Header("Coyote Time")]
    public float coyoteTime = 0.15f;
    private float coyoteTimeCounter;

    [Header("Sistema de poderes")]
    public Transform puntoAgarrePoder;
    public float radioInteraccion = 2f;
    public LayerMask capaPoderes;
    public float fuerzaUsoHaciaAdelante = 10f;
    public float fuerzaUsoHaciaArriba = 5f;

    [Header("Ground Pound")]
    private bool haciendoGroundPound = false;
    private GroundPound groundPoundActivo;

    [Header("attach diamante")]
    public Transform diamante;
    private PowerUp poderSostenido;
    private bool quieto = false;
    public bool condiamante = false;

    [Header("Skins")]
    public GameObject[] players;
    public int numplayer;
    public Animator anim;
    private AudioSource audioSource;
    public AudioClip[] audioClip;

    // poder de dash fuego
    private PoderElemental poderElemental;
    private bool bloqueadoPorPoder = false;
    private bool empujado = false;
    private Coroutine rutinaEmpuje;

    public void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        pasosAudioSource = gameObject.AddComponent<AudioSource>();
        pasosAudioSource.loop = true;
        pasosAudioSource.playOnAwake = false;
        if (audioSource != null)
        {
            pasosAudioSource.spatialBlend = audioSource.spatialBlend;
            pasosAudioSource.minDistance = audioSource.minDistance;
            pasosAudioSource.maxDistance = audioSource.maxDistance;
        }

        rb = GetComponent<Rigidbody>();
        rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        Cursor.lockState = CursorLockMode.Locked;
    }
    private void Start()
    {
        OnAttackStateChanged?.Invoke(ataqueDisponible);
    }

    private void OnMira(InputValue context)
    {
        if (!context.isPressed) return;
        apuntar = !apuntar;
    }

    private void OnAttack(InputValue context)
    {
        if (!context.isPressed) return;

        // Evita que PoderElemental intercepte al Personaje 4, manteniendo intactos los demás personajes
        if (numplayer != 4)
        {
            if (numplayer > 0 && numplayer <= players.Length && players[numplayer - 1] != null)
                poderElemental = players[numplayer - 1].GetComponent<PoderElemental>();

            if (poderElemental != null)
            {
                poderElemental.IntentarActivar();
                return;
            }
        }

        if (!ataqueDisponible) return;
        if (quieto || haciendoGroundPound || haciendoDash) return;

        // Reproduce el sonido de ataque general solo si no es Player 4 (o si Player 4 aún no tiene su clip propio)
        if (audioClip[3] != null)
        {
            audioSource.PlayOneShot(audioClip[3]);
        }

        switch (numplayer)
        {
            case 1:
                attackCooldown = 3f;
                GameObject ataque = Instantiate(
                    burbujaPrefab,
                    puntoAtaque.position,
                    puntoAtaque.rotation
                );
                BubbleAttack burbuja = ataque.GetComponent<BubbleAttack>();
                burbuja.Inicializar(numplayer);
                break;
            case 2:
                break;
            case 3:
                if (segundoSalto)
                {
                    StartCoroutine(activartornado());
                    Vector3 velocidad = rb.linearVelocity;
                    velocidad.y = 0f;
                    rb.linearVelocity = velocidad;
                    rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                    segundoSalto = false;
                }
                break;
            case 4:
                attackCooldown = 6f;
                if (audioSource != null && sonidoDashRayo != null)
                {
                    audioSource.clip = null;
                    audioSource.PlayOneShot(sonidoDashRayo);
                }
                StartCoroutine(DashRayoEspecial());
                break;
        }
        StartCoroutine(CooldownAttack());
    }

    IEnumerator activartornado()
    {
        tornado.SetActive(true);
        yield return new WaitForSeconds(1.2f);
        tornado.SetActive(false);
    }

    IEnumerator CooldownAttack()
    {
        // Comienza el cooldown
        ataqueDisponible = false;

        // Notificar a los observadores
        OnAttackStateChanged?.Invoke(false);

        yield return new WaitForSeconds(attackCooldown);

        // Termina el cooldown
        ataqueDisponible = true;

        // Notificar que vuelve a estar disponible
        OnAttackStateChanged?.Invoke(true);
    }

    IEnumerator DashRayoEspecial()
    {
        haciendoDash = true;

        // 1. Ocultar el modelo del Personaje 4 para que parezca que se transforma en rayo
        Renderer[] renderersJugador = null;
        if (numplayer > 0 && numplayer <= players.Length && players[numplayer - 1] != null)
        {
            renderersJugador = players[numplayer - 1].GetComponentsInChildren<Renderer>();
            foreach (var r in renderersJugador)
            {
                r.enabled = false;
            }
        }

        // 2. Calcular dirección del dash según la cámara y el input
        Vector3 direccionAdelante = camara.transform.forward;
        Vector3 direccionDerecha = camara.transform.right;
        direccionAdelante.y = 0f;
        direccionDerecha.y = 0f;
        direccionAdelante.Normalize();
        direccionDerecha.Normalize();

        Vector3 direccionDash = direccionDerecha * moveInput.x + direccionAdelante * moveInput.y;
        if (direccionDash.sqrMagnitude < 0.01f) direccionDash = transform.forward;
        direccionDash.Normalize();

        // 3. Instanciar el prefab del rayo y enlazar punto de origen con el jugador
        Vector3 puntoOrigen = transform.position + Vector3.up * 0.6f;
        GameObject objetoRayo = null;
        RayoDashVFX rayoVFX = null;

        if (particulasRayoPrefab != null)
        {
            objetoRayo = Instantiate(particulasRayoPrefab, puntoOrigen, Quaternion.LookRotation(direccionDash));
            rayoVFX = objetoRayo.GetComponentInChildren<RayoDashVFX>(true);
            if (rayoVFX != null)
            {
                rayoVFX.Iniciar(puntoOrigen, transform);
            }
        }

        // 4. Impulso rápido tipo rayo (FixedUpdate lo respeta porque haciendoDash == true)
        Vector3 velocidadDash = direccionDash * rayoDashForce;
        velocidadDash.y = 0f;
        rb.linearVelocity = velocidadDash;
        rb.MoveRotation(Quaternion.LookRotation(direccionDash, Vector3.up));

        yield return new WaitForSeconds(rayoDashDuration);

        // 5. Frenar el impulso de 80f al terminar para evitar deslizamiento infinito
        rb.linearVelocity = direccionDash * speed;
        haciendoDash = false;

        // 6. Volver a hacer visible al Personaje 4
        if (renderersJugador != null)
        {
            foreach (var r in renderersJugador)
            {
                if (r != null) r.enabled = true;
            }
        }

        // 7. Desvanecer el LineRenderer del rayo suavemente
        if (rayoVFX != null)
        {
            rayoVFX.FinalizarYDesvanecer();
        }
        else if (objetoRayo != null)
        {
            Destroy(objetoRayo, 0.3f);
        }
    }

    private void OnMove(InputValue context)
    {
        if (quieto) return;
        moveInput = context.Get<Vector2>();

        if (moveInput != Vector2.zero)
        {
            anim.SetBool("walk", true);

            // Solo detiene el audio si estaba sonando un clip de Idle, sin cortar el dash
            if (audioSource != null && audioSource.isPlaying && audioSource.clip != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
            }
        }
        else
        {
            anim.SetBool("walk", false);
            ReproducirIdle();
        }
    }

    private void OnSprint(InputValue context)
    {
        if (!context.isPressed || !dashDisponible || haciendoDash || quieto || haciendoGroundPound) return;
        StartCoroutine(Dash());
    }

    private void OnLook(InputValue context)
    {
        lookInput = context.Get<Vector2>();
    }

    private void OnJump(InputValue context)
    {
        if (quieto) return;
        if (coyoteTimeCounter > 0f)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

            if (audioSource != null && audioClip != null && audioClip.Length > 2 && audioClip[2] != null)
                audioSource.PlayOneShot(audioClip[2]);
            coyoteTimeCounter = 0f;
        }
    }

    private void OnInteract(InputValue context)
    {
        if (quieto || !context.isPressed) return;

        if (poderSostenido != null)
        {
            Vector3 direccionUso = (transform.forward * fuerzaUsoHaciaAdelante) + (Vector3.up * fuerzaUsoHaciaArriba);
            if (audioClip[4] != null)
                audioSource.PlayOneShot(audioClip[4]);
            poderSostenido.Usar(direccionUso);

            if (!poderSostenido.SigueEnManoTrasUsar())
                poderSostenido = null;
        }
        else
        {
            Collider[] objetosCercanos = Physics.OverlapSphere(transform.position, radioInteraccion, capaPoderes);
            foreach (var objeto in objetosCercanos)
            {
                if (objeto.TryGetComponent(out PowerUp poderEncontrado) && poderEncontrado.PuedeSerRecogido())
                {
                    poderSostenido = poderEncontrado;
                    poderSostenido.SerRecogido(puntoAgarrePoder);
                    break;
                }
            }
        }
    }

    public void IniciarGroundPound(float velocidadCaida, GroundPound groundPound)
    {
        if (estaPiso) return;
        haciendoGroundPound = true;
        groundPoundActivo = groundPound;
        moveInput = Vector2.zero;

        Vector3 velocidad = rb.linearVelocity;
        velocidad.x = 0f; velocidad.z = 0f; velocidad.y = -velocidadCaida;
        rb.linearVelocity = velocidad;
    }

    private void Update()
    {
        bool estabaEnPiso = estaPiso;
        estaPiso = Physics.CheckSphere(
            puntoPiso.position,
            groundCheckRadius,
            piso
        );

        if (estaPiso)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        if (haciendoGroundPound && estaPiso && !estabaEnPiso)
        {
            TerminarGroundPound();
        }

        if (estaPiso)
        {
            segundoSalto = true;
            anim.SetBool("jump", false);
        }
        else
        {
            anim.SetBool("jump", true);
        }

        ActualizarSonidoPasos();
    }

    private void ActualizarSonidoPasos()
    {
        if (pasosAudioSource == null || sonidoPasos == null) return;

        bool estaCaminando = estaPiso
            && moveInput.sqrMagnitude > 0.01f
            && !quieto
            && !haciendoDash
            && !haciendoGroundPound
            && !bloqueadoPorPoder
            && !empujado;

        if (estaCaminando)
        {
            if (pasosAudioSource.clip != sonidoPasos)
                pasosAudioSource.clip = sonidoPasos;

            pasosAudioSource.volume = volumenPasos;

            if (!pasosAudioSource.isPlaying)
                pasosAudioSource.Play();
        }
        else
        {
            if (pasosAudioSource.isPlaying)
                pasosAudioSource.Stop();
        }
    }

    private void TerminarGroundPound()
    {
        haciendoGroundPound = false;
        Vector3 velocidad = rb.linearVelocity;
        velocidad.y = 0f;
        rb.linearVelocity = velocidad;
        moveInput = Vector2.zero;

        if (groundPoundActivo != null)
        {
            groundPoundActivo.EjecutarImpacto(puntoPiso.position);
            groundPoundActivo = null;
        }
    }

    private void FixedUpdate()
    {
        if (quieto || haciendoDash) return;
        if (bloqueadoPorPoder || empujado) return;
        if (camara == null) return;

        if (haciendoGroundPound)
        {
            Vector3 velocidadGroundPound = rb.linearVelocity;
            velocidadGroundPound.x = 0f; velocidadGroundPound.z = 0f;
            rb.linearVelocity = velocidadGroundPound;
            return;
        }

        Vector3 direccionAdelante = camara.transform.forward;
        Vector3 direccionDerecha = camara.transform.right;
        direccionAdelante.y = 0f; direccionDerecha.y = 0f;
        direccionAdelante.Normalize(); direccionDerecha.Normalize();

        Vector3 movimiento = direccionDerecha * moveInput.x + direccionAdelante * moveInput.y;
        movimiento = Vector3.ClampMagnitude(movimiento, 1f);
        movimiento = AjustarContraPared(movimiento);

        Vector3 velocidad = rb.linearVelocity;
        velocidad.x = movimiento.x * speed;
        velocidad.z = movimiento.z * speed;
        rb.linearVelocity = velocidad;

        if (apuntar)
        {
            RotarJugadorConCamara();
        }
        else if (movimiento.sqrMagnitude > 0.01f)
        {
            Quaternion rotacionObjetivo = Quaternion.LookRotation(movimiento, Vector3.up);
            Quaternion nuevaRotacion = Quaternion.Slerp(rb.rotation, rotacionObjetivo, rotationSpeed * Time.fixedDeltaTime);
            rb.MoveRotation(nuevaRotacion);
        }
    }

    private void RotarJugadorConCamara()
    {
        if (camara == null) return;
        Vector3 direccionCamara = camara.transform.forward;
        direccionCamara.y = 0f;

        if (direccionCamara.sqrMagnitude < 0.01f) return;
        direccionCamara.Normalize();

        Quaternion rotacionObjetivo = Quaternion.LookRotation(direccionCamara, Vector3.up);
        Quaternion nuevaRotacion = Quaternion.Slerp(rb.rotation, rotacionObjetivo, rotationSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(nuevaRotacion);
    }

    IEnumerator Dash()
    {
        anim.SetTrigger("dash");
        dashDisponible = false;
        haciendoDash = true;

        Vector3 direccionAdelante = camara.transform.forward;
        Vector3 direccionDerecha = camara.transform.right;
        direccionAdelante.y = 0f; direccionDerecha.y = 0f;
        direccionAdelante.Normalize(); direccionDerecha.Normalize();

        Vector3 direccionDash = direccionDerecha * moveInput.x + direccionAdelante * moveInput.y;
        if (direccionDash.sqrMagnitude < 0.01f) direccionDash = transform.forward;
        direccionDash.Normalize();

        Vector3 velocidadDash = direccionDash * dashForce;
        velocidadDash.y = rb.linearVelocity.y;
        rb.linearVelocity = velocidadDash;

        rb.MoveRotation(Quaternion.LookRotation(direccionDash, Vector3.up));

        yield return new WaitForSeconds(dashDuration);
        haciendoDash = false;
        yield return new WaitForSeconds(dashCooldown);
        dashDisponible = true;
    }

    public void activarquieto()
    {
        anim.SetBool("walk", false);
        quieto = true;
        moveInput = Vector2.zero;
        rb.linearVelocity = Vector3.zero;
        if (pasosAudioSource != null && pasosAudioSource.isPlaying)
            pasosAudioSource.Stop();
    }

    public void desactivarquieto()
    {
        quieto = false;
        moveInput = Vector2.zero;
    }

    public void skinplayer(int jugador)
    {
        numplayer = jugador;
        players[jugador - 1].SetActive(true);
        anim = players[jugador - 1].GetComponent<Animator>();
        poderElemental = players[jugador - 1].GetComponent<PoderElemental>();
    }

    // PARA PODERES EN SCRIPT APARTE
    public bool PuedeUsarPoder =>
        !quieto && !haciendoGroundPound && !haciendoDash && !empujado && !bloqueadoPorPoder;

    public void BloquearMovimiento(bool bloquear)
    {
        bloqueadoPorPoder = bloquear;
    }


    // Lo llama un PoderElemental para que el UI del ataque se actualice
    public void NotificarEstadoPoder(bool disponible)
    {
        OnAttackStateChanged?.Invoke(disponible);
    }
    public Vector3 DireccionInput()
    {
        if (camara == null) return transform.forward;

        Vector3 adelante = camara.transform.forward;
        Vector3 derecha = camara.transform.right;
        adelante.y = 0f; derecha.y = 0f;
        adelante.Normalize(); derecha.Normalize();

        Vector3 dir = derecha * moveInput.x + adelante * moveInput.y;
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        dir.y = 0f;
        return dir.normalized;
    }

    public void AnimacionTrigger(string nombre)
    {
        if (anim != null) anim.SetTrigger(nombre);
    }

    public void RecibirEmpuje(Vector3 fuerza, float duracion)
    {
        if (rutinaEmpuje != null) StopCoroutine(rutinaEmpuje);
        rutinaEmpuje = StartCoroutine(RutinaEmpuje(fuerza, duracion));
    }

    IEnumerator RutinaEmpuje(Vector3 fuerza, float duracion)
    {
        empujado = true;
        rb.linearVelocity = Vector3.zero;
        rb.AddForce(fuerza, ForceMode.VelocityChange);

        yield return new WaitForSeconds(duracion);

        empujado = false;
        rutinaEmpuje = null;
    }

    private Vector3 AjustarContraPared(Vector3 movimiento)
    {
        if (movimiento.sqrMagnitude < 0.001f || puntoPiso == null) return movimiento;

        float radio = radioCuerpo * 0.95f;
        Vector3 pies = puntoPiso.position;
        Vector3 p1 = pies + Vector3.up * (radio + 0.1f);
        Vector3 p2 = pies + Vector3.up * Mathf.Max(alturaCuerpo - radio, radio + 0.1f);

        if (Physics.CapsuleCast(p1, p2, radio, movimiento.normalized, out RaycastHit hit,
                                distanciaPared, capasParedes, QueryTriggerInteraction.Ignore))
        {
            if (Vector3.Angle(hit.normal, Vector3.up) > maxPendiente)
            {
                Vector3 normalPared = hit.normal;
                normalPared.y = 0f;
                if (normalPared.sqrMagnitude > 0.0001f)
                {
                    normalPared.Normalize();
                    float haciaPared = Vector3.Dot(movimiento, normalPared);
                    if (haciaPared < 0f)
                        movimiento -= normalPared * haciaPared;
                }
            }
        }
        return movimiento;
    }

    private void OnDrawGizmosSelected()
    {
        if (puntoPiso == null) return;
        Gizmos.color = Color.cyan;
        Vector3 pies = puntoPiso.position;
        Gizmos.DrawWireSphere(pies + Vector3.up * (radioCuerpo + 0.1f), radioCuerpo);
        Gizmos.DrawWireSphere(pies + Vector3.up * Mathf.Max(alturaCuerpo - radioCuerpo, radioCuerpo + 0.1f), radioCuerpo);
    }

    private void ReproducirIdle()
    {
        if (audioSource == null || audioClip == null || audioClip.Length < 2) return;

        if (!audioSource.isPlaying)
        {
            int aleatorio = UnityEngine.Random.Range(0, 2);
            audioSource.clip = audioClip[aleatorio];
            audioSource.Play();
        }
    }

    public void ReproducirRecogerGema(bool gema)
    {
        if (audioSource == null || audioClip == null) return;

        if (gema)
        {
            if (audioClip.Length > 5 && audioClip[5] != null)
                audioSource.PlayOneShot(audioClip[5]);
        }
        else
        {
            if (audioClip.Length > 6 && audioClip[6] != null)
                audioSource.PlayOneShot(audioClip[6]);
        }
    }

    public void celebrar()
    {
        if (audioClip[7] != null)
            audioSource.PlayOneShot(audioClip[7]);
    }

    public void caer()
    {
        if (audioClip[8] != null)
            audioSource.PlayOneShot(audioClip[8]);
    }
}