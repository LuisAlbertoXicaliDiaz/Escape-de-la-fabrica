using UnityEngine;

/// <summary>
/// Luz puntual temporal que se apaga sola. Sirve de feedback cuando el pulso u otra acción
/// afecta a un objeto.
/// </summary>
public class Destello : MonoBehaviour
{
    private Light luz;
    private float duracion;
    private float intensidadInicial;
    private float tiempo;

    public static void Crear(Vector3 posicion, Color color, float intensidad = 6f, float alcance = 6f, float duracion = 0.4f)
    {
        var go = new GameObject("Destello");
        go.transform.position = posicion;
        var luz = go.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = alcance;
        luz.shadows = LightShadows.None;
        var d = go.AddComponent<Destello>();
        d.luz = luz;
        d.duracion = Mathf.Max(0.05f, duracion);
        d.intensidadInicial = intensidad;
    }

    private void Update()
    {
        tiempo += Time.deltaTime;
        luz.intensity = Mathf.Lerp(intensidadInicial, 0f, tiempo / duracion);
        if (tiempo >= duracion) Destroy(gameObject);
    }
}
