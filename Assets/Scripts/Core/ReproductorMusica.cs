using System.Collections;
using UnityEngine;

/// <summary>
/// Reproduce la música de fondo de la escena con fundidos entre pistas.
/// En el nivel cambia sola a la pista de alarma cuando empieza la secuencia de escape y a la del
/// menú (más tranquila) al ganar. Respeta el volumen de música de Ajustes y baja durante la pausa.
/// </summary>
public class ReproductorMusica : MonoBehaviour
{
    [SerializeField] private MusicaProcedural.Pista pistaInicial = MusicaProcedural.Pista.Exploracion;
    [SerializeField] private float duracionFundido = 2f;

    private AudioSource[] fuentes;
    private int activa;
    private bool fundiendo;
    private SecuenciaEscape secuencia;
    private bool enAlarma, terminado;

    public MusicaProcedural.Pista PistaActual { get; private set; }
    public AudioSource FuenteActiva => fuentes[activa];

    private void Awake()
    {
        fuentes = new[] { CrearFuente(), CrearFuente() };
    }

    private void Start()
    {
        secuencia = FindAnyObjectByType<SecuenciaEscape>();
        Cambiar(pistaInicial, 3f);
    }

    private void OnEnable()
    {
        Ajustes.Cambio += AplicarVolumen;
        ExitTrigger.NivelCompletado += AlTerminar;
    }

    private void OnDisable()
    {
        Ajustes.Cambio -= AplicarVolumen;
        ExitTrigger.NivelCompletado -= AlTerminar;
    }

    private void Update()
    {
        if (!enAlarma && !terminado && secuencia != null && secuencia.Activa)
        {
            enAlarma = true;
            Cambiar(MusicaProcedural.Pista.Alarma, 1.5f);
        }
        AplicarVolumen();
    }

    private void AlTerminar(GameObject jugador)
    {
        terminado = true;
        Cambiar(MusicaProcedural.Pista.Menu, 3f);
    }

    /// <summary>Cambia de pista con un fundido cruzado.</summary>
    public void Cambiar(MusicaProcedural.Pista pista, float fundido = -1f)
    {
        PistaActual = pista;
        StopAllCoroutines();
        StartCoroutine(FundidoCruzado(MusicaProcedural.Obtener(pista), fundido < 0f ? duracionFundido : fundido));
    }

    private IEnumerator FundidoCruzado(AudioClip clip, float duracion)
    {
        fundiendo = true;
        var saliente = fuentes[activa];
        activa = 1 - activa;
        var entrante = fuentes[activa];
        entrante.clip = clip;
        entrante.volume = 0f;
        entrante.Play();
        float volSaliente = saliente.volume;
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float k = t / duracion;
            entrante.volume = VolumenObjetivo() * k;
            saliente.volume = volSaliente * (1f - k);
            yield return null;
        }
        saliente.Stop();
        entrante.volume = VolumenObjetivo();
        fundiendo = false;
    }

    private void AplicarVolumen()
    {
        if (fuentes == null || fundiendo) return;
        var f = fuentes[activa];
        f.volume = Mathf.MoveTowards(f.volume, VolumenObjetivo(), Time.unscaledDeltaTime);
    }

    private float VolumenObjetivo() => Ajustes.VolumenMusica * (MenuPausa.EnPausa ? 0.45f : 1f);

    private AudioSource CrearFuente()
    {
        var f = gameObject.AddComponent<AudioSource>();
        f.loop = true;
        f.playOnAwake = false;
        f.spatialBlend = 0f;
        f.ignoreListenerPause = true; // la pausa detiene los efectos, no la música
        f.priority = 0;
        return f;
    }
}
