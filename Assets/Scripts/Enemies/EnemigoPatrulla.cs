using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// IA de patrulla con NavMesh, compartida por el dron de vigilancia y el robot centinela
/// (cambian sus parámetros: altura de vuelo, velocidad, daño, aturdimiento).
///
/// Patrulla -> (ve a R-01) Alerta -> Persecución -> (lo pierde) Investigación de la última
/// posición conocida -> Patrulla. El pulso eléctrico cercano lo aturde unos segundos y después
/// queda inmune un tiempo, así que no se puede neutralizar indefinidamente.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(VisionEnemigo))]
public class EnemigoPatrulla : MonoBehaviour
{
    public enum Estado { Patrulla, Alerta, Persecucion, Investigacion, Aturdido }

    [Header("Patrulla")]
    [SerializeField] private Transform[] puntosPatrulla;
    [SerializeField] private float velocidadPatrulla = 3f;
    [SerializeField] private float esperaEnPunto = 1f;

    [Header("Persecución y ataque")]
    [SerializeField] private float velocidadPersecucion = 4.4f;
    [SerializeField] private float tiempoReaccion = 0.6f;
    [SerializeField] private float tiempoInvestigacion = 3f;
    [SerializeField] private int danio = 1;
    [SerializeField] private float alcanceAtaque = 1.9f;
    [SerializeField] private float pausaTrasAtaque = 1.5f;

    [Header("Pulso eléctrico")]
    [SerializeField] private float alcancePulso = 6f;
    [SerializeField] private float duracionAturdido = 4f;
    [SerializeField] private float inmunidadTrasAturdido = 3f;

    [Header("Vuelo (0 = robot terrestre)")]
    [SerializeField] private float alturaVuelo = 0f;
    [SerializeField] private float alturaAturdido = 0f;

    [Header("Señales")]
    [SerializeField] private Light foco;
    [SerializeField] private Renderer ojoVisible;

    public Estado EstadoActual { get; private set; } = Estado.Patrulla;
    public bool ViendoJugador { get; private set; }

