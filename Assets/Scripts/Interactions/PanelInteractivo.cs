using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Panel, válvula o palanca que se usa con F una sola vez.
/// Activa o desactiva los IActivable indicados y, opcionalmente, completa un objetivo.
/// </summary>
public class PanelInteractivo : Interactable
{
    [SerializeField] private string texto = "Usar panel";
    [SerializeField] private string mensaje = "";
    [Tooltip("Objetos con un componente IActivable que se activan.")]
    [SerializeField] private List<MonoBehaviour> activar = new List<MonoBehaviour>();
    [Tooltip("Objetos con un componente IActivable que se desactivan.")]
    [SerializeField] private List<MonoBehaviour> desactivar = new List<MonoBehaviour>();
    [SerializeField] private string objetivoQueCompleta = "";
    [SerializeField] private string objetivoRequerido = "";
    [SerializeField] private string textoBloqueado = "Sin energía";
    [Tooltip("Luz indicadora: roja mientras no se ha usado y verde después.")]
    [SerializeField] private Light indicador;

    private bool usado;
    private ObjectiveManager objetivos;
    private GameplayHUD hud;

    public bool Usado => usado;
    public override string Texto => Disponible ? texto : textoBloqueado;
    public override bool Disponible => string.IsNullOrEmpty(objetivoRequerido) || (objetivos != null && objetivos.EstaCompletado(objetivoRequerido));
    public override bool Visible => base.Visible && !usado;

    private void Start()
    {
        objetivos = FindAnyObjectByType<ObjectiveManager>();
        hud = FindAnyObjectByType<GameplayHUD>();
        if (indicador != null) indicador.color = new Color(1f, 0.3f, 0.2f);
    }

    public override void Interactuar(GameObject jugador)
    {
        if (usado) return;
        usado = true;

        foreach (var m in activar) if (m is IActivable a) a.Activar();
        foreach (var m in desactivar) if (m is IActivable a) a.Desactivar();
        if (!string.IsNullOrEmpty(objetivoQueCompleta) && objetivos != null) objetivos.Completar(objetivoQueCompleta);

        if (indicador != null) indicador.color = new Color(0.3f, 1f, 0.45f);
        Sonidos.Reproducir(this, Sonidos.Activado);
        Destello.Crear(transform.position + Vector3.up, new Color(0.3f, 1f, 0.45f));
        if (hud != null && !string.IsNullOrEmpty(mensaje)) hud.MostrarMensaje(mensaje);
    }
}
