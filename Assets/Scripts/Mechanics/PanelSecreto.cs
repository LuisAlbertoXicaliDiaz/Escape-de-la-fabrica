using UnityEngine;

/// <summary>
/// Panel de pared con una grieta iluminada que se abre al recibir un pulso cercano
/// y revela una zona secreta.
/// </summary>
[RequireComponent(typeof(CompuertaDeslizante))]
public class PanelSecreto : MonoBehaviour
{
    [SerializeField] private float alcance = 5f;

    private CompuertaDeslizante compuerta;

    private void Awake() { compuerta = GetComponent<CompuertaDeslizante>(); }
    private void OnEnable() { ElectricPulse.PulsoEmitido += AlRecibirPulso; }
    private void OnDisable() { ElectricPulse.PulsoEmitido -= AlRecibirPulso; }

    private void AlRecibirPulso(Vector3 origen)
    {
        if (compuerta.Abierta) return;
        // Distancia a la superficie del panel, no a su centro: es ancho.
        var col = GetComponent<Collider>();
        Vector3 punto = col != null ? col.ClosestPoint(origen) : transform.position;
        if (Vector3.Distance(origen, punto) > alcance) return;

        compuerta.Abrir();
        Destello.Crear(punto, new Color(0.3f, 0.9f, 1f), 8f, 8f, 0.6f);
        var hud = FindAnyObjectByType<GameplayHUD>();
        if (hud != null) hud.MostrarMensaje("Has descubierto una sala oculta");
    }
}
