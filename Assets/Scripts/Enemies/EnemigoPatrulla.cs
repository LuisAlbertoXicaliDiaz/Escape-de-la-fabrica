using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// IA de patrulla con NavMesh, compartida por el dron de vigilancia y el robot centinela
/// (cambian sus parámetros: altura de vuelo, velocidad, daño, aturdimiento).
///
/// Patrulla -> (ve a R-01) Alerta -> Persecución -> (lo pierde) Investigación de la última
/// posición conocida -> Patrulla. El pulso eléctrico cercano lo aturde unos segundos y después
/// queda inmune un tiempo, así que no se puede neutralizar indefinidamente.
///
/// Los ataques se anuncian: al llegar a distancia, el enemigo se detiene y se prepara (luz blanca
/// parpadeante y aviso sonoro) durante "preparacionAtaque" segundos; después embiste hacia donde estaba
/// R-01 al empezar la preparación. Si R-01 se ha apartado, salta o lo aturde con el pulso, el golpe falla.
/// Solo un enemigo puede estar preparando un ataque a la vez, para que no se encadenen golpes inevitables.
/// Con "radioPersecucion" > 0 el enemigo solo persigue a R-01 mientras este siga cerca de su zona de patrulla.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(VisionEnemigo))]
public class EnemigoPatrulla : MonoBehaviour
{
    public enum Estado { Patrulla, Alerta, Persecucion, Investigacion, Aturdido, Ataque, Disparo }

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
    [Tooltip("Segundos de aviso antes de golpear (el jugador puede esquivar o usar el pulso).")]
    [SerializeField] private float preparacionAtaque = 0.5f;
    [Tooltip("Distancia máxima de la embestida hacia el punto fijado al empezar la preparación.")]
    [SerializeField] private float embestida = 1.2f;
    [Tooltip("Si R-01 se aleja más que esto de todos los puntos de la zona (inicio y patrulla), deja de perseguirlo (0 = sin límite).")]
    [SerializeField] private float radioPersecucion = 0f;

    [Header("Disparo a distancia (0 = sin disparo)")]
    [Tooltip("Distancia máxima a la que prepara un disparo (solo con línea de visión).")]
    [SerializeField] private float alcanceDisparo = 0f;
    [SerializeField] private float preparacionDisparo = 0.7f;
    [SerializeField] private float pausaDisparo = 2.5f;
    [SerializeField] private float velocidadProyectil = 12f;
    [SerializeField] private Material materialProyectil;
    [SerializeField] private Transform boca;

    [Header("Coordinación")]
    [Tooltip("Al detectar a R-01 avisa a los enemigos en este radio para que investiguen (0 = no avisa).")]
    [SerializeField] private float radioAlerta = 0f;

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
    private float tiempoEstado, esperaHasta, proximoAtaque, inmuneHasta, sinVerDesde, ignorarHasta;
    private bool partidaTerminada;
    private Vector3 puntoAtaque;
    private float proximoDisparo;

    /// <summary>Todos los enemigos activos (para avisos entre ellos).</summary>
    private static int siguientePrioridad;
    private static readonly System.Collections.Generic.List<EnemigoPatrulla> activos = new System.Collections.Generic.List<EnemigoPatrulla>();

    public int DisparosLanzados { get; private set; }
    public int DisparosCancelados { get; private set; }
    public int AvisosRecibidos { get; private set; }

    /// <summary>Enemigo que está preparando un golpe (solo uno a la vez en todo el nivel).</summary>
    private static EnemigoPatrulla atacando;

