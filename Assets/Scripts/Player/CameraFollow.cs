
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cámara en tercera persona con rotación de 360 grados.
/// Compatible con el nuevo Input System de Unity.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform objetivo;

    [Header("Posición de la cámara")]
    [SerializeField] private float distancia = 6f;
    [SerializeField] private float altura = 1.5f;

    [Header("Rotación con el mouse")]
    [SerializeField] private float sensibilidadMouse = 0.15f;
    [SerializeField] private float anguloMinimo = -25f;
    [SerializeField] private float anguloMaximo = 65f;

    [Header("Suavidad")]
    [SerializeField] private float tiempoSuavizado = 0.15f;

    [Header("Colisión con paredes")]
    [Tooltip("Capas que pueden tapar la cámara (muros, suelo, puertas...).")]
    [SerializeField] private LayerMask capasObstaculo = ~0;

    [Tooltip("Radio de la esfera con la que se comprueba si algo tapa la cámara.")]
    [SerializeField] private float radioColision = 0.25f;

    [Tooltip("Separación que se deja entre la cámara y la pared que la tapa.")]
    [SerializeField] private float margenPared = 0.1f;

    [Tooltip("Distancia mínima al objetivo cuando una pared acerca la cámara.")]
    [SerializeField] private float distanciaMinima = 0.5f;

    // Resultados del SphereCast reutilizados para no reservar memoria cada frame.
    private readonly RaycastHit[] impactos = new RaycastHit[16];

    private Vector3 velocidadActual;
    private float rotacionHorizontal;
    private float rotacionVertical = 15f;

    private void Start()
    {
        if (objetivo == null)
        {
            Debug.LogError(
                "CameraFollow: asigna el objeto Player en Objetivo."
            );
            enabled = false;
            return;
        }

        Vector3 angulos = transform.eulerAngles;
        rotacionHorizontal = angulos.y;

        transform.position = CalcularPosicionDeseada();
        transform.rotation = CalcularRotacion();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        if (objetivo == null) return;

        // Escape libera el cursor (si la escena tiene menú de pausa, es el menú quien lo hace).
        if (!MenuPausa.Presente && Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Clic izquierdo vuelve a capturar el cursor.
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Rotación de cámara con el mouse.
        if (Mouse.current != null &&
            Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 movimientoMouse = Mouse.current.delta.ReadValue();

            rotacionHorizontal +=
                movimientoMouse.x * sensibilidadMouse * Ajustes.Sensibilidad;

            rotacionVertical -=
                movimientoMouse.y * sensibilidadMouse * Ajustes.Sensibilidad;

            rotacionVertical = Mathf.Clamp(
                rotacionVertical,
                anguloMinimo,
                anguloMaximo
            );
        }

        Vector3 posicionDeseada = CalcularPosicionDeseada();

        // Si una pared se interpone, la cámara se coloca delante de ella sin suavizado,
        // para que nunca llegue a verse a través del muro.
        if (AjustarPorColision(ref posicionDeseada))
        {
            transform.position = posicionDeseada;
            velocidadActual = Vector3.zero;
        }
        else if (tiempoSuavizado > 0f)
        {
            transform.position = Vector3.SmoothDamp(
                transform.position,
                posicionDeseada,
                ref velocidadActual,
                tiempoSuavizado
            );
        }
        else
        {
            transform.position = posicionDeseada;
        }

        transform.rotation = CalcularRotacion();
    }

    private Vector3 CalcularPosicionDeseada()
    {
        Quaternion rotacion = Quaternion.Euler(
            rotacionVertical,
            rotacionHorizontal,
            0f
        );

        Vector3 puntoObjetivo =
            objetivo.position + Vector3.up * altura;

        Vector3 desplazamiento =
            rotacion * new Vector3(0f, 0f, -distancia);

        return puntoObjetivo + desplazamiento;
    }

    /// <summary>
    /// Lanza una esfera desde el punto de mira hasta la posición deseada.
    /// Si choca con algo que no sea el propio objetivo, acerca la posición y devuelve true.
    /// </summary>
    private bool AjustarPorColision(ref Vector3 posicionDeseada)
    {
        Vector3 puntoObjetivo = objetivo.position + Vector3.up * altura;
        Vector3 haciaCamara = posicionDeseada - puntoObjetivo;
        float distanciaDeseada = haciaCamara.magnitude;

        if (distanciaDeseada < 0.0001f) return false;

        Vector3 direccion = haciaCamara / distanciaDeseada;

        int total = Physics.SphereCastNonAlloc(
            puntoObjetivo,
            radioColision,
            direccion,
            impactos,
            distanciaDeseada,
            capasObstaculo,
            QueryTriggerInteraction.Ignore
        );

        float distanciaLibre = distanciaDeseada;

        for (int i = 0; i < total; i++)
        {
            RaycastHit impacto = impactos[i];

            // Se ignoran los colliders del propio jugador (y de sus hijos).
            if (impacto.transform.IsChildOf(objetivo)) continue;

            // distance == 0 significa que la esfera ya empezaba dentro del collider.
            if (impacto.distance <= 0f) continue;

            distanciaLibre = Mathf.Min(distanciaLibre, impacto.distance - margenPared);
        }

        if (distanciaLibre >= distanciaDeseada) return false;

        distanciaLibre = Mathf.Max(distanciaMinima, distanciaLibre);
        posicionDeseada = puntoObjetivo + direccion * distanciaLibre;
        return true;
    }

    private Quaternion CalcularRotacion()
    {
        Vector3 puntoObjetivo =
            objetivo.position + Vector3.up * altura;

        Vector3 direccion =
            puntoObjetivo - transform.position;

        if (direccion.sqrMagnitude < 0.0001f)
            return transform.rotation;

        return Quaternion.LookRotation(direccion);
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
