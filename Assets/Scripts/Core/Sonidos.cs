using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efectos de sonido sintetizados por código. El proyecto no incluye archivos de audio,
/// así que los clips se generan una vez y se reutilizan.
/// </summary>
public static class Sonidos
{
    const int Frecuencia = 44100;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public static AudioClip Pitido => Obtener("pitido", 0.12f, t => Seno(t, 1320f) * Envolvente(t, 0.12f));
    public static AudioClip Alerta => Obtener("alerta", 0.35f, t => Seno(t, t < 0.17f ? 880f : 1320f) * Envolvente(t, 0.35f));
    public static AudioClip Descarga => Obtener("descarga", 0.35f, t => (Ruido() * 0.6f + Cuadrada(t, 90f) * 0.4f) * Envolvente(t, 0.35f));
    public static AudioClip Golpe => Obtener("golpe", 0.25f, t => (Seno(t, 70f) + Ruido() * 0.4f) * Mathf.Exp(-t * 18f));
    public static AudioClip Recoger => Obtener("recoger", 0.3f, t => Seno(t, t < 0.1f ? 660f : t < 0.2f ? 880f : 1100f) * Envolvente(t, 0.3f));
    public static AudioClip Activado => Obtener("activado", 0.5f, t => (Seno(t, 440f + t * 900f) * 0.7f + Seno(t, 220f) * 0.3f) * Envolvente(t, 0.5f));
    public static AudioClip Error => Obtener("error", 0.3f, t => Cuadrada(t, 160f) * 0.5f * Envolvente(t, 0.3f));
    public static AudioClip Vapor => Obtener("vapor", 1.5f, t => Ruido() * 0.5f * Envolvente(t, 1.5f));
    public static AudioClip Aviso => Obtener("aviso", 0.2f, t => Seno(t, 2000f) * 0.5f * Envolvente(t, 0.2f));
    public static AudioClip Puerta => Obtener("puerta", 1f, t => (Cuadrada(t, 45f) * 0.3f + Ruido() * 0.15f) * Envolvente(t, 1f));
    public static AudioClip Disparo => Obtener("disparo", 0.25f, t => Seno(t, 1600f - t * 5000f) * Envolvente(t, 0.25f));
    public static AudioClip Sirena => Obtener("sirena", 2f, t => Seno(t, 600f + 300f * Mathf.Sin(t * Mathf.PI)) * 0.5f);
    public static AudioClip Zumbido => Obtener("zumbido", 1f, t => (Seno(t, 60f) * 0.6f + Seno(t, 120f) * 0.25f) * 0.5f);

    /// <summary>Reproduce un efecto en 3D desde el objeto indicado (crea su AudioSource si no existe).</summary>
    public static void Reproducir(Component origen, AudioClip clip, float volumen = 1f)
    {
        if (origen == null || clip == null) return;
        Fuente(origen).PlayOneShot(clip, volumen * Ajustes.VolumenEfectos);
    }

    /// <summary>Reproduce un efecto de interfaz sin posición (sigue sonando con el juego en pausa).</summary>
    public static void Reproducir2D(AudioClip clip, float volumen = 1f)
    {
        if (clip == null) return;
        if (fuente2D == null)
        {
            var go = new GameObject("Sonidos2D");
            Object.DontDestroyOnLoad(go);
            fuente2D = go.AddComponent<AudioSource>();
            fuente2D.playOnAwake = false;
            fuente2D.spatialBlend = 0f;
            fuente2D.ignoreListenerPause = true;
        }
        fuente2D.PlayOneShot(clip, volumen * Ajustes.VolumenEfectos);
    }

    static AudioSource fuente2D;

    /// <summary>AudioSource 3D del objeto, creado con valores razonables la primera vez.</summary>
    public static AudioSource Fuente(Component origen)
    {
        AudioSource fuente = origen.GetComponent<AudioSource>();
        if (fuente == null)
        {
            fuente = origen.gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 1f;
            fuente.minDistance = 3f;
            fuente.maxDistance = 35f;
            fuente.rolloffMode = AudioRolloffMode.Linear;
            fuente.volume = Ajustes.VolumenEfectos; // afecta a los bucles (zumbidos, sirena)
        }
        return fuente;
    }

    static AudioClip Obtener(string nombre, float duracion, System.Func<float, float> onda)
    {
        // Con la recarga de dominio desactivada, un clip de una sesión anterior puede estar destruido.
        if (cache.TryGetValue(nombre, out AudioClip clip) && clip != null) return clip;

        int muestras = Mathf.CeilToInt(duracion * Frecuencia);
        var datos = new float[muestras];
        for (int i = 0; i < muestras; i++) datos[i] = Mathf.Clamp(onda(i / (float)Frecuencia), -1f, 1f) * 0.6f;
        clip = AudioClip.Create(nombre, muestras, 1, Frecuencia, false);
        clip.SetData(datos, 0);
        cache[nombre] = clip;
        return clip;
    }

    static float Seno(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
    static float Cuadrada(float t, float f) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t));
    static float Ruido() => Random.value * 2f - 1f;
    static float Envolvente(float t, float d) => Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((d - t) / (d * 0.4f));
}
