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

    private void Awake()
    {
        controlador = GetComponent<CharacterController>();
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
        LeerEntrada(out float horizontal, out float vertical, out bool saltoPresionado);

        // --- Movimiento horizontal ---
        Vector3 direccion = CalcularDireccion(horizontal, vertical);
        Vector3 movimientoHorizontal = direccion * velocidad;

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
    /// Lee W, A, S, D y la barra espaciadora según el sistema de entrada activo del proyecto.
    /// </summary>
    private void LeerEntrada(out float horizontal, out float vertical, out bool saltoPresionado)
    {
        horizontal = 0f;
        vertical = 0f;
        saltoPresionado = false;

#if ENABLE_INPUT_SYSTEM
        // Input System nuevo.
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        if (teclado.dKey.isPressed) horizontal += 1f;
        if (teclado.aKey.isPressed) horizontal -= 1f;
        if (teclado.wKey.isPressed) vertical += 1f;
        if (teclado.sKey.isPressed) vertical -= 1f;
        saltoPresionado = teclado.spaceKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        // Input Manager clásico.
        if (Input.GetKey(KeyCode.D)) horizontal += 1f;
        if (Input.GetKey(KeyCode.A)) horizontal -= 1f;
        if (Input.GetKey(KeyCode.W)) vertical += 1f;
        if (Input.GetKey(KeyCode.S)) vertical -= 1f;
        saltoPresionado = Input.GetKeyDown(KeyCode.Space);
#endif
    }
}