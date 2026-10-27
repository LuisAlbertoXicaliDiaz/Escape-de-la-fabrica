using UnityEngine;

/// <summary>
/// Nodo eléctrico apagado que se reactiva con el pulso de R-01 dentro de su alcance.
/// Cada nodo reactivado suma progreso al objetivo indicado ("nodos").
/// La luz pasa de roja (sin energía) a cian (reactivado).
/// </summary>
public class NodoEnergia : MonoBehaviour
{
    [SerializeField] private float alcance = 4.5f;
    [SerializeField] private string objetivo = "nodos";
    [SerializeField] private Light luz;
    [Tooltip("Nombre en los mensajes (por ejemplo, \"Nodo eléctrico\" o \"Generador\").")]
    [SerializeField] private string etiqueta = "Nodo eléctrico";

    public bool Activo { get; private set; }

    private ObjectiveManager objetivos;
    private GameplayHUD hud;

    private void Start()
    {
        objetivos = FindAnyObjectByType<ObjectiveManager>();
        hud = FindAnyObjectByType<GameplayHUD>();
        if (luz != null) luz.color = new Color(1f, 0.2f, 0.15f);
    }

    private void OnEnable() { ElectricPulse.PulsoEmitido += AlRecibirPulso; }
    private void OnDisable() { ElectricPulse.PulsoEmitido -= AlRecibirPulso; }

    private void AlRecibirPulso(Vector3 origen)
    {
        if (Activo) return;
        float d = Vector3.Distance(origen, transform.position);
        if (d > alcance)
        {
            if (d < alcance * 2.5f && hud != null) hud.MostrarMensaje(etiqueta + ": acércate más para reactivarlo", 1.5f);
            return;
        }

        Activo = true;
        if (luz != null) { luz.color = new Color(0.3f, 0.9f, 1f); luz.intensity *= 1.6f; }
        Sonidos.Reproducir(this, Sonidos.Activado);
        Destello.Crear(transform.position + Vector3.up * 2f, new Color(0.3f, 0.9f, 1f), 8f, 8f, 0.6f);
        if (objetivos != null)
        {
            objetivos.Progresar(objetivo);
            if (hud != null) hud.MostrarMensaje(etiqueta + " reactivado (" + objetivos.Progreso(objetivo) + "/" + objetivos.Requerido(objetivo) + ")");
        }
    }
}