    /// <summary>Número de golpes lanzados (acierten o no); lo usan las pruebas.</summary>
    public int AtaquesLanzados { get; private set; }
    public int AtaquesFallados { get; private set; }

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        vision = GetComponent<VisionEnemigo>();
        posicionInicial = transform.position;
        agente.baseOffset = alturaVuelo;
        // Prioridades de evitación distintas: dos enemigos no se quedan empujándose en el mismo punto.
        agente.avoidancePriority = 30 + (siguientePrioridad++ % 40);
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
        if (!activos.Contains(this)) activos.Add(this);
    }

    private void OnDisable()
    {
        ElectricPulse.PulsoEmitido -= AlRecibirPulso;
        ExitTrigger.NivelCompletado -= AlTerminar;
        if (atacando == this) atacando = null;
        activos.Remove(this);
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
        ViendoJugador = EstadoActual != Estado.Aturdido && Time.time >= ignorarHasta
                        && jugador != null && !jugador.Derrotado && vision.PuedeVer(jugador.transform);

        switch (EstadoActual)
        {
            case Estado.Patrulla: Patrullar(); break;
            case Estado.Alerta: Alertar(); break;
            case Estado.Persecucion: Perseguir(); break;
            case Estado.Investigacion: Investigar(); break;
            case Estado.Aturdido: Aturdido(); break;
            case Estado.Ataque: Atacar(); break;
            case Estado.Disparo: PrepararDisparo(); break;
        }
    }

    // ------------------------------------------------------------------ Estados

    private void Patrullar()
    {
        // Fuera de su zona no se lanza a por R-01 (evita alertas que se cancelan al instante).
        if (ViendoJugador && JugadorEnZona()) { CambiarEstado(Estado.Alerta); return; }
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

        // Correa: si R-01 se ha ido lejos de la zona de patrulla, abandona la persecución y vuelve
        // (sin volver a fijarse en él enseguida). Se mide desde R-01, no desde el enemigo, para que la
        // persecución funcione en cualquier punto de su propia ruta, por larga que sea.
        if (!JugadorEnZona())
        {
            ignorarHasta = Time.time + 2.5f;
            CambiarEstado(Estado.Patrulla);
            return;
        }

        agente.SetDestination(ultimaPosicionConocida);

        // Disparo a media distancia (élite): con línea de visión y fuera del alcance cuerpo a cuerpo.
        if (alcanceDisparo > 0f && ViendoJugador && Time.time >= proximoDisparo && !JugadorAlAlcance(alcanceAtaque * 1.4f)
            && JugadorAlAlcance(alcanceDisparo))
        {
            CambiarEstado(Estado.Disparo);
            return;
        }

        if (ViendoJugador && Time.time >= proximoAtaque && JugadorAlAlcance(alcanceAtaque) && TurnoDeAtaqueLibre())
        {
            puntoAtaque = jugador.transform.position;
            CambiarEstado(Estado.Ataque);
        }
    }

    /// <summary>Preparación anunciada y embestida hacia el punto fijado.</summary>
    private void Atacar()
    {
        MirarHacia(puntoAtaque);
        if (foco != null) foco.enabled = Mathf.Repeat(tiempoEstado, 0.16f) < 0.1f;
        if (tiempoEstado < preparacionAtaque) return;

        Vector3 hacia = puntoAtaque - transform.position; hacia.y = 0f;
        agente.Move(Vector3.ClampMagnitude(hacia, embestida));
        AtaquesLanzados++;
        bool acierta = JugadorAlAlcance(alcanceAtaque * 0.8f) && jugador.RecibirDanio(danio, transform.position);
        if (acierta)
        {
            Sonidos.Reproducir(this, Sonidos.Descarga, 0.9f);
            Destello.Crear(jugador.transform.position + Vector3.up * 0.5f, new Color(1f, 0.3f, 0.2f), 6f, 5f, 0.25f);
            Vector3 d = jugador.transform.position - transform.position; d.y = 0f;
            agente.Move(-d.normalized * 1.2f); // retrocede para no pegarse al jugador
        }
        else
        {
            AtaquesFallados++;
            Sonidos.Reproducir(this, Sonidos.Golpe, 0.7f);
        }
        proximoAtaque = Time.time + pausaTrasAtaque;
        CambiarEstado(Estado.Persecucion);
    }

    /// <summary>
    /// True si R-01 está a menos de "radioPersecucion" de algún punto de la zona (posición inicial o puntos
    /// de patrulla). Con radio 0 no hay límite.
    /// </summary>
    public bool JugadorEnZona()
    {
        if (radioPersecucion <= 0f || jugador == null) return true;
        Vector3 p = jugador.transform.position;
        if (DistanciaPlana(p, posicionInicial) <= radioPersecucion) return true;
        if (puntosPatrulla != null)
            foreach (var punto in puntosPatrulla)
                if (punto != null && DistanciaPlana(p, punto.position) <= radioPersecucion) return true;
        return false;
    }

    private static float DistanciaPlana(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

    /// <summary>
    /// Turno de ataque libre: nadie lo tiene, lo tiene este enemigo, o quien lo tiene ya no está atacando
    /// (por ejemplo, se desactivó o se quedó sin NavMesh a mitad de la preparación).
    /// </summary>
    private bool TurnoDeAtaqueLibre() =>
        atacando == null || atacando == this || !atacando.isActiveAndEnabled || atacando.EstadoActual != Estado.Ataque;

    /// <summary>Preparación visible del disparo; se cancela si R-01 rompe la línea de visión.</summary>
    private void PrepararDisparo()
    {
        MirarHacia(jugador.transform.position);
        if (foco != null) foco.enabled = Mathf.Repeat(tiempoEstado, 0.2f) < 0.12f;
        if (!ViendoJugador && tiempoEstado > 0.15f)
        {
            DisparosCancelados++;
            proximoDisparo = Time.time + 1f;
            CambiarEstado(Estado.Persecucion);
            return;
        }
        if (tiempoEstado < preparacionDisparo) return;
        DisparosLanzados++;
        Vector3 origen = boca != null ? boca.position : transform.position + Vector3.up * 1.2f;
        Vector3 dir = (jugador.transform.position + Vector3.up * 0.3f - origen).normalized;
        ProyectilEnergia.Crear(origen, dir * velocidadProyectil, 1, materialProyectil, transform);
        Sonidos.Reproducir(this, Sonidos.Disparo, 0.9f);
        proximoDisparo = Time.time + pausaDisparo;
        CambiarEstado(Estado.Persecucion);
    }

    /// <summary>Aviso de otro enemigo: si R-01 está en su zona, va a investigar el punto donde lo vieron.</summary>
    public void RecibirAviso(Vector3 posicion)
    {
        if (!isActiveAndEnabled || partidaTerminada) return;
        if (EstadoActual != Estado.Patrulla && EstadoActual != Estado.Investigacion) return;
        if (!JugadorEnZona()) return;
        AvisosRecibidos++;
        ultimaPosicionConocida = posicion;
        CambiarEstado(Estado.Investigacion);
    }

    private void AvisarCercanos()
    {
        if (radioAlerta <= 0f || jugador == null) return;
        foreach (var e in activos.ToArray())
            if (e != this && DistanciaPlana(e.transform.position, transform.position) <= radioAlerta)
                e.RecibirAviso(jugador.transform.position);
    }

    private bool JugadorAlAlcance(float alcance)
    {
        Vector3 d = jugador.transform.position - transform.position;
        float vertical = Mathf.Abs(jugador.transform.position.y - (transform.position.y - alturaVuelo));
        d.y = 0f;
        return d.magnitude <= alcance && vertical < 3f;
    }

    private void Investigar()
    {
        if (ViendoJugador && JugadorEnZona()) { CambiarEstado(Estado.Persecucion); return; }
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
        if (atacando == this && nuevo != Estado.Ataque) atacando = null;
        EstadoActual = nuevo;
        tiempoEstado = 0f;
        sinVerDesde = 0f;
        agente.isStopped = nuevo == Estado.Alerta || nuevo == Estado.Aturdido || nuevo == Estado.Ataque || nuevo == Estado.Disparo;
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
                AvisarCercanos();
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
            case Estado.Disparo:
                Sonidos.Reproducir(this, Sonidos.Aviso, 0.8f);
                Senal(new Color(1f, 0.6f, 0.1f), 7f);
                break;
            case Estado.Ataque:
                atacando = this;
                Sonidos.Reproducir(this, Sonidos.Aviso, 0.9f);
                Senal(new Color(1f, 0.95f, 0.85f), 8f);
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
