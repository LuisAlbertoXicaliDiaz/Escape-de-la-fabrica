using UnityEngine;

/// <summary>
/// Animación de la torreta eléctrica. TorretaElectrica sigue girando la "cabeza" (solo en Y);
/// este componente anima piezas hijas de la cabeza, sin tocar su rotación ni la boca de disparo.
/// - Barrido: núcleo cian y LED lentos.
/// - Carga: una esfera de energía crece en el emisor, la bobina gira y todo pasa a ámbar.
/// - Disparo: retroceso del cuerpo y destello en la boca.
/// - Aturdida por el pulso: chispas y temblor.
/// - Apagada (panel): el cuerpo cae hacia delante y todas las luces se apagan.
/// </summary>
[RequireComponent(typeof(TorretaElectrica))]
public class VisualTorreta : MonoBehaviour
{
    [SerializeField] private Transform inclinacion;
    [SerializeField] private Transform bobina;
    [SerializeField] private Transform orbe;
    [SerializeField] private Transform boca;
    [SerializeField] private Renderer[] nucleo;
    [SerializeField] private Renderer[] indicadores;
    [SerializeField] private ParticleSystem chispas;
    [SerializeField] private float tiempoCarga = 1.1f;

    private TorretaElectrica torreta;
    private TorretaElectrica.Estado anterior;
    private float tiempoEstado, retroceso, caida, giroBobina;
    private int disparosVistos;

    private void Awake() { torreta = GetComponent<TorretaElectrica>(); }

    private void Update()
    {
        var estado = torreta.EstadoActual;
        if (estado != anterior)
        {
            tiempoEstado = 0f;
            if (estado == TorretaElectrica.Estado.Aturdida && chispas != null) chispas.Play();
            anterior = estado;
        }
        tiempoEstado += Time.deltaTime;
        float t = Time.time;

        if (torreta.Disparos != disparosVistos)
        {
            disparosVistos = torreta.Disparos;
            retroceso = 1f;
            if (boca != null) Destello.Crear(boca.position, PintorEmisivo.Ambar, 6f, 5f, 0.15f);
        }
        retroceso = Mathf.MoveTowards(retroceso, 0f, 4f * Time.deltaTime);

        bool apagada = estado == TorretaElectrica.Estado.Apagada;
        bool aturdida = estado == TorretaElectrica.Estado.Aturdida;
        bool cargando = estado == TorretaElectrica.Estado.Carga;
        caida = Mathf.MoveTowards(caida, apagada ? 1f : 0f, 1.5f * Time.deltaTime);

        Vector3 temblor = aturdida ? new Vector3(Mathf.Sin(t * 50f), Mathf.Cos(t * 43f), 0f) * 2.5f : Vector3.zero;
        inclinacion.localRotation = Quaternion.Euler(new Vector3(22f * caida, 0f, 0f) + temblor);
        inclinacion.localPosition = new Vector3(0f, 0f, -0.12f * retroceso);

        float carga = cargando ? Mathf.Clamp01(tiempoEstado / tiempoCarga) : 0f;
        if (orbe != null) orbe.localScale = Vector3.one * Mathf.Lerp(0.001f, 0.32f, carga);
        giroBobina += (cargando ? 900f * carga : apagada ? 0f : 60f) * Time.deltaTime;
        if (bobina != null) bobina.localRotation = Quaternion.Euler(0f, 0f, giroBobina);

        Color color = cargando ? PintorEmisivo.Ambar : aturdida ? PintorEmisivo.Cian : estado == TorretaElectrica.Estado.Recarga ? PintorEmisivo.Rojo : PintorEmisivo.Cian;
        float intensidad = apagada ? 0f
                         : aturdida ? (Mathf.Repeat(t, 0.2f) < 0.05f ? 3f : 0.2f)
                         : cargando ? 2f + carga * 5f : 2f;
        PintorEmisivo.Aplicar(nucleo, color, intensidad);
        float led = apagada ? 0f : Mathf.Repeat(t, cargando ? 0.15f : 1f) < (cargando ? 0.07f : 0.12f) ? 5f : 0.8f;
        PintorEmisivo.Aplicar(indicadores, cargando ? PintorEmisivo.Ambar : apagada ? Color.black : PintorEmisivo.Rojo, led);
        if (orbe != null) PintorEmisivo.Aplicar(orbe.GetComponent<Renderer>(), PintorEmisivo.Ambar, 4f + carga * 6f);
    }
}
