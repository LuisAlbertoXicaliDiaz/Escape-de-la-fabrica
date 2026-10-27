using UnityEngine;

/// <summary>
/// Torreta fija con patrón legible: barre la zona, al ver a R-01 se gira hacia él y carga
/// (luz ámbar, láser de puntería y pitido) antes de disparar un proyectil lento y esquivable.
/// Se apaga de forma permanente desde un panel (IActivable.Desactivar) y el pulso la aturde unos segundos.
/// </summary>
[RequireComponent(typeof(VisionEnemigo))]
public class TorretaElectrica : MonoBehaviour, IActivable
{
    public enum Estado { Barrido, Carga, Recarga, Aturdida, Apagada }

    [SerializeField] private Transform cabeza;
    [SerializeField] private Transform boca;
    [SerializeField] private Light luz;
    [SerializeField] private LineRenderer laser;
    [SerializeField] private Material materialProyectil;
    [SerializeField] private bool encendidaAlEmpezar = true;
    [SerializeField] private float tiempoCarga = 1.1f;
    [SerializeField] private float tiempoRecarga = 1.6f;
    [SerializeField] private float anguloBarrido = 55f;
    [SerializeField] private float velocidadProyectil = 10f;
    [SerializeField] private int danio = 1;
    [SerializeField] private float alcancePulso = 5f;
    [SerializeField] private float duracionAturdida = 4f;

    public Estado EstadoActual { get; private set; }
    public int Disparos { get; private set; }

    private VisionEnemigo vision;
    private PlayerHealth jugador;
    private float tiempoEstado, sinVer;
    private float yawInicial;
    private Vector3 objetivoFijado;

    private void Awake()
    {
        vision = GetComponent<VisionEnemigo>();
        yawInicial = cabeza.eulerAngles.y;
    }

    private void Start()
    {
        jugador = FindAnyObjectByType<PlayerHealth>();
        CambiarEstado(encendidaAlEmpezar ? Estado.Barrido : Estado.Apagada);
    }

    private void OnEnable() { ElectricPulse.PulsoEmitido += AlRecibirPulso; }
    private void OnDisable() { ElectricPulse.PulsoEmitido -= AlRecibirPulso; }

    /// <summary>True si un panel la ha desconectado: la alarma ya no puede volver a encenderla.</summary>
    public bool Inutilizada { get; private set; }

    public void Activar() { if (EstadoActual == Estado.Apagada && !Inutilizada) CambiarEstado(Estado.Barrido); }
    public void Desactivar() { Inutilizada = true; CambiarEstado(Estado.Apagada); }

    private void Update()
    {
        tiempoEstado += Time.deltaTime;
        bool ve = jugador != null && !jugador.Derrotado && vision.PuedeVer(jugador.transform);

        switch (EstadoActual)
        {
            case Estado.Barrido:
                float yaw = yawInicial + Mathf.Sin(tiempoEstado * 0.8f) * anguloBarrido;
                cabeza.rotation = Quaternion.RotateTowards(cabeza.rotation, Quaternion.Euler(0f, yaw, 0f), 90f * Time.deltaTime);
                if (ve) CambiarEstado(Estado.Carga);
                break;

            case Estado.Carga:
                // Si R-01 se pone a cubierto durante la carga, la torreta cancela el disparo.
                sinVer = ve ? 0f : sinVer + Time.deltaTime;
                if (sinVer > 0.35f) { CambiarEstado(Estado.Barrido); break; }
                if (ve) objetivoFijado = jugador.transform.position + Vector3.up * 0.3f;
                Apuntar(objetivoFijado);
                if (laser != null)
                {
                    laser.SetPosition(0, boca.position);
                    laser.SetPosition(1, objetivoFijado);
                    laser.widthMultiplier = Mathf.Lerp(0.02f, 0.08f, tiempoEstado / tiempoCarga);
                }
                if (tiempoEstado >= tiempoCarga) { Disparar(); CambiarEstado(Estado.Recarga); }
                break;

            case Estado.Recarga:
                if (tiempoEstado >= tiempoRecarga) CambiarEstado(ve ? Estado.Carga : Estado.Barrido);
                break;

            case Estado.Aturdida:
                if (luz != null) luz.enabled = Mathf.Repeat(tiempoEstado, 0.3f) < 0.08f;
                if (tiempoEstado >= duracionAturdida) CambiarEstado(Estado.Barrido);
                break;
        }
    }

    private void CambiarEstado(Estado nuevo)
    {
        EstadoActual = nuevo;
        tiempoEstado = 0f;
        sinVer = 0f;
        if (laser != null) laser.enabled = nuevo == Estado.Carga;
        if (luz != null)
        {
            luz.enabled = nuevo != Estado.Apagada;
            luz.color = nuevo == Estado.Carga ? new Color(1f, 0.7f, 0.1f)
                      : nuevo == Estado.Aturdida ? new Color(0.3f, 0.9f, 1f)
                      : new Color(1f, 0.2f, 0.15f);
        }
        if (nuevo == Estado.Carga) Sonidos.Reproducir(this, Sonidos.Alerta, 0.8f);
        if (nuevo == Estado.Apagada) Sonidos.Reproducir(this, Sonidos.Error, 0.8f);
    }

    private void AlRecibirPulso(Vector3 origen)
    {
        if (EstadoActual == Estado.Apagada || EstadoActual == Estado.Aturdida) return;
        if (Vector3.Distance(origen, transform.position) > alcancePulso) return;
        CambiarEstado(Estado.Aturdida);
        Destello.Crear(cabeza.position, new Color(0.3f, 0.9f, 1f), 8f, 6f, 0.5f);
        Sonidos.Reproducir(this, Sonidos.Descarga);
    }

    private void Apuntar(Vector3 punto)
    {
        Vector3 d = punto - cabeza.position; d.y = 0f;
        if (d.sqrMagnitude > 0.01f)
            cabeza.rotation = Quaternion.RotateTowards(cabeza.rotation, Quaternion.LookRotation(d), 120f * Time.deltaTime);
    }

    private void Disparar()
    {
        Disparos++;
        Sonidos.Reproducir(this, Sonidos.Disparo);
        ProyectilEnergia.Crear(boca.position, (objetivoFijado - boca.position).normalized * velocidadProyectil, danio, materialProyectil, transform);
    }
}
