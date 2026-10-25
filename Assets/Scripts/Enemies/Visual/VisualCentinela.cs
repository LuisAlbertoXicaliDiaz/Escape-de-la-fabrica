using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Animación del robot centinela (solo piezas visuales hijas; el NavMeshAgent y el collider no se tocan).
/// - Las ruedas giran según la velocidad real y el cuerpo se inclina al acelerar o perseguir.
/// - La cabeza barre la zona en patrulla y se gira hacia R-01 en alerta y persecución.
/// - El núcleo y el visor cambian de color con el estado.
/// - Al recibir el pulso se "apaga": chispas, el cuerpo cede, la cabeza cae y el núcleo parpadea;
///   al recuperarse vuelve a su postura.
/// </summary>
[RequireComponent(typeof(EnemigoPatrulla))]
public class VisualCentinela : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private Transform cabeza;
    [SerializeField] private Transform[] ruedas;
    [SerializeField] private float radioRueda = 0.38f;
    [SerializeField] private Renderer[] nucleo;
    [SerializeField] private Renderer[] indicadores;
    [SerializeField] private ParticleSystem chispas;

    private EnemigoPatrulla ia;
    private NavMeshAgent agente;
    private Transform jugador;
    private EnemigoPatrulla.Estado anterior;
    private float giroRuedas, yawCabeza, caida, inclinacion;

    private void Awake()
    {
        ia = GetComponent<EnemigoPatrulla>();
        agente = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        var p = FindAnyObjectByType<PlayerController>();
        if (p != null) jugador = p.transform;
    }

    private void Update()
    {
        var estado = ia.EstadoActual;
        if (estado != anterior)
        {
            if (estado == EnemigoPatrulla.Estado.Aturdido && chispas != null) chispas.Play();
            anterior = estado;
        }
        bool aturdido = estado == EnemigoPatrulla.Estado.Aturdido;
        bool persigue = estado == EnemigoPatrulla.Estado.Persecucion;
        bool atento = persigue || estado == EnemigoPatrulla.Estado.Alerta;
        float t = Time.time;

        // Ruedas: ángulo = distancia / radio.
        float avance = Vector3.Dot(agente.velocity, transform.forward);
        giroRuedas += avance / Mathf.Max(0.05f, radioRueda) * Mathf.Rad2Deg * Time.deltaTime;
        foreach (var r in ruedas) if (r != null) r.localRotation = Quaternion.Euler(giroRuedas, 0f, 0f);

        // Cuerpo: se inclina al avanzar y "se apaga" (cede y se ladea) aturdido.
        caida = Mathf.MoveTowards(caida, aturdido ? 1f : 0f, (aturdido ? 2.5f : 1.2f) * Time.deltaTime);
        inclinacion = Mathf.Lerp(inclinacion, Mathf.Clamp(avance * (persigue ? 2.5f : 1.5f), -8f, 12f), 5f * Time.deltaTime);
        visual.localPosition = new Vector3(0f, -0.18f * caida + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.015f * Mathf.Abs(avance), 0f);
        visual.localRotation = Quaternion.Euler(inclinacion + 10f * caida, 0f, 6f * caida);

        // Cabeza: barrido en patrulla, mira a R-01 si lo detecta, cae al apagarse.
        float yawObjetivo = Mathf.Sin(t * 0.9f) * 40f;
        if (atento && jugador != null)
        {
            Vector3 local = transform.InverseTransformPoint(jugador.position);
            yawObjetivo = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -70f, 70f);
        }
        if (aturdido) yawObjetivo = 0f;
        yawCabeza = Mathf.MoveTowardsAngle(yawCabeza, yawObjetivo, (atento ? 240f : 60f) * Time.deltaTime);
        cabeza.localRotation = Quaternion.Euler(28f * caida, yawCabeza, 0f);

        Color color = persigue ? PintorEmisivo.Rojo
                    : atento || estado == EnemigoPatrulla.Estado.Investigacion ? PintorEmisivo.Ambar
                    : PintorEmisivo.Cian;
        float latido = aturdido ? (Mathf.PerlinNoise(t * 20f, 1f) > 0.6f ? 2.5f : 0.1f) : 2f + Mathf.Sin(t * (persigue ? 10f : 3f)) * 0.8f;
        PintorEmisivo.Aplicar(nucleo, aturdido ? PintorEmisivo.Cian : color, latido);
        PintorEmisivo.Aplicar(indicadores, color, aturdido ? latido : 3f);
    }
}
