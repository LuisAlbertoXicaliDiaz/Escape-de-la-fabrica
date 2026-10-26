using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>
/// GUARDIAN-01, jefe final del Núcleo. Ciclo legible:
///   Dormido -> (R-01 entra en la cámara) Persecución -> Preparación (anillo rojo en el suelo, aviso) ->
///   Golpe en área -> Expuesto (núcleo cian al descubierto, quieto) -> Persecución...
/// El pulso eléctrico solo le hace daño mientras está expuesto; si no, rebota en su escudo.
/// Con media vida entra en la fase 2: más rápido, prepara antes y lanza ráfagas de proyectiles esquivables.
/// Al derrotarlo completa su objetivo y activa los IActivable indicados (p. ej., la consola del reactor).
/// Si R-01 cae, el jefe vuelve a su sitio con la vida completa (la cámara tiene un punto de control a la entrada).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class GuardianJefe : MonoBehaviour, IActivable
{
    public enum Estado { Dormido, Persecucion, Preparacion, Expuesto, Derrotado }

    [Header("Vida y fases")]
    [SerializeField] private int vidaMaxima = 6;
    [SerializeField] private string objetivoAlDerrotar = "guardian";
    [SerializeField] private MonoBehaviour[] activarAlDerrotar;

    [Header("Golpe en área")]
    [SerializeField] private int danioGolpe = 2;
    [SerializeField] private float radioGolpe = 4.5f;
    [SerializeField] private float distanciaParaGolpear = 4f;
    [SerializeField] private float preparacion = 1.1f;
    [SerializeField] private float preparacionFase2 = 0.8f;
    [SerializeField] private float tiempoExpuesto = 2.8f;

    [Header("Movimiento")]
    [SerializeField] private float velocidad = 3.2f;
    [SerializeField] private float velocidadFase2 = 4.3f;

    [Header("Fase 2: ráfagas")]
    [SerializeField] private Transform boca;
    [SerializeField] private Material materialProyectil;
    [SerializeField] private float intervaloRafaga = 3.2f;
    [SerializeField] private float velocidadProyectil = 11f;

    [Header("Pulso")]
    [SerializeField] private float alcancePulso = 7f;

    [Header("Aspecto")]
    [SerializeField] private Animation animacion;
    [SerializeField] private Renderer[] nucleo;
    [SerializeField] private Renderer[] emisivos;
    [SerializeField] private LineRenderer anilloAviso;
    [SerializeField] private Light foco;
    [SerializeField] private ParticleSystem chispas;

    public Estado EstadoActual { get; private set; } = Estado.Dormido;
    public int Vida { get; private set; }
    public int VidaMaxima => vidaMaxima;
    public bool EnFase2 => Vida <= vidaMaxima / 2;
    public int GolpesLanzados { get; private set; }
    public int Rafagas { get; private set; }
    public event Action<int, int> VidaCambiada;
    public event Action Derrotado;

    private NavMeshAgent agente;
    private PlayerHealth jugador;
    private GameplayHUD hud;
    private Vector3 inicio;
    private Quaternion rotInicio;
    private float tiempoEstado, proximaRafaga, avisoEscudoHasta;
    private bool rafagaEsteCiclo;
    private GameObject barra;
    private Image relleno;

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        inicio = transform.position;
        rotInicio = transform.rotation;
        Vida = vidaMaxima;
        if (animacion != null)
        {
            animacion.playAutomatically = false;
            foreach (AnimationState s in animacion)
                s.wrapMode = s.name.EndsWith("TurnOff") ? WrapMode.ClampForever : s.name.EndsWith("Attack") || s.name.EndsWith("Hit") ? WrapMode.Once : WrapMode.Loop;
        }
        if (anilloAviso != null) anilloAviso.enabled = false;
        CrearBarra();
    }

    private void Start()
    {
        jugador = FindAnyObjectByType<PlayerHealth>();
        hud = FindAnyObjectByType<GameplayHUD>();
        if (jugador != null) jugador.Reaparecido += Reiniciar;
        Reproducir("Rig|Idle");
    }

    private void OnEnable() { ElectricPulse.PulsoEmitido += AlRecibirPulso; }
    private void OnDisable() { ElectricPulse.PulsoEmitido -= AlRecibirPulso; }
    private void OnDestroy() { if (jugador != null) jugador.Reaparecido -= Reiniciar; }

    /// <summary>Lo despierta la zona de entrada de la cámara del núcleo.</summary>
    public void Activar()
    {
        if (EstadoActual != Estado.Dormido) return;
        if (hud != null) hud.MostrarMensaje("GUARDIAN-01: INTRUSO DETECTADO", 3f);
        Sonidos.Reproducir(this, Sonidos.Alerta, 1f);
        var musica = FindAnyObjectByType<ReproductorMusica>();
        if (musica != null) musica.Cambiar(MusicaProcedural.Pista.Alarma, 1f);
        if (barra != null) barra.SetActive(true);
        CambiarEstado(Estado.Persecucion);
    }

    public void Desactivar() { }

    private void Update()
    {
        if (EstadoActual == Estado.Dormido || EstadoActual == Estado.Derrotado || jugador == null || !agente.isOnNavMesh) { Pintar(); return; }
        tiempoEstado += Time.deltaTime;
        Vector3 aJugador = jugador.transform.position - transform.position; aJugador.y = 0f;

        switch (EstadoActual)
        {
            case Estado.Persecucion:
                if (!jugador.Derrotado) agente.SetDestination(jugador.transform.position);
                Reproducir(EnFase2 ? "Rig|Run" : "Rig|Walk");
                // Fase 2: una ráfaga al empezar cada persecución (y otra si se alarga), antes de poder golpear.
                if (EnFase2 && !jugador.Derrotado && ((!rafagaEsteCiclo && tiempoEstado > 0.4f) || Time.time >= proximaRafaga)) Rafaga();
                if (!jugador.Derrotado && aJugador.magnitude <= distanciaParaGolpear && tiempoEstado > (EnFase2 ? 1.0f : 0.6f)) CambiarEstado(Estado.Preparacion);
                break;

            case Estado.Preparacion:
                Girar(aJugador);
                float duracion = EnFase2 ? preparacionFase2 : preparacion;
                ActualizarAnillo(Mathf.Clamp01(tiempoEstado / duracion));
                if (tiempoEstado >= duracion) Golpear();
                break;

            case Estado.Expuesto:
                if (tiempoEstado >= tiempoExpuesto) CambiarEstado(Estado.Persecucion);
                break;
        }
        Pintar();
    }

    private void CambiarEstado(Estado nuevo)
    {
        EstadoActual = nuevo;
        tiempoEstado = 0f;
        agente.isStopped = nuevo != Estado.Persecucion;
        agente.speed = EnFase2 ? velocidadFase2 : velocidad;
        if (anilloAviso != null) anilloAviso.enabled = nuevo == Estado.Preparacion;
        switch (nuevo)
        {
            case Estado.Preparacion:
                Sonidos.Reproducir(this, Sonidos.Aviso, 1f);
                Reproducir("Rig|Charge");
                break;
            case Estado.Expuesto:
                Reproducir("Rig|Look");
                break;
            case Estado.Persecucion:
                rafagaEsteCiclo = false;
                proximaRafaga = Time.time + intervaloRafaga;
                break;
        }
    }

    /// <summary>Golpe en área: daña a R-01 si sigue dentro del anillo; después queda expuesto.</summary>
    private void Golpear()
    {
        GolpesLanzados++;
        Reproducir("Rig|Attack", true);
        Sonidos.Reproducir(this, Sonidos.Golpe, 1f);
        Destello.Crear(transform.position + Vector3.up * 0.3f, new Color(1f, 0.35f, 0.15f), 10f, radioGolpe * 1.6f, 0.35f);
        Vector3 d = jugador.transform.position - transform.position; d.y = 0f;
        if (!jugador.Derrotado && d.magnitude <= radioGolpe && Mathf.Abs(jugador.transform.position.y - transform.position.y) < 2.5f)
            jugador.RecibirDanio(danioGolpe, transform.position);
        CambiarEstado(Estado.Expuesto);
    }

    private void Rafaga()
    {
        proximaRafaga = Time.time + intervaloRafaga;
        rafagaEsteCiclo = true;
        if (boca == null) return;
        Rafagas++;
        Sonidos.Reproducir(this, Sonidos.Disparo, 1f);
        Vector3 objetivo = jugador.transform.position + Vector3.up * 0.3f;
        Vector3 dir = (objetivo - boca.position).normalized;
        foreach (float ang in new[] { -14f, 0f, 14f })
            ProyectilEnergia.Crear(boca.position, Quaternion.Euler(0, ang, 0) * dir * velocidadProyectil, 1, materialProyectil, transform);
    }

    private void AlRecibirPulso(Vector3 origen)
    {
        if (EstadoActual == Estado.Dormido || EstadoActual == Estado.Derrotado) return;
        Vector3 d = origen - transform.position; d.y = 0f;
        if (d.magnitude > alcancePulso) return;
        if (EstadoActual != Estado.Expuesto)
        {
            // El escudo absorbe el pulso: se avisa de cómo vencerlo (una vez cada pocos segundos).
            Destello.Crear(transform.position + Vector3.up * 1.5f, new Color(1f, 0.6f, 0.2f), 6f, 4f, 0.2f);
            if (hud != null && Time.time > avisoEscudoHasta)
            {
                hud.MostrarMensaje("¡Escudo activo! Golpéalo con el pulso cuando quede expuesto tras su golpe", 3f);
                avisoEscudoHasta = Time.time + 6f;
            }
            return;
        }
        Vida--;
        VidaCambiada?.Invoke(Vida, vidaMaxima);
        if (chispas != null) chispas.Play();
        Sonidos.Reproducir(this, Sonidos.Descarga, 1f);
        Destello.Crear(transform.position + Vector3.up * 1.5f, new Color(0.3f, 0.9f, 1f), 10f, 6f, 0.4f);
        if (Vida <= 0) { Derrotar(); return; }
        if (Vida == vidaMaxima / 2 && hud != null) hud.MostrarMensaje("GUARDIAN-01 SOBRECARGADO: fase de combate 2", 3f);
        Reproducir("Rig|Hit", true);
        CambiarEstado(Estado.Persecucion); // el impacto lo saca de la exposición
    }

    private void Derrotar()
    {
        EstadoActual = Estado.Derrotado;
        agente.isStopped = true;
        if (anilloAviso != null) anilloAviso.enabled = false;
        Reproducir("Rig|TurnOff", true);
        Sonidos.Reproducir(this, Sonidos.Error, 1f);
        Destello.Crear(transform.position + Vector3.up * 1.5f, Color.white, 14f, 10f, 0.8f);
        if (barra != null) barra.SetActive(false);
        var om = FindAnyObjectByType<ObjectiveManager>();
        if (om != null && !string.IsNullOrEmpty(objetivoAlDerrotar)) om.Completar(objetivoAlDerrotar);
        if (activarAlDerrotar != null) foreach (var m in activarAlDerrotar) if (m is IActivable a) a.Activar();
        if (hud != null) hud.MostrarMensaje("GUARDIAN-01 DESACTIVADO", 3f);
        var musica = FindAnyObjectByType<ReproductorMusica>();
        if (musica != null) musica.Cambiar(MusicaProcedural.Pista.Exploracion, 2f);
        Derrotado?.Invoke();
    }

    /// <summary>Al reaparecer R-01 el jefe vuelve a dormir en su sitio con la vida completa.</summary>
    private void Reiniciar()
    {
        if (EstadoActual == Estado.Derrotado) return;
        Vida = vidaMaxima;
        VidaCambiada?.Invoke(Vida, vidaMaxima);
        agente.Warp(inicio);
        transform.rotation = rotInicio;
        EstadoActual = Estado.Dormido;
        agente.isStopped = true;
        if (anilloAviso != null) anilloAviso.enabled = false;
        if (barra != null) barra.SetActive(false);
        Reproducir("Rig|Idle");
    }

    // ------------------------------------------------------------------ Aspecto

    private void Girar(Vector3 d)
    {
        if (d.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 200f * Time.deltaTime);
    }

    private void ActualizarAnillo(float k)
    {
        if (anilloAviso == null) return;
        int n = anilloAviso.positionCount;
        float r = radioGolpe * Mathf.Lerp(0.3f, 1f, k);
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f;
            anilloAviso.SetPosition(i, transform.position + new Vector3(Mathf.Cos(a) * r, 0.08f, Mathf.Sin(a) * r));
        }
        anilloAviso.widthMultiplier = Mathf.Lerp(0.08f, 0.25f, k);
    }

    private void Pintar()
    {
        float t = Time.time;
        bool expuesto = EstadoActual == Estado.Expuesto;
        Color color = EstadoActual == Estado.Derrotado ? Color.black
                    : expuesto ? PintorEmisivo.Cian
                    : EstadoActual == Estado.Preparacion ? Color.white
                    : EstadoActual == Estado.Dormido ? PintorEmisivo.Ambar
                    : PintorEmisivo.Rojo;
        float intensidad = EstadoActual == Estado.Preparacion ? (Mathf.Repeat(t, 0.16f) < 0.1f ? 7f : 1.5f)
                         : expuesto ? 5f + Mathf.Sin(t * 14f) * 2f
                         : EstadoActual == Estado.Dormido ? 1f : 3f;
        PintorEmisivo.AplicarEmision(emisivos, color, intensidad);
        PintorEmisivo.Aplicar(nucleo, expuesto ? PintorEmisivo.Cian : PintorEmisivo.Rojo, EstadoActual == Estado.Derrotado ? 0f : expuesto ? 6f : 1.2f);
        if (foco != null) { foco.color = color; foco.enabled = EstadoActual != Estado.Derrotado; }
        if (relleno != null) relleno.fillAmount = Vida / (float)vidaMaxima;
    }

    private void Reproducir(string clip, bool reiniciar = false)
    {
        if (animacion == null || animacion[clip] == null) return;
        if (!reiniciar && animacion.IsPlaying(clip)) return;
        if (reiniciar) animacion.Stop(clip);
        animacion.CrossFade(clip, 0.15f);
    }

    /// <summary>Barra de vida en la parte superior de la pantalla (visible durante el combate).</summary>
    private void CrearBarra()
    {
        var canvas = EstiloUI.CrearCanvas(transform, "Barra_Guardian", 40);
        barra = canvas.gameObject;
        var panel = EstiloUI.Panel(canvas.transform, "Panel", new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(720, 70));
        EstiloUI.Texto(panel, "Nombre", "GUARDIAN-01", 22, EstiloUI.Ambar, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(30, -8), new Vector2(400, 28), FontStyle.Bold);
        var fondo = EstiloUI.Imagen(panel, "Fondo", IconosHUD.Panel, new Color(1f, 1f, 1f, 0.12f));
        fondo.type = Image.Type.Sliced;
        EstiloUI.Colocar(fondo.rectTransform, new Vector2(0f, 0f), new Vector2(30, 12), new Vector2(660, 16));
        var blanco = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)); // Filled necesita un sprite
        relleno = EstiloUI.Imagen(fondo.transform, "Relleno", blanco, new Color(1f, 0.3f, 0.15f));
        relleno.type = Image.Type.Filled; relleno.fillMethod = Image.FillMethod.Horizontal;
        EstiloUI.Estirar(relleno.rectTransform, 0, 0);
        barra.SetActive(false);
    }
}
