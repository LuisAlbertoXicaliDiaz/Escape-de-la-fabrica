/// <summary>
/// Algo que un panel, una palanca o un objetivo puede encender o apagar
/// (compuertas, peligros, torretas, alarmas...).
/// </summary>
public interface IActivable
{
    void Activar();
    void Desactivar();
}
