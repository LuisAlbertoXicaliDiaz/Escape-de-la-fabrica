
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

        // Escape libera el cursor.
        if (Keyboard.current != null &&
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
                movimientoMouse.x * sensibilidadMouse;

            rotacionVertical -=
                movimientoMouse.y * sensibilidadMouse;

            rotacionVertical = Mathf.Clamp(
                rotacionVertical,
                anguloMinimo,
                anguloMaximo
            );
        }

        Vector3 posicionDeseada = CalcularPosicionDeseada();

        if (tiempoSuavizado > 0f)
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
