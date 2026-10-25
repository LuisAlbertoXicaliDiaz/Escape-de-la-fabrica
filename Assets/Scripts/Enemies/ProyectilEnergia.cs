using UnityEngine;

/// <summary>
/// Proyectil de energía lento y visible. Avanza en línea recta, comprueba impactos con un
/// SphereCast cada frame y desaparece al chocar o tras unos segundos.
/// </summary>
public class ProyectilEnergia : MonoBehaviour
{
    private Vector3 velocidad;
    private int danio;
    private Transform propietario;
    private float vida = 4f;
    private const float Radio = 0.2f;

    public static ProyectilEnergia Crear(Vector3 posicion, Vector3 velocidad, int danio, Material material, Transform propietario)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "ProyectilEnergia";
        Destroy(go.GetComponent<Collider>()); // los impactos se calculan con SphereCast
        go.transform.position = posicion;
        go.transform.localScale = Vector3.one * 0.4f;
        var rend = go.GetComponent<Renderer>();
        if (material != null) rend.sharedMaterial = material;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var p = go.AddComponent<ProyectilEnergia>();
        p.velocidad = velocidad;
        p.danio = danio;
        p.propietario = propietario;
        return p;
    }

    private void Update()
    {
        vida -= Time.deltaTime;
        if (vida <= 0f) { Destroy(gameObject); return; }

        Vector3 paso = velocidad * Time.deltaTime;
        var impactos = Physics.SphereCastAll(transform.position, Radio, paso.normalized, paso.magnitude, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in impactos)
        {
            if (propietario != null && h.transform.IsChildOf(propietario)) continue;
            var salud = h.collider.GetComponentInParent<PlayerHealth>();
            if (salud != null) salud.RecibirDanio(danio, transform.position);
            Destello.Crear(h.point, new Color(1f, 0.5f, 0.2f), 4f, 4f, 0.25f);
            Destroy(gameObject);
            return;
        }
        transform.position += paso;
    }
}
