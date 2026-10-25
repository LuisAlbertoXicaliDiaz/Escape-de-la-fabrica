using System;
using UnityEngine;

/// <summary>
/// Cuenta los componentes opcionales recogidos durante la partida.
/// El total se calcula al empezar a partir de los Recogible de tipo Componente de la escena.
/// Al reaparecer en un punto de control lo recogido se conserva; al reiniciar el nivel (R) se pierde.
/// </summary>
public class RegistroColeccionables : MonoBehaviour
{
    public int Total { get; private set; }
    public int Recogidos { get; private set; }
    public event Action Cambio;

    private void Start()
    {
        foreach (var r in FindObjectsByType<Recogible>(FindObjectsSortMode.None))
            if (r.Tipo == Recogible.TipoRecogible.Componente) Total++;
        Cambio?.Invoke();
    }

    public void Registrar()
    {
        Recogidos++;
        Cambio?.Invoke();
    }
}
