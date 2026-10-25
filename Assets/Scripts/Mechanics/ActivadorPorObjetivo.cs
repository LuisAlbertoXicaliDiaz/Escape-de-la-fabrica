using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cuando se completa un objetivo, habilita componentes y activa IActivables.
/// Ejemplo: el PulseSwitch de la puerta de seguridad empieza deshabilitado (sin energía)
/// y se habilita al reactivar los tres nodos.
/// </summary>
public class ActivadorPorObjetivo : MonoBehaviour
{
    [SerializeField] private string objetivo = "nodos";
    [SerializeField] private List<Behaviour> habilitar = new List<Behaviour>();
    [SerializeField] private List<MonoBehaviour> activar = new List<MonoBehaviour>();
    [Tooltip("IActivables que se desactivan (por ejemplo, un peligro que deja de funcionar).")]
    [SerializeField] private List<MonoBehaviour> desactivar = new List<MonoBehaviour>();
    [SerializeField] private Light indicador;
    [SerializeField] private string mensaje = "";

    private ObjectiveManager objetivos;

    private void Start()
    {
        objetivos = FindAnyObjectByType<ObjectiveManager>();
        if (objetivos == null) return;
        objetivos.ObjetivoCompletado += AlCompletar;
        if (indicador != null) indicador.color = new Color(1f, 0.25f, 0.15f);
        if (objetivos.EstaCompletado(objetivo)) Aplicar();
    }

    private void OnDestroy()
    {
        if (objetivos != null) objetivos.ObjetivoCompletado -= AlCompletar;
    }

    private void AlCompletar(ObjectiveManager.Objetivo o)
    {
        if (o.id == objetivo) Aplicar();
    }

    private void Aplicar()
    {
        foreach (var b in habilitar) if (b != null) b.enabled = true;
        foreach (var m in activar) if (m is IActivable a) a.Activar();
        foreach (var m in desactivar) if (m is IActivable d) d.Desactivar();
        if (indicador != null) indicador.color = new Color(0.3f, 0.9f, 1f);
        var hud = FindAnyObjectByType<GameplayHUD>();
        if (hud != null && !string.IsNullOrEmpty(mensaje)) hud.MostrarMensaje(mensaje, 3f);
    }
}
