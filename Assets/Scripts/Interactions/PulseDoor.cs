
using System.Collections;
using UnityEngine;

/// <summary>
/// Puerta de Escape de la Fábrica.
/// R-01 debe activar primero el interruptor y después emitir otro pulso
/// dentro del alcance para abrir la puerta.
/// </summary>
public class PulseDoor : MonoBehaviour
{
    [Header("Interruptor")]
    [Tooltip("Interruptor que debe estar activado antes del pulso.")]
    [SerializeField] private PulseSwitch interruptor;

    [Header("Activación")]
    [Min(0f)]
    [Tooltip("Distancia máxima entre el pulso y la puerta.")]
    [SerializeField] private float distanciaActivacion = 4f;

    [Header("Apertura")]
    [Min(0f)]
    [Tooltip("Altura que sube la puerta al abrirse.")]
    [SerializeField] private float alturaApertura = 3f;

    [Min(0.05f)]
    [Tooltip("Duración de la animación de apertura en segundos.")]
    [SerializeField] private float duracionApertura = 1f;

    private bool abierta;
    private bool interruptorActivoAntesDelPulso;
    private bool suscrita;
    private Collider colision;
    private Coroutine rutinaApertura;

    private void Awake()
    {
        // Busca el collider en el objeto y, si hace falta, en sus hijos.
        colision = GetComponent<Collider>();

        if (colision == null)
            colision = GetComponentInChildren<Collider>();
    }

    private void OnEnable()
    {
        if (abierta)
            return;

        SuscribirAlPulso();
    }

    private void Start()
    {
        if (colision == null)
        {
            Debug.LogWarning(
                "PulseDoor: no se encontró un Collider. " +
                "La puerta no bloqueará el paso correctamente.",
                this
            );
        }
        else if (colision.isTrigger)
        {
            Debug.LogWarning(
                "PulseDoor: el Collider de la puerta tiene Is Trigger activado. " +
                "Desactívalo para bloquear el paso mientras esté cerrada.",
                this
            );
        }

        if (interruptor == null)
        {
            Debug.LogWarning(
                "PulseDoor: falta asignar el objeto con PulseSwitch " +
                "en el campo Interruptor.",
                this
            );
        }

        interruptorActivoAntesDelPulso =
            interruptor != null && interruptor.EstaActivado;
    }

    private void OnDisable()
    {
        DesuscribirDelPulso();

        if (rutinaApertura != null)
        {
            StopCoroutine(rutinaApertura);
            rutinaApertura = null;
        }
    }

    private void LateUpdate()
    {
        if (abierta || interruptor == null)
            return;

        // Conserva el estado anterior al siguiente pulso.
        interruptorActivoAntesDelPulso = interruptor.EstaActivado;
    }

    private void SuscribirAlPulso()
    {
        if (suscrita)
            return;

        ElectricPulse.PulsoEmitido -= AlRecibirPulso;
        ElectricPulse.PulsoEmitido += AlRecibirPulso;
        suscrita = true;
    }

    private void DesuscribirDelPulso()
    {
        ElectricPulse.PulsoEmitido -= AlRecibirPulso;
        suscrita = false;
    }

    private void AlRecibirPulso(Vector3 origen)
    {
        if (abierta)
            return;

        if (interruptor == null)
        {
            Debug.LogWarning(
                "PulseDoor: no hay un interruptor asignado.",
                this
            );
            return;
        }

        // El pulso que activa el interruptor no abre la puerta.
        if (!interruptorActivoAntesDelPulso)
        {
            Debug.Log(
                "PulseDoor: activa primero el interruptor y emite otro pulso."
            );
            return;
        }

        // Si existe un collider, calcula la distancia hasta su superficie.
        Vector3 puntoCercano = colision != null
            ? colision.ClosestPoint(origen)
            : transform.position;

        float distancia = Vector3.Distance(origen, puntoCercano);

        if (distancia > distanciaActivacion)
        {
            Debug.Log(
                "PulseDoor: pulso fuera de alcance. Distancia: " +
                distancia.ToString("F1") +
                "; alcance: " + distanciaActivacion.ToString("F1") + "."
            );
            return;
        }

        // La puerta solo puede abrirse una vez.
        abierta = true;
        DesuscribirDelPulso();

        Debug.Log("PulseDoor: puerta abierta.");

        rutinaApertura = StartCoroutine(Abrir());
    }

    private IEnumerator Abrir()
    {
        Vector3 inicio = transform.position;
        Vector3 destino = inicio +
            Vector3.up * Mathf.Max(0f, alturaApertura);

        float duracion = Mathf.Max(0.05f, duracionApertura);
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            float progreso = Mathf.SmoothStep(
                0f,
                1f,
                tiempo / duracion
            );

            transform.position = Vector3.Lerp(
                inicio,
                destino,
                progreso
            );

            tiempo += Time.deltaTime;
            yield return null;
        }

        transform.position = destino;
        rutinaApertura = null;
    }

    /// <summary>
    /// Permite comprobar el estado de la puerta desde otros scripts.
    /// </summary>
    public bool EstaAbierta => abierta;
}
