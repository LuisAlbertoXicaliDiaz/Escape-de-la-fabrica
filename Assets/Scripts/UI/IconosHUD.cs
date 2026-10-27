using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Iconos y fondos del HUD dibujados por código (el proyecto no incluye sprites de interfaz).
/// Cada forma se define con una función de distancia y se rasteriza una vez con bordes suaves.
/// </summary>
public static class IconosHUD
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    /// <summary>Rectángulo redondeado blanco para paneles (9-slice: se tiñe con Image.color).</summary>
    public static Sprite Panel => Obtener("panel", 64, 64, (x, y) => Relleno(RectRedondeado(x, y, 32, 32, 31, 31, 12)), new Vector4(16, 16, 16, 16));

    /// <summary>Contorno redondeado (marco de la tecla de interacción).</summary>
    public static Sprite Marco => Obtener("marco", 64, 64, (x, y) =>
    {
        float d = RectRedondeado(x, y, 32, 32, 30, 30, 10);
        return Mathf.Clamp01(1f - Mathf.Abs(d + 2.5f) / 1.5f);
    }, new Vector4(16, 16, 16, 16));

    /// <summary>Celda de batería (vida).</summary>
    public static Sprite Bateria => Obtener("bateria", 32, 56, (x, y) =>
        Mathf.Max(Relleno(RectRedondeado(x, y, 16, 25, 13, 24, 4)), Relleno(RectRedondeado(x, y, 16, 51, 6, 4, 2))));

    /// <summary>Engranaje (componentes).</summary>
    public static Sprite Engranaje => Obtener("engranaje", 64, 64, (x, y) =>
    {
        float dx = x - 32, dy = y - 32, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
        float dientes = 22f + 6f * Mathf.Clamp(Mathf.Sin(a * 8f) * 3f, -1f, 1f);
        return Relleno(r - dientes) * (1f - Relleno(r - 9f));
    });

    /// <summary>Rayo (pulso eléctrico).</summary>
    public static Sprite Rayo => Obtener("rayo", 64, 64, (x, y) =>
        Relleno(Poligono(x, y, new[] { new Vector2(38, 62), new Vector2(14, 28), new Vector2(30, 28), new Vector2(24, 2), new Vector2(50, 38), new Vector2(34, 38) })));

    /// <summary>Rombo (objetivo).</summary>
    public static Sprite Rombo => Obtener("rombo", 32, 32, (x, y) => Relleno(Mathf.Abs(x - 16) + Mathf.Abs(y - 16) - 13f));

    /// <summary>Círculo (ojos en las muestras de estilo, puntos de estado).</summary>
    public static Sprite Circulo => Obtener("circulo", 32, 32, (x, y) => Relleno(new Vector2(x - 16, y - 16).magnitude - 14f));

    /// <summary>Triángulo de aviso con signo de exclamación (mensajes de peligro y bloqueo).</summary>
    public static Sprite Aviso => Obtener("aviso", 64, 64, (x, y) =>
    {
        float tri = Relleno(Poligono(x, y, new[] { new Vector2(32, 60), new Vector2(4, 6), new Vector2(60, 6) }));
        float signo = Mathf.Max(Relleno(RectRedondeado(x, y, 32, 34, 3.5f, 12, 3)), Relleno(new Vector2(x - 32, y - 14).magnitude - 4f));
        return tri * (1f - signo);
    });

    /// <summary>Marca de verificación (objetivo completado).</summary>
    public static Sprite Check => Obtener("check", 64, 64, (x, y) =>
        Relleno(Poligono(x, y, new[] { new Vector2(6, 34), new Vector2(16, 44), new Vector2(26, 30), new Vector2(54, 58), new Vector2(62, 48), new Vector2(26, 10) })));

    /// <summary>Viñeta radial para el destello de daño (transparente en el centro).</summary>
    public static Sprite Vineta => Obtener("vineta", 256, 256, (x, y) =>
    {
        float dx = (x - 128) / 128f, dy = (y - 128) / 128f;
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) / 0.6f));
    });

    // ------------------------------------------------------------------ rasterizado

    static Sprite Obtener(string nombre, int ancho, int alto, Func<float, float, float> alfa, Vector4 borde = default)
    {
        if (cache.TryGetValue(nombre, out Sprite s) && s != null) return s;
        var tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "HUD_" + nombre };
        var px = new Color32[ancho * alto];
        for (int y = 0; y < alto; y++)
            for (int x = 0; x < ancho; x++)
                px[y * ancho + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alfa(x + 0.5f, y + 0.5f)) * 255));
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, ancho, alto), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, borde);
        s.name = nombre;
        cache[nombre] = s;
        return s;
    }

    /// <summary>Distancia con signo a un rectángulo redondeado (negativa dentro).</summary>
    static float RectRedondeado(float x, float y, float cx, float cy, float hx, float hy, float radio)
    {
        float qx = Mathf.Abs(x - cx) - (hx - radio), qy = Mathf.Abs(y - cy) - (hy - radio);
        float fuera = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
        return fuera + Mathf.Min(Mathf.Max(qx, qy), 0) - radio;
    }

    /// <summary>Distancia con signo aproximada a un polígono (negativa dentro).</summary>
    static float Poligono(float x, float y, Vector2[] v)
    {
        var p = new Vector2(x, y);
        float d = float.MaxValue; bool dentro = false;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
        {
            Vector2 e = v[i] - v[j], w = p - v[j];
            Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
            d = Mathf.Min(d, b.magnitude);
            if ((v[i].y > y) != (v[j].y > y) && x < (v[j].x - v[i].x) * (y - v[i].y) / (v[j].y - v[i].y) + v[i].x) dentro = !dentro;
        }
        return dentro ? -d : d;
    }

    /// <summary>Convierte una distancia con signo en cobertura con 1 px de suavizado.</summary>
    static float Relleno(float distancia) => Mathf.Clamp01(0.5f - distancia);
}
