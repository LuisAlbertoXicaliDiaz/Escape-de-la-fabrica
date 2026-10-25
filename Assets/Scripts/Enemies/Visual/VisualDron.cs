using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Animación del dron de vigilancia. Solo mueve piezas visuales hijas ("Visual"), nunca el objeto con
/// el NavMeshAgent, así que no interfiere con la navegación, la visión ni el daño.
/// - Flota con un ligero vaivén y se inclina según su velocidad (más al perseguir).
/// - Los rotores giran y los propulsores parpadean.
/// - Lente, propulsores y LED cambian de color con el estado: cian (patrulla), ámbar (alerta,
///   investigación), rojo (persecución).
/// - Al recibir el pulso: chispas, se tambalea, los rotores casi se detienen y las luces fallan.
/// </summary>
[RequireComponent(typeof(EnemigoPatrulla))]
public class VisualDron : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private Transform[] rotores;
    [SerializeField] private Renderer[] propulsores;
    [SerializeField] private Renderer[] indicadores;
    [SerializeField] private ParticleSystem chispas;

    private EnemigoPatrulla ia;
    private NavMeshAgent agente;
    private EnemigoPatrulla.Estado anterior;
    private Vector3 inclinacion;
    private float giroRotor;

    private void Awake()
    {
        ia = GetComponent<EnemigoPatrulla>();
        agente = GetComponent<NavMeshAgent>();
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
        float t = Time.time;

        // Inclinación según la velocidad local (hacia delante al avanzar, hacia el lado al girar).
        Vector3 v = transform.InverseTransformDirection(agente.velocity);
        Vector3 objetivo = new Vector3(Mathf.Clamp(v.z * (persigue ? 6f : 4f), -20f, 20f), 0f, Mathf.Clamp(-v.x * 5f, -15f, 15f));
        if (aturdido) objetivo += new Vector3(Mathf.Sin(t * 13f) * 18f, Mathf.Sin(t * 7f) * 25f, Mathf.Cos(t * 11f) * 18f);
        inclinacion = Vector3.Lerp(inclinacion, objetivo, 6f * Time.deltaTime);
        visual.localRotation = Quaternion.Euler(inclinacion);
        visual.localPosition = new Vector3(0f, Mathf.Sin(t * 2.2f) * (aturdido ? 0.02f : 0.07f), 0f);

        // Rotores.
        float velocidadRotor = aturdido ? 120f : persigue ? 1800f : 1100f;
        giroRotor = Mathf.Repeat(giroRotor + velocidadRotor * Time.deltaTime, 360f);
        foreach (var r in rotores) if (r != null) r.localRotation = Quaternion.Euler(0f, giroRotor, 0f);

        // Luces de estado.
        Color color = persigue ? PintorEmisivo.Rojo
                    : estado == EnemigoPatrulla.Estado.Alerta || estado == EnemigoPatrulla.Estado.Investigacion ? PintorEmisivo.Ambar
                    : PintorEmisivo.Cian;
        float parpadeo = aturdido ? (Mathf.Repeat(t, 0.25f) < 0.06f ? 3f : 0f) : 2.5f + Mathf.PerlinNoise(t * 9f, 0f) * 1.5f;
        PintorEmisivo.Aplicar(propulsores, aturdido ? PintorEmisivo.Cian : color, parpadeo);
        PintorEmisivo.Aplicar(indicadores, color, aturdido ? parpadeo : (Mathf.Repeat(t, persigue ? 0.3f : 1.2f) < 0.15f ? 5f : 1.5f));
    }
}
