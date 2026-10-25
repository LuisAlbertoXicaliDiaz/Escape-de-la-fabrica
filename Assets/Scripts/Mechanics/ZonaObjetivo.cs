using UnityEngine;

/// <summary>
/// Trigger que completa un objetivo la primera vez que R-01 entra (por ejemplo, salir del taller).
/// </summary>
public class ZonaObjetivo : MonoBehaviour
{
    [SerializeField] private string objetivo = "explorar";
    [SerializeField] private string mensaje = "";

    private bool usado;

    private void OnTriggerEnter(Collider otro)
    {
        if (usado || otro.GetComponent<PlayerController>() == null) return;
        usado = true;
        var objetivos = FindAnyObjectByType<ObjectiveManager>();
        if (objetivos != null) objetivos.Completar(objetivo);
        var hud = FindAnyObjectByType<GameplayHUD>();
        if (hud != null && !string.IsNullOrEmpty(mensaje)) hud.MostrarMensaje(mensaje, 3f);
    }
}
