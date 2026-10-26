using UnityEngine;

/// <summary>
/// Trigger que activa una vez una lista de IActivable cuando R-01 entra (por ejemplo, despierta al jefe
/// al entrar en su cámara). Opcionalmente muestra un mensaje en el HUD.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ZonaActivadora : MonoBehaviour
{
    [SerializeField] private MonoBehaviour[] activar;
    [SerializeField] private string mensaje = "";

    public bool Usada { get; private set; }

    private void OnTriggerEnter(Collider otro)
    {
        if (Usada || otro.GetComponent<PlayerController>() == null) return;
        Usada = true;
        foreach (var m in activar) if (m is IActivable a) a.Activar();
        if (!string.IsNullOrEmpty(mensaje))
        {
            var hud = FindAnyObjectByType<GameplayHUD>();
            if (hud != null) hud.MostrarMensaje(mensaje, 3f);
        }
    }

    /// <summary>Permite volver a usarla (al reaparecer R-01 el jefe vuelve a dormir).</summary>
    public void Rearmar() => Usada = false;

    private PlayerHealth salud;

    private void Start()
    {
        salud = FindAnyObjectByType<PlayerHealth>();
        if (salud != null) salud.Reaparecido += Rearmar;
    }

    private void OnDestroy()
    {
        if (salud != null) salud.Reaparecido -= Rearmar;
    }
}
