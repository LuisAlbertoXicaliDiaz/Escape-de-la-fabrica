using System;
using UnityEngine;

/// <summary>
/// Opciones del jugador guardadas en PlayerPrefs: volumen de música, volumen de efectos y
/// sensibilidad del ratón. Los menús las modifican y los sistemas que las usan escuchan "Cambio".
/// </summary>
public static class Ajustes
{
    const string ClaveMusica = "ajustes.volumenMusica";
    const string ClaveEfectos = "ajustes.volumenEfectos";
    const string ClaveSensibilidad = "ajustes.sensibilidad";
    const string ClaveEstilo = "ajustes.estiloRobot";

    public static event Action Cambio;

    // Se leen de PlayerPrefs una vez y se guardan en memoria (se consultan cada frame).
    static float? musica, efectos, sensibilidad;

    public static float VolumenMusica
    {
        get => musica ??= PlayerPrefs.GetFloat(ClaveMusica, 0.55f);
        set { musica = Mathf.Clamp01(value); Guardar(ClaveMusica, musica.Value); }
    }

    public static float VolumenEfectos
    {
        get => efectos ??= PlayerPrefs.GetFloat(ClaveEfectos, 0.9f);
        set { efectos = Mathf.Clamp01(value); Guardar(ClaveEfectos, efectos.Value); }
    }

    /// <summary>Multiplicador de la sensibilidad del ratón (0.3 a 2; 1 = la original).</summary>
    public static float Sensibilidad
    {
        get => sensibilidad ??= PlayerPrefs.GetFloat(ClaveSensibilidad, 1f);
        set { sensibilidad = Mathf.Clamp(value, 0.3f, 2f); Guardar(ClaveSensibilidad, sensibilidad.Value); }
    }

    /// <summary>Índice del estilo (skin) de R-01 elegido en el menú principal.</summary>
    public static int Estilo
    {
        get => estilo ??= PlayerPrefs.GetInt(ClaveEstilo, 0);
        set { estilo = Mathf.Max(0, value); PlayerPrefs.SetInt(ClaveEstilo, estilo.Value); PlayerPrefs.Save(); Cambio?.Invoke(); }
    }
    static int? estilo;

    static void Guardar(string clave, float valor)
    {
        PlayerPrefs.SetFloat(clave, valor);
        PlayerPrefs.Save();
        Cambio?.Invoke();
    }
}
