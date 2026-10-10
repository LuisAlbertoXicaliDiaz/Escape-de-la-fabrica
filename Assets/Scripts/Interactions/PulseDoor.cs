using System.Collections;
using UnityEngine;

/// <summary>
/// Puerta que se abre una sola vez cuando R-01 emite un pulso eléctrico dentro de su alcance,
/// pero únicamente si el interruptor asignado ya estaba activado ANTES de ese pulso.
/// Empieza cerrada (con su collider sólido bloqueando el paso) y, al abrirse, se desplaza
/// hacia arriba y se queda abierta.
/// Escucha el evento ElectricPulse.PulsoEmitido; no lee ninguna tecla por su cuenta.
/// </summary>
public class PulseDoor : MonoBehaviour
{
    [Header("Interruptor")]
    [Tooltip("Interruptor que debe estar activado para que la puerta responda a los pulsos.")]
    [SerializeField] private PulseSwitch interruptor;

    [Header("Activación")]
    [Tooltip("Distancia máxima (en unidades) entre el pulso y la superficie de la puerta para que se abra.")]
    [SerializeField] private float distanciaActivacion = 4f;

    [Header("Apertura")]
    [Tooltip("Cuánto sube la puerta al abrirse. Debe ser al menos la altura de la puerta para dejar paso libre.")]
    [SerializeField] private float alturaApertura = 3f;

    [Tooltip("Segundos que dura la animación de apertura.")]
    [SerializeField] private float duracionApertura = 1f;

    // Una vez true, la puerta ya no reacciona a más pulsos.
    private bool abierta = false;

    // Estado del interruptor al final del frame anterior. Como el pulso se emite durante Update,
    // este valor es el estado que tenía el interruptor ANTES del pulso actual, sin importar
    // en qué orden reciban el evento el interruptor y la puerta.
    private bool interruptorActivoAntesDelPulso = false;

    private Collider colision;

    private void Awake()
    {
        colision = GetComponent<Collider>();
    }

    private void Start()
    {
        // Avisos útiles si la puerta no está bien configurada.
        if (colision == null)
        {
            Debug.LogWarning("PulseDoor: la puerta no tiene Collider, no bloqueará el paso.", this);
        }
        else if (colision.isTrigger)
        {
            Debug.LogWarning("PulseDoor: el Collider tiene 'Is Trigger' activado, por lo que no bloqueará el paso. " +
                             "Desactívalo.", this);
        }

        if (interruptor == null)
        {
            Debug.LogWarning("PulseDoor: no hay un interruptor asignado. La puerta no se abrirá. " +
                             "Arrastra el objeto Interruptor al campo Interruptor.", this);
        }
        else
        {
            // Estado inicial del interruptor.
            interruptorActivoAntesDelPulso = interruptor.EstaActivado;
        }
    }

    private void OnEnable()
    {
        // Solo se escucha el pulso mientras la puerta siga cerrada.
        if (abierta) return;

        // Primero se quita (no hace nada si no estaba suscrita) para evitar suscripciones duplicadas.
        ElectricPulse.PulsoEmitido -= AlRecibirPulso;
        ElectricPulse.PulsoEmitido += AlRecibirPulso;
    }

    private void OnDisable()
    {
        ElectricPulse.PulsoEmitido -= AlRecibirPulso;
    }

    // Al final de cada frame se guarda el estado del interruptor para el siguiente pulso.
    private void LateUpdate()
    {
        if (abierta || interruptor == null) return;

        interruptorActivoAntesDelPulso = interruptor.EstaActivado;
    }

    /// <summary>
    /// Se ejecuta cada vez que R-01 emite un pulso. "origen" es la posición desde donde salió.
    /// </summary>
    private void AlRecibirPulso(Vector3 origen)
    {
        if (abierta) return;

        if (interruptor == null)
        {
            Debug.LogWarning("PulseDoor: no hay un interruptor asignado, la puerta no se abrirá.", this);
            return;
        }

        // El interruptor debía estar activado antes de este pulso: un pulso que acaba de
        // activarlo no abre la puerta, hace falta otro pulso.
        if (!interruptorActivoAntesDelPulso)
        {
            Debug.Log("PulseDoor: el interruptor aún no está activado, el pulso se ignora.");
            return;
        }

        // Distancia desde el pulso hasta el punto más cercano de la puerta.
        Vector3 puntoCercano = colision != null ? colision.ClosestPoint(origen) : transform.position;
        float distancia = Vector3.Distance(origen, puntoCercano);

        if (distancia > distanciaActivacion)
        {
            Debug.Log("PulseDoor: el pulso quedó fuera de alcance (distancia " + distancia.ToString("F1") +
                      ", alcance " + distanciaActivacion.ToString("F1") + ").");
            return;
        }

        // Se marca como abierta y se deja de escuchar: solo se abre una vez.
        abierta = true;
        ElectricPulse.PulsoEmitido -= AlRecibirPulso;

        Debug.Log("PulseDoor: la puerta se abre.");
        StartCoroutine(Abrir());
    }

    /// <summary>
    /// Sube la puerta de forma suave hasta su posición final y la deja allí.
    /// </summary>
    private IEnumerator Abrir()
    {
        Vector3 inicio = transform.position;
        Vector3 destino = inicio + Vector3.up * alturaApertura;
        float duracion = Mathf.Max(0.05f, duracionApertura);
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            // SmoothStep acelera al inicio y frena al final.
            float progreso = Mathf.SmoothStep(0f, 1f, tiempo / duracion);
            transform.position = Vector3.Lerp(inicio, destino, progreso);

            tiempo += Time.deltaTime;
            yield return null;
        }

        transform.position = destino;
    }
}