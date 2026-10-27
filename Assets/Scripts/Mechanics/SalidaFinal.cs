using System.Collections;
using UnityEngine;

/// <summary>
/// Portón de la salida norte. Permanece cerrado hasta que R-01 llega a su zona de acceso con la evacuación
/// activada (la palanca del muelle). Entonces reproduce la secuencia final:
///   1. "ACCESO CONCEDIDO": pitido, pantallas y balizas pasan de rojo a verde.
///   2. Sirena corta, chispas y vapor en el marco; el portón sube despacio (CompuertaDeslizante).
///   3. Con el portón abierto, R-01 cruza y el ExitTrigger existente (detrás del portón) da la victoria.
/// No sustituye a ExitTrigger: solo controla el portón, así la victoria sigue disparándose una sola vez.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SalidaFinal : MonoBehaviour
{
    [SerializeField] private CompuertaDeslizante porton;
    [SerializeField] private SecuenciaEscape secuencia;
    [Tooltip("Si no está vacío, el portón solo se abre con este objetivo completado (en lugar de la evacuación).")]
    [SerializeField] private string objetivoRequerido = "";
    [SerializeField] private Light[] balizas;
    [SerializeField] private Renderer[] pantallas;
    [SerializeField] private ParticleSystem[] efectos;
    [SerializeField] private float esperaAntesDeAbrir = 1.2f;
    [SerializeField] private string mensajeConcedido = "ACCESO CONCEDIDO · abriendo la salida norte";
    [SerializeField] private string mensajeDenegado = "Salida bloqueada: activa la evacuación en el muelle de carga";

    public enum Estado { Cerrada, Concedido, Abriendo, Abierta }
    public Estado EstadoActual { get; private set; } = Estado.Cerrada;

    private GameplayHUD hud;
    private float avisoDenegadoHasta;

    private void Start()
    {
        hud = FindAnyObjectByType<GameplayHUD>();
        objetivos = FindAnyObjectByType<ObjectiveManager>();
        if (secuencia == null && string.IsNullOrEmpty(objetivoRequerido)) secuencia = FindAnyObjectByType<SecuenciaEscape>();
    }

    private ObjectiveManager objetivos;

    /// <summary>True si se cumplen las condiciones para abrir (evacuación activa u objetivo completado).</summary>
    private bool Permitido =>
        !string.IsNullOrEmpty(objetivoRequerido) ? objetivos != null && objetivos.EstaCompletado(objetivoRequerido)
                                                  : secuencia == null || secuencia.Activa;

    private void Update()
    {
        // Balizas: giran y laten en rojo mientras está cerrada; verdes al conceder el acceso.
        bool verde = EstadoActual != Estado.Cerrada;
        float t = Time.time;
        Color c = verde ? new Color(0.3f, 1f, 0.45f) : new Color(1f, 0.15f, 0.08f);
        foreach (var l in balizas)
        {
            if (l == null) continue;
            l.color = c;
            l.intensity = verde ? 4f : 1.5f + Mathf.Abs(Mathf.Sin(t * 3f)) * 3f;
            l.transform.localRotation = Quaternion.Euler(30f, t * (verde ? 360f : 180f), 0f);
        }
        PintorEmisivo.Aplicar(pantallas, c, verde ? 4f : 1.5f + Mathf.Abs(Mathf.Sin(t * 3f)) * 2f);
    }

    private void OnTriggerEnter(Collider otro)
    {
        if (EstadoActual != Estado.Cerrada || otro.GetComponent<PlayerController>() == null) return;
        if (!Permitido)
        {
            if (hud != null && Time.time > avisoDenegadoHasta) { hud.MostrarMensaje(mensajeDenegado, 3f); avisoDenegadoHasta = Time.time + 4f; }
            Sonidos.Reproducir(this, Sonidos.Error, 0.7f);
            return;
        }
        StartCoroutine(Abrir());
    }

    private void OnTriggerStay(Collider otro)
    {
        // Si la evacuación se activa con R-01 ya dentro de la zona, también se abre.
        if (EstadoActual == Estado.Cerrada && Permitido && otro.GetComponent<PlayerController>() != null)
            StartCoroutine(Abrir());
    }

    private IEnumerator Abrir()
    {
        EstadoActual = Estado.Concedido;
        if (hud != null) hud.MostrarMensaje(mensajeConcedido, 3.5f);
        Sonidos.Reproducir(this, Sonidos.Activado, 1f);
        yield return new WaitForSeconds(esperaAntesDeAbrir);

        EstadoActual = Estado.Abriendo;
        Sonidos.Reproducir(this, Sonidos.Sirena, 0.5f);
        foreach (var e in efectos) if (e != null) e.Play();
        if (porton != null)
        {
            porton.Abrir();
            while (porton.EnMovimiento) yield return null;
        }
        EstadoActual = Estado.Abierta;
    }
}
