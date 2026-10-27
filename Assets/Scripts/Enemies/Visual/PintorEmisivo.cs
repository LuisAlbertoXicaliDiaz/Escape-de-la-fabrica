using UnityEngine;

/// <summary>
/// Cambia el color emisivo de una pieza sin crear copias del material (usa MaterialPropertyBlock),
/// así todos los enemigos comparten los mismos materiales.
/// </summary>
public static class PintorEmisivo
{
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int Emision = Shader.PropertyToID("_EmissionColor");
    static MaterialPropertyBlock bloque;

    public static void Aplicar(Renderer r, Color color, float intensidad)
    {
        if (r == null) return;
        bloque ??= new MaterialPropertyBlock();
        r.GetPropertyBlock(bloque);
        bloque.SetColor(BaseColor, color * 0.4f);
        bloque.SetColor(Emision, color * intensidad);
        r.SetPropertyBlock(bloque);
    }

    /// <summary>Solo cambia la emisión (para modelos texturizados: no tiñe el color base de la pieza).</summary>
    public static void AplicarEmision(Renderer r, Color color, float intensidad)
    {
        if (r == null) return;
        bloque ??= new MaterialPropertyBlock();
        r.GetPropertyBlock(bloque);
        bloque.SetColor(Emision, color * intensidad);
        r.SetPropertyBlock(bloque);
    }

    public static void AplicarEmision(Renderer[] rs, Color color, float intensidad)
    {
        if (rs == null) return;
        foreach (var r in rs) AplicarEmision(r, color, intensidad);
    }

    public static void Aplicar(Renderer[] rs, Color color, float intensidad)
    {
        if (rs == null) return;
        foreach (var r in rs) Aplicar(r, color, intensidad);
    }

    /// <summary>Colores de estado comunes a todos los enemigos.</summary>
    public static readonly Color Cian = new Color(0.3f, 0.9f, 1f);
    public static readonly Color Ambar = new Color(1f, 0.62f, 0.1f);
    public static readonly Color Rojo = new Color(1f, 0.15f, 0.08f);
}
