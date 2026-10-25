using UnityEngine;

/// <summary>
/// Base de todo lo que R-01 puede usar con la tecla de interacción (F).
/// El objeto necesita un collider (puede ser trigger) para que el Interactor lo detecte.
/// </summary>
public abstract class Interactable : MonoBehaviour
{
    /// <summary>Texto de la indicación, por ejemplo "Abrir compuerta".</summary>
    public abstract string Texto { get; }

    /// <summary>Si es false, la indicación se muestra pero la acción no se ejecuta.</summary>
    public virtual bool Disponible => true;

    /// <summary>Si es false, el objeto deja de mostrar indicación (por ejemplo, ya recogido).</summary>
    public virtual bool Visible => isActiveAndEnabled;

    public abstract void Interactuar(GameObject jugador);
}
