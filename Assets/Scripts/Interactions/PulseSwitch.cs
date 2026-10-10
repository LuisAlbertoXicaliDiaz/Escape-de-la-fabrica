using UnityEngine;

/// <summary>
/// Interruptor eléctrico que se activa una sola vez cuando R-01 emite un pulso dentro de su alcance.
/// Empieza con un color de "desactivado" (naranja) y cambia a un color de "activado" (cian).
/// Escucha el evento ElectricPulse.PulsoEmitido; no lee ninguna tecla por su cuenta.
/// Requiere un Renderer (para el color) y un Collider (para medir la distancia).
/// </summary>
public class PulseSwitch : MonoBehaviour
{
    [Header("Activación")]
    [Tooltip("Distancia máxima (en unidades) entre el pulso y la superficie del interruptor para activarlo.")]
    [SerializeField] private float distanciaActivacion = 4f;

    [Header("Colores")]
    [Tooltip("Color del interruptor mientras está desactivado.")]
    [SerializeField] private Color colorDesactivado = new Color(1f, 0.4f, 0.1f, 1f);

    [Tooltip("Color del interruptor una vez activado.")]
    [SerializeField] private Color colorActivado = new Color(0.3f, 0.9f, 1f, 1f);

    // Una vez true, el interruptor ya no reacciona a más pulsos.
    private bool activado = false;

    /// <summary>
    /// Indica si el interruptor ya fue activado. Lo consultan otros mecanismos, como PulseDoor.
    /// </summary>
    public bool EstaActivado => activado;

    private Collider colision;
    private Renderer render;

    // Copia del material propia de este objeto, para no cambiar el color de otros objetos.
    private Material materialPropio;

    private void Awake()
    {
        colision = GetComponent<Collider>();
        render = GetComponent<Renderer>();

        if (colision == null)
        {
            Debug.LogWarning("PulseSwitch: el objeto no tiene Collider. La distancia se medirá desde su centro. " +
                             "Añade un Box Collider.", this);
        }

        if (render == null)
        {
            Debug.LogWarning("PulseSwitch: el objeto no tiene Renderer, por lo que no cambiará de color.", this);
        }
        else
        {
            // Acceder a render.material crea una copia del material solo para este objeto.
            materialPropio = render.material;
            AplicarColor(colorDesactivado);
        }
    }

    private void OnEnable()
    {
        // Solo se escucha el pulso mientras el interruptor siga desactivado.
        if (activado) return;

        // Primero se quita (no hace nada si no estaba suscrito) para evitar suscripciones duplicadas.
        ElectricPulse.PulsoEmitido -= AlRecibirPulso;
        ElectricPulse.PulsoEmitido += AlRecibirPulso;
    }

    private void OnDisable()
    {
        ElectricPulse.PulsoEmitido -= AlRecibirPulso;
    }

    private void OnDestroy()
    {
        // El material copiado por código no se libera solo: se destruye aquí.
        if (materialPropio != null)
        {
            Destroy(materialPropio);
        }
    }

    /// <summary>
    /// Se ejecuta cada vez que R-01 emite un pulso. "origen" es la posición desde donde salió.
    /// </summary>
    private void AlRecibirPulso(Vector3 origen)
    {
        if (activado) return;

        // Distancia desde el pulso hasta el punto más cercano del interruptor.
        Vector3 puntoCercano = colision != null ? colision.ClosestPoint(origen) : transform.position;
        float distancia = Vector3.Distance(origen, puntoCercano);

        if (distancia > distanciaActivacion)
        {
            Debug.Log("PulseSwitch: el pulso quedó fuera de alcance (distancia " + distancia.ToString("F1") +
                      ", alcance " + distanciaActivacion.ToString("F1") + ").");
            return;
        }

        // Se activa una sola vez y se deja de escuchar.
        activado = true;
        ElectricPulse.PulsoEmitido -= AlRecibirPulso;

        AplicarColor(colorActivado);
        Debug.Log("PulseSwitch: interruptor activado.");
    }

    /// <summary>
    /// Cambia el color del material propio del interruptor, si existe.
    /// </summary>
    private void AplicarColor(Color color)
    {
        if (materialPropio != null)
        {
            materialPropio.color = color;
        }
    }
}