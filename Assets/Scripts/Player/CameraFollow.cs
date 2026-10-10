using UnityEngine;

/// <summary>
/// Cámara de seguimiento en tercera persona.
/// La cámara se mantiene detrás del objetivo (en el eje -Z del mundo), a una altura y
/// distancia configurables, y lo sigue con un movimiento suavizado.
/// El ángulo de la cámara es fijo: no hay rotación con el ratón.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Objetivo")]
    [Tooltip("Objeto que la cámara debe seguir (arrastra aquí el objeto Player).")]
    [SerializeField] private Transform objetivo;

    [Header("Posición de la cámara")]
    [Tooltip("Distancia horizontal entre la cámara y el objetivo, hacia atrás (eje -Z).")]
    [SerializeField] private float distancia = 6f;

    [Tooltip("Altura de la cámara por encima del objetivo.")]
    [SerializeField] private float altura = 3.5f;

    [Header("Suavidad")]
    [Tooltip("Tiempo en segundos que tarda la cámara en alcanzar al objetivo. 0 = sin retraso.")]
    [SerializeField] private float tiempoSuavizado = 0.15f;

    // Velocidad interna que usa SmoothDamp para suavizar el movimiento.
    private Vector3 velocidadActual;

    private void Start()
    {
        if (objetivo == null)
        {
            Debug.LogWarning("CameraFollow: no hay objetivo asignado. Arrastra el objeto Player al campo Objetivo.");
            return;
        }

        // Se coloca la cámara directamente en su posición inicial para evitar un salto al empezar.
        transform.position = CalcularPosicionDeseada();
        transform.rotation = CalcularRotacion();
    }

    // LateUpdate se ejecuta después de Update, cuando el jugador ya se ha movido en este frame.
    private void LateUpdate()
    {
        if (objetivo == null) return;

        Vector3 posicionDeseada = CalcularPosicionDeseada();

        if (tiempoSuavizado > 0f)
        {
            transform.position = Vector3.SmoothDamp(
                transform.position, posicionDeseada, ref velocidadActual, tiempoSuavizado);
        }
        else
        {
            transform.position = posicionDeseada;
        }

        // La rotación depende solo de la distancia y la altura, así que la vista es estable.
        transform.rotation = CalcularRotacion();
    }

    /// <summary>
    /// Posición a la que la cámara quiere llegar: detrás y por encima del objetivo.
    /// </summary>
    private Vector3 CalcularPosicionDeseada()
    {
        Vector3 desplazamiento = new Vector3(0f, altura, -distancia);
        return objetivo.position + desplazamiento;
    }

    /// <summary>
    /// Rotación fija que apunta desde la cámara hacia el objetivo, según el desplazamiento configurado.
    /// </summary>
    private Quaternion CalcularRotacion()
    {
        Vector3 haciaObjetivo = new Vector3(0f, -altura, distancia);

        // Evita un error si distancia y altura son ambas 0.
        if (haciaObjetivo.sqrMagnitude < 0.0001f)
        {
            return transform.rotation;
        }

        return Quaternion.LookRotation(haciaObjetivo);
    }
}