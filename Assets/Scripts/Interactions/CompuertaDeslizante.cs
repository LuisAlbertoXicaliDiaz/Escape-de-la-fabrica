using System.Collections;
using UnityEngine;

/// <summary>
/// Movimiento de una compuerta que sube para abrirse y baja para cerrarse.
/// Lo usan PuertaObjetivo, PuertaAtajo, PanelSecreto y el portón final.
/// (PulseDoor conserva su propia lógica original.)
/// </summary>
public class CompuertaDeslizante : MonoBehaviour, IActivable
{
    [SerializeField] private float alturaApertura = 6f;
    [SerializeField] private float duracion = 1.2f;
    [SerializeField] private bool abiertaAlEmpezar = false;

    public bool Abierta { get; private set; }
    public bool EnMovimiento => rutina != null;

    private Vector3 posicionCerrada;
    private Coroutine rutina;

    private void Awake()
    {
        posicionCerrada = transform.position;
        if (abiertaAlEmpezar) { transform.position = posicionCerrada + Vector3.up * alturaApertura; Abierta = true; }
    }

    public void Abrir() => Mover(true);
    public void Cerrar() => Mover(false);
    public void Activar() => Abrir();
    public void Desactivar() => Cerrar();

    private void Mover(bool abrir)
    {
        if (Abierta == abrir && rutina == null) return;
        Abierta = abrir;
        if (rutina != null) StopCoroutine(rutina);
        rutina = StartCoroutine(Animar(abrir ? posicionCerrada + Vector3.up * alturaApertura : posicionCerrada));
        Sonidos.Reproducir(this, Sonidos.Puerta, 0.8f);
    }

    private IEnumerator Animar(Vector3 destino)
    {
        Vector3 inicio = transform.position;
        float d = Mathf.Max(0.05f, duracion);
        for (float t = 0; t < d; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(inicio, destino, Mathf.SmoothStep(0f, 1f, t / d));
            yield return null;
        }
        transform.position = destino;
        rutina = null;
    }
}
