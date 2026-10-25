using UnityEngine;

/// <summary>Cámara del menú principal: gira despacio alrededor de un punto y se balancea un poco.</summary>
public class CamaraMenu : MonoBehaviour
{
    [SerializeField] private Vector3 centro = Vector3.zero;
    [SerializeField] private float radio = 9f;
    [SerializeField] private float altura = 3f;
    [SerializeField] private float velocidadGrados = 4f;
    [SerializeField] private float anguloInicial = 200f;
    [SerializeField] private float amplitudArco = 35f;
    [SerializeField] private Vector3 desplazamientoMirada = new Vector3(0f, 1.2f, 0f);

    private void LateUpdate()
    {
        // Va y vuelve en un arco (en lugar de dar la vuelta completa) para no enseñar la parte trasera del decorado.
        float t = Time.unscaledTime;
        float ang = (anguloInicial + Mathf.Sin(t * velocidadGrados * Mathf.Deg2Rad) * amplitudArco) * Mathf.Deg2Rad;
        var pos = centro + new Vector3(Mathf.Sin(ang) * radio, altura + Mathf.Sin(t * 0.37f) * 0.25f, Mathf.Cos(ang) * radio);
        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(centro + desplazamientoMirada - pos);
    }
}