    private NavMeshAgent agente;
    private VisionEnemigo vision;
    private PlayerHealth jugador;
    private Vector3 posicionInicial;
    private Vector3 ultimaPosicionConocida;
    private int indicePunto;
    private float tiempoEstado, esperaHasta, proximoAtaque, inmuneHasta, sinVerDesde;
    private bool partidaTerminada;

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        vision = GetComponent<VisionEnemigo>();
        posicionInicial = transform.position;
        agente.baseOffset = alturaVuelo;
    }

    private void Start()
    {
        jugador = FindAnyObjectByType<PlayerHealth>();
        if (jugador != null)
        {
            jugador.Reaparecido += VolverAlInicio;
            jugador.Desactivado += OlvidarJugador;
        }
        if (puntosPatrulla == null || puntosPatrulla.Length == 0)
            Debug.LogWarning("EnemigoPatrulla: sin puntos de patrulla; se quedará vigilando su posición.", this);
        CambiarEstado(Estado.Patrulla);
    }

    private void OnEnable()
    {
        ElectricPulse.PulsoEmitido += AlRecibirPulso;
        ExitTrigger.NivelCompletado += AlTerminar;
    }

    private void OnDisable()
    {
        ElectricPulse.PulsoEmitido -= AlRecibirPulso;
        ExitTrigger.NivelCompletado -= AlTerminar;
    }

    private void OnDestroy()
    {
        if (jugador != null)
        {
            jugador.Reaparecido -= VolverAlInicio;
            jugador.Desactivado -= OlvidarJugador;
        }
    }

    private void Update()
    {
        if (!agente.isOnNavMesh || partidaTerminada) return;
        tiempoEstado += Time.deltaTime;
        ViendoJugador = EstadoActual != Estado.Aturdido && jugador != null && !jugador.Derrotado && vision.PuedeVer(jugador.transform);

        switch (EstadoActual)
        {
            case Estado.Patrulla: Patrullar(); break;
            case Estado.Alerta: Alertar(); break;
            case Estado.Persecucion: Perseguir(); break;
            case Estado.Investigacion: Investigar(); break;
            case Estado.Aturdido: Aturdido(); break;
        }
    }

    // ------------------------------------------------------------------ Estados

    private void Patrullar()
    {
        if (ViendoJugador) { CambiarEstado(Estado.Alerta); return; }
        if (puntosPatrulla == null || puntosPatrulla.Length == 0) return;
        if (agente.pathPending || agente.remainingDistance > 0.6f) return;

        if (esperaHasta == 0f) esperaHasta = Time.time + esperaEnPunto;
        if (Time.time < esperaHasta) return;
        esperaHasta = 0f;
        indicePunto = (indicePunto + 1) % puntosPatrulla.Length;
        agente.SetDestination(puntosPatrulla[indicePunto].position);
    }

    private void Alertar()
    {
        MirarHacia(jugador.transform.position);
        if (ViendoJugador) ultimaPosicionConocida = jugador.transform.position;
        if (tiempoEstado < tiempoReaccion) return;
        CambiarEstado(ViendoJugador ? Estado.Persecucion : Estado.Investigacion);
    }

    private void Perseguir()
    {
        if (ViendoJugador)
        {
            ultimaPosicionConocida = jugador.transform.position;
            sinVerDesde = 0f;
        }
        else
        {
            sinVerDesde += Time.deltaTime;
            if (sinVerDesde > 0.6f) { CambiarEstado(Estado.Investigacion); return; }
        }

        agente.SetDestination(ultimaPosicionConocida);

        Vector3 d = jugador.transform.position - transform.position;
        float vertical = Mathf.Abs(jugador.transform.position.y - (transform.position.y - alturaVuelo));
        d.y = 0f;
        if (ViendoJugador && d.magnitude <= alcanceAtaque && vertical < 3f && Time.time >= proximoAtaque)
        {
            proximoAtaque = Time.time + pausaTrasAtaque;
            if (jugador.RecibirDanio(danio, transform.position))
            {
                Sonidos.Reproducir(this, Sonidos.Descarga, 0.9f);
                Destello.Crear(jugador.transform.position + Vector3.up * 0.5f, new Color(1f, 0.3f, 0.2f), 6f, 5f, 0.25f);
            }
            // Retrocede un momento tras el golpe para no pegarse al jugador.
            agente.Move(-d.normalized * 1.2f);
        }
    }

    private void Investigar()
    {
        if (ViendoJugador) { CambiarEstado(Estado.Persecucion); return; }
        if (agente.pathPending || agente.remainingDistance > 0.8f) { tiempoEstado = 0f; return; }
        transform.Rotate(0f, 90f * Time.deltaTime, 0f); // mira alrededor
        if (tiempoEstado >= tiempoInvestigacion) CambiarEstado(Estado.Patrulla);
    }

    private void Aturdido()
    {
        agente.baseOffset = Mathf.MoveTowards(agente.baseOffset, alturaAturdido, 3f * Time.deltaTime);
        if (foco != null) foco.enabled = Mathf.Repeat(tiempoEstado, 0.3f) < 0.08f;
        if (tiempoEstado < duracionAturdido) return;
        agente.baseOffset = alturaVuelo;
        inmuneHasta = Time.time + inmunidadTrasAturdido;
        CambiarEstado(Estado.Investigacion);
    }

    // ------------------------------------------------------------------ Transiciones

    private void CambiarEstado(Estado nuevo)
    {
        EstadoActual = nuevo;
        tiempoEstado = 0f;
        sinVerDesde = 0f;
        agente.isStopped = nuevo == Estado.Alerta || nuevo == Estado.Aturdido;
        if (nuevo != Estado.Aturdido) agente.baseOffset = alturaVuelo;

        switch (nuevo)
        {
            case Estado.Patrulla:
                agente.speed = velocidadPatrulla;
                esperaHasta = 0f;
                if (puntosPatrulla != null && puntosPatrulla.Length > 0)
                {
                    indicePunto = PuntoMasCercano();
                    agente.SetDestination(puntosPatrulla[indicePunto].position);
                }
                Senal(new Color(0.55f, 0.9f, 1f), 3f);
                break;
            case Estado.Alerta:
                Sonidos.Reproducir(this, Sonidos.Alerta);
                Senal(new Color(1f, 0.75f, 0.1f), 5f);
                break;
            case Estado.Persecucion:
                agente.speed = velocidadPersecucion;
                Senal(new Color(1f, 0.15f, 0.1f), 6f);
                break;
            case Estado.Investigacion:
                agente.speed = velocidadPatrulla;
                agente.SetDestination(ultimaPosicionConocida);
                Sonidos.Reproducir(this, Sonidos.Pitido, 0.6f);
                Senal(new Color(1f, 0.75f, 0.1f), 4f);
                break;
            case Estado.Aturdido:
                Sonidos.Reproducir(this, Sonidos.Descarga);
                Destello.Crear(transform.position, new Color(0.3f, 0.9f, 1f), 8f, 6f, 0.5f);
                Senal(new Color(0.3f, 0.9f, 1f), 2f);
                break;
        }
    }

    private void AlRecibirPulso(Vector3 origen)
    {
        if (EstadoActual == Estado.Aturdido || Time.time < inmuneHasta) return;
        if (Vector3.Distance(origen, transform.position) > alcancePulso) return;
        CambiarEstado(Estado.Aturdido);
    }

    /// <summary>Al reaparecer R-01, el enemigo vuelve a su posición y olvida al jugador.</summary>
    private void VolverAlInicio()
    {
        agente.Warp(posicionInicial);
        CambiarEstado(Estado.Patrulla);
    }

    private void OlvidarJugador()
    {
        if (EstadoActual != Estado.Aturdido) CambiarEstado(Estado.Patrulla);
    }

    private void AlTerminar(GameObject j)
    {
        partidaTerminada = true;
        if (agente.isOnNavMesh) agente.isStopped = true;
    }

    // ------------------------------------------------------------------ Utilidades

    private int PuntoMasCercano()
    {
        int mejor = 0; float d = float.MaxValue;
        for (int i = 0; i < puntosPatrulla.Length; i++)
        {
            float di = (puntosPatrulla[i].position - transform.position).sqrMagnitude;
            if (di < d) { d = di; mejor = i; }
        }
        return mejor;
    }

    private void MirarHacia(Vector3 punto)
    {
        Vector3 d = punto - transform.position; d.y = 0f;
        if (d.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 360f * Time.deltaTime);
    }

    private void Senal(Color color, float intensidad)
    {
        if (foco != null) { foco.enabled = true; foco.color = color; foco.intensity = intensidad; }
        if (ojoVisible != null) ojoVisible.material.SetColor("_EmissionColor", color * 3f);
    }
}
