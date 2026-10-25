using UnityEngine;

/// <summary>
/// Completa un objetivo cuando la PulseDoor indicada se abre. PulseDoor no expone eventos,
/// así que se consulta su propiedad pública EstaAbierta unas pocas veces por segundo.
/// </summary>
public class ObjetivoPuertaAbierta : MonoBehaviour
{
    [SerializeField] private PulseDoor puerta;
    [SerializeField] private string objetivo = "seguridad";

    private ObjectiveManager objetivos;
    private bool hecho;

    private void Start()
    {
        objetivos = FindAnyObjectByType<ObjectiveManager>();
        InvokeRepeating(nameof(Comprobar), 0.25f, 0.25f);
    }

    private void Comprobar()
    {
        if (hecho || puerta == null || !puerta.EstaAbierta) return;
        hecho = true;
        CancelInvoke(nameof(Comprobar));
        Sonidos.Reproducir(puerta, Sonidos.Puerta);
        if (objetivos != null) objetivos.Completar(objetivo);
    }
}
