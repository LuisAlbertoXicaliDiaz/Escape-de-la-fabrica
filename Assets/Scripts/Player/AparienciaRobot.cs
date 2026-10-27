using UnityEngine;

/// <summary>
/// Aspecto del modelo de R-01: aplica el estilo (skin) elegido en el menú principal y corrige el visor.
/// El material de visor del paquete RobotSphere es "transparente" pero con alfa 1, así que tapaba los ojos
/// con una cúpula blanca; aquí se sustituye por un cristal oscuro que deja ver los ojos encendidos.
/// Los materiales los asigna el constructor; el estilo se guarda en Ajustes.Estilo.
/// </summary>
public class AparienciaRobot : MonoBehaviour
{
    [System.Serializable]
    public struct Estilo
    {
        public string nombre;
        public Material cuerpo;
        public Material ojos;
        public string descripcion;
        public Color colorBase, colorAcento, colorOjos; // muestras del selector del menú
    }

    [SerializeField] private Estilo[] estilos;
    [SerializeField] private Material cristalVisor;
    [SerializeField] private Renderer[] rendCuerpo;
    [SerializeField] private Renderer[] rendOjos;
    [SerializeField] private Renderer[] rendVisor;

    public int Cantidad => estilos != null ? estilos.Length : 0;
    public string Nombre(int i) => estilos[Mathf.Clamp(i, 0, Cantidad - 1)].nombre;
    public Estilo Datos(int i) => estilos[Mathf.Clamp(i, 0, Cantidad - 1)];
    public int EstiloActual { get; private set; } = -1;

    private void OnEnable()
    {
        Ajustes.Cambio += Aplicar;
        Aplicar();
    }

    private void OnDisable() => Ajustes.Cambio -= Aplicar;

    public void Aplicar()
    {
        if (Cantidad == 0) return;
        int i = Mathf.Clamp(Ajustes.Estilo, 0, Cantidad - 1);
        if (i == EstiloActual) return;
        EstiloActual = i;
        foreach (var r in rendCuerpo) if (r != null) r.sharedMaterial = estilos[i].cuerpo;
        foreach (var r in rendOjos) if (r != null) r.sharedMaterial = estilos[i].ojos;
        foreach (var r in rendVisor) if (r != null) r.sharedMaterial = cristalVisor;
    }
}
