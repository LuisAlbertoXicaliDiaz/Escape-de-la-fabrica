using UnityEngine;

// Esta directiva solo se compila si el proyecto usa el Input System nuevo.
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Controla el movimiento y el salto de R-01 usando un CharacterController.
/// El movimiento es relativo a la orientación de la Main Camera.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    [Tooltip("Velocidad de desplazamiento en metros por segundo.")]
    [SerializeField] private float velocidad = 5f;

    [Tooltip("Grados por segundo con los que R-01 gira para mirar hacia donde camina.")]
    [SerializeField] private float velocidadGiro = 720f;

    [Header("Sprint (Shift)")]
    [Tooltip("Velocidad mientras R-01 rueda cerrado en bola.")]
    [SerializeField] private float velocidadSprint = 8f;

    [Tooltip("Segundos que tarda en alcanzar la velocidad de sprint (lo que tarda en cerrarse en bola).")]
    [SerializeField] private float tiempoAceleracionSprint = 0.4f;

    [Header("Salto y gravedad")]
    [Tooltip("Velocidad vertical inicial al saltar. Con gravedad -20 y fuerza 7 el salto alcanza aprox. 1.2 m.")]
    [SerializeField] private float fuerzaSalto = 7f;

    [Tooltip("Aceleración de la gravedad. Debe ser un valor negativo.")]
    [SerializeField] private float gravedad = -20f;

    // Pequeña fuerza hacia abajo mientras está en el suelo, para que isGrounded sea estable.
    private const float FuerzaPegadoAlSuelo = -2f;

    private CharacterController controlador;
    private Transform camaraTransform;
    private float velocidadVertical;
    private float velocidadActual;

    /// <summary>True mientras R-01 se mueve (lo usa la animación).</summary>
    public bool Moviendose { get; private set; }

    /// <summary>True mientras se mantiene Shift y R-01 se mueve: rueda en forma de bola.</summary>
    public bool Corriendo { get; private set; }

    /// <summary>
    /// Si es false, R-01 mantiene la velocidad normal aunque se pulse Shift. AnimacionRobot lo pone a true
    /// solo cuando el modelo ya se ha cerrado en bola, para que la aceleración coincida con la animación.
    /// Sin animación (true por defecto) el sprint funciona igual.
    /// </summary>
    public bool SprintPermitido { get; set; } = true;

    // Punto de aparición: la posición y rotación con las que R-01 empieza el nivel.
    private Vector3 posicionAparicion;
    private Quaternion rotacionAparicion;

    private void Awake()
    {
        controlador = GetComponent<CharacterController>();
        posicionAparicion = transform.position;
        rotacionAparicion = transform.rotation;
    }

    private void Start()
    {
        // Se guarda la referencia a la cámara una sola vez (Camera.main busca por la etiqueta MainCamera).
        if (Camera.main != null)
        {
            camaraTransform = Camera.main.transform;
        }
        else
        {
            Debug.LogWarning("PlayerController: no se encontró ninguna cámara con la etiqueta MainCamera. " +
                             "El movimiento será relativo al mundo.");
        }
    }

    private void Update()
    {
        LeerEntrada(out float horizontal, out float vertical, out bool saltoPresionado, out bool sprint);

        // --- Movimiento horizontal ---
        Vector3 direccion = CalcularDireccion(horizontal, vertical);
        Moviendose = direccion.sqrMagnitude > 0.01f;
        Corriendo = sprint && Moviendose;

        // La velocidad sube de forma gradual hasta la de sprint, al ritmo de la animación de cerrarse en bola.
        float objetivo = Corriendo && SprintPermitido ? velocidadSprint : velocidad;
        float paso = Mathf.Abs(velocidadSprint - velocidad) / Mathf.Max(0.01f, tiempoAceleracionSprint) * Time.deltaTime;
        velocidadActual = Mathf.MoveTowards(velocidadActual < velocidad ? velocidad : velocidadActual, objetivo, paso);

        Vector3 movimientoHorizontal = direccion * velocidadActual;
        GirarHacia(direccion);

        // --- Movimiento vertical (gravedad y salto) ---
        bool enSuelo = controlador.isGrounded;

        if (enSuelo && velocidadVertical < 0f)
        {
            velocidadVertical = FuerzaPegadoAlSuelo;
        }

        // Solo se puede saltar si está en el suelo (evita saltos en el aire).
        if (enSuelo && saltoPresionado)
        {
            velocidadVertical = fuerzaSalto;
        }

        velocidadVertical += gravedad * Time.deltaTime;

        // --- Aplicar todo en un único Move ---
        Vector3 movimientoTotal = movimientoHorizontal + Vector3.up * velocidadVertical;
        CollisionFlags colisiones = controlador.Move(movimientoTotal * Time.deltaTime);

        // Si la cabeza golpea un techo mientras sube, se cancela la subida.
        if ((colisiones & CollisionFlags.Above) != 0 && velocidadVertical > 0f)
        {
            velocidadVertical = 0f;
        }
    }

    /// <summary>
    /// Devuelve a R-01 al punto de aparición y anula su velocidad vertical.
    /// Lo usa la zona de caída (FallZone).
    /// </summary>
    public void VolverAlPuntoDeAparicion()
    {
        // El CharacterController sobrescribe la posición si está activo: se desactiva mientras se mueve.
        controlador.enabled = false;
        transform.SetPositionAndRotation(posicionAparicion, rotacionAparicion);
        controlador.enabled = true;

        velocidadVertical = 0f;
    }

    /// <summary>
    /// Cambia el punto al que vuelve R-01 (lo usan los puntos de control).
    /// </summary>
    public void EstablecerPuntoDeAparicion(Vector3 posicion, Quaternion rotacion)
    {
        posicionAparicion = posicion;
        rotacionAparicion = rotacion;
    }

    /// <summary>
    /// Gira a R-01 sobre el eje vertical para que mire hacia la dirección de movimiento.
    /// Si no hay entrada, conserva la orientación actual.
    /// </summary>
    private void GirarHacia(Vector3 direccion)
    {
        if (direccion.sqrMagnitude < 0.0001f) return;

        Quaternion objetivo = Quaternion.LookRotation(direccion, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, objetivo, velocidadGiro * Time.deltaTime);
    }

    /// <summary>
    /// Convierte la entrada (-1..1 en cada eje) en una dirección en el mundo,
    /// relativa a la cámara y con magnitud máxima 1.
    /// </summary>
    private Vector3 CalcularDireccion(float horizontal, float vertical)
    {
        Vector3 adelante = Vector3.forward;
        Vector3 derecha = Vector3.right;

        if (camaraTransform != null)
        {
            // Se aplanan los ejes de la cámara para que mirar hacia abajo no frene al jugador.
            adelante = camaraTransform.forward;
            derecha = camaraTransform.right;
            adelante.y = 0f;
            derecha.y = 0f;
            adelante.Normalize();
            derecha.Normalize();
        }

        Vector3 direccion = adelante * vertical + derecha * horizontal;

        // Limitar la magnitud a 1 evita que la diagonal sea más rápida que ir recto.
        return Vector3.ClampMagnitude(direccion, 1f);
    }

    /// <summary>
    /// Lee W, A, S, D, la barra espaciadora y Shift (sprint) según el sistema de entrada activo del proyecto.
    /// </summary>
    private void LeerEntrada(out float horizontal, out float vertical, out bool saltoPresionado, out bool sprint)
    {
        horizontal = 0f;
        vertical = 0f;
        saltoPresionado = false;
        sprint = false;

#if ENABLE_INPUT_SYSTEM
        // Input System nuevo.
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        if (teclado.dKey.isPressed) horizontal += 1f;
        if (teclado.aKey.isPressed) horizontal -= 1f;
        if (teclado.wKey.isPressed) vertical += 1f;
        if (teclado.sKey.isPressed) vertical -= 1f;
        saltoPresionado = teclado.spaceKey.wasPressedThisFrame;
        sprint = teclado.leftShiftKey.isPressed || teclado.rightShiftKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
        // Input Manager clásico.
        if (Input.GetKey(KeyCode.D)) horizontal += 1f;
        if (Input.GetKey(KeyCode.A)) horizontal -= 1f;
        if (Input.GetKey(KeyCode.W)) vertical += 1f;
        if (Input.GetKey(KeyCode.S)) vertical -= 1f;
        saltoPresionado = Input.GetKeyDown(KeyCode.Space);
        sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
    }
}