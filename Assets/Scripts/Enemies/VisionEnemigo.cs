using UnityEngine;

/// <summary>
/// Sensor de visión: distancia, campo de visión horizontal y línea de visión real
/// (un raycast que no puede atravesar paredes, estanterías ni contenedores).
/// A muy corta distancia el enemigo "nota" a R-01 aunque esté a su espalda.
/// </summary>
public class VisionEnemigo : MonoBehaviour
{
    [SerializeField] private Transform ojo;
    [SerializeField] private float alcance = 11f;
    [SerializeField] private float anguloVision = 100f;
    [SerializeField] private float distanciaProximidad = 1.6f;
    [SerializeField] private LayerMask capasBloqueo = ~0;

    private readonly RaycastHit[] impactos = new RaycastHit[16];

    public Transform Ojo => ojo != null ? ojo : transform;
    public float Alcance => alcance;

    public bool PuedeVer(Transform objetivo)
    {
        if (objetivo == null) return false;
        Vector3 origen = Ojo.position;
        Vector3 destino = objetivo.position + Vector3.up * 0.3f;
        Vector3 haciaObjetivo = destino - origen;
        float distancia = haciaObjetivo.magnitude;
        if (distancia > alcance) return false;

        Vector3 plano = haciaObjetivo; plano.y = 0f;
        Vector3 frente = Ojo.forward; frente.y = 0f;
        bool cerca = plano.magnitude <= distanciaProximidad;
        if (!cerca && plano.sqrMagnitude > 0.0001f && Vector3.Angle(frente, plano) > anguloVision * 0.5f) return false;

        int total = Physics.RaycastNonAlloc(origen, haciaObjetivo / distancia, impactos, distancia, capasBloqueo, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < total; i++)
        {
            Transform t = impactos[i].transform;
            if (t.IsChildOf(transform) || t.IsChildOf(objetivo)) continue;
            return false; // algo se interpone
        }
        return true;
    }
}
