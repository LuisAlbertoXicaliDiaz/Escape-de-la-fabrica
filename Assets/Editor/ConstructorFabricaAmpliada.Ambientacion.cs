using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Ambientación de Nivel_FabricaAmpliada y del menú principal (parte del constructor):
///   - Cielo panorámico de atardecer generado por código (degradado, sol bajo, nubes, estrellas,
///     silueta de una ciudad industrial con chimeneas, humo y ventanas encendidas).
///   - Sol direccional alineado con el del cielo, luz ambiental y niebla del color de la bruma del horizonte.
///   - Perfil de postprocesado (bloom, tonemapping ACES, ajuste de color y viñeta).
///   - Partículas de polvo en suspensión en las naves interiores.
///   - Menú de pausa, música de fondo y fundido de entrada en el GestorNivel.
/// La textura del cielo y el perfil se crean una sola vez (si ya existen se reutilizan).
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    const string CarpetaAmbientacion = "Assets/Escape_Fabrica_Generado/Ambientacion";
    const string RutaCielo = CarpetaAmbientacion + "/Cielo_Atardecer_v2.png";
    const string RutaMatCielo = CarpetaAmbientacion + "/Cielo_Atardecer.mat";
    const string RutaPerfil = CarpetaAmbientacion + "/Perfil_Postprocesado_v2.asset";

    // Sol bajo hacia el norte (hacia donde avanza R-01), algo desplazado al este.
    static readonly Vector3 DireccionSol = new Vector3(0.3f, Mathf.Sin(14f * Mathf.Deg2Rad), 0.95f).normalized;
    static readonly Color ColorBruma = new Color(0.47f, 0.40f, 0.44f);

    static void Ambientar(Scene escena, Transform nivel)
    {
        AplicarCieloYLuz(escena, 1.7f);

        // La niebla sustituye a la gris anterior: funde el suelo lejano con la bruma del cielo.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = ColorBruma;
        RenderSettings.fogStartDistance = 80f;
        RenderSettings.fogEndDistance = 400f;

        Polvo(C.Grupo(nivel, "Polvo"));

        var gestor = C.Raiz(escena, "GestorNivel");
        gestor.AddComponent<MenuPausa>();
        gestor.AddComponent<ReproductorMusica>(); // pista inicial: exploración
        gestor.AddComponent<FundidoInicial>();
        C.Informe.Add("Ambientación: cielo de atardecer, sol, niebla, postprocesado, polvo, pausa y música.");
    }

    /// <summary>Cielo, sol, luz ambiental y perfil de postprocesado (lo usan el nivel y el menú).</summary>
    internal static void AplicarCieloYLuz(Scene escena, float intensidadSol)
    {
        RenderSettings.skybox = MaterialCielo();
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.66f, 0.66f, 0.80f);
        RenderSettings.ambientEquatorColor = new Color(0.64f, 0.56f, 0.54f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.24f);
        RenderSettings.reflectionIntensity = 0.6f;

        foreach (var luz in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (luz.type != LightType.Directional) continue;
            luz.transform.rotation = Quaternion.LookRotation(-DireccionSol);
            luz.color = new Color(1f, 0.76f, 0.56f);
            luz.intensity = intensidadSol;
            RenderSettings.sun = luz;
            break;
        }

        var perfil = PerfilPostprocesado();
        foreach (var vol in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (vol.isGlobal) vol.sharedProfile = perfil;
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            var datos = cam.GetComponent<UniversalAdditionalCameraData>();
            if (datos != null) datos.renderPostProcessing = true;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 600f);
        }
    }

    // =====================================================================
    // Postprocesado
    // =====================================================================

    static VolumeProfile PerfilPostprocesado()
    {
        var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RutaPerfil);
        if (perfil != null) return perfil;
        CrearCarpeta(CarpetaAmbientacion);

        perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(perfil, RutaPerfil);

        var bloom = perfil.Add<Bloom>(true);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.6f);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(new Color(1f, 0.9f, 0.8f));

        var tono = perfil.Add<Tonemapping>(true);
        tono.mode.Override(TonemappingMode.ACES);

        var color = perfil.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.5f);
        color.contrast.Override(12f);
        color.saturation.Override(8f);

        var vineta = perfil.Add<Vignette>(true);
        vineta.intensity.Override(0.3f);
        vineta.smoothness.Override(0.4f);

        foreach (var comp in perfil.components)
        {
            comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(comp, perfil);
        }
        EditorUtility.SetDirty(perfil);
        AssetDatabase.SaveAssets();
        C.Informe.Add("Perfil de postprocesado creado: " + RutaPerfil);
        return perfil;
    }

    // =====================================================================
    // Polvo en suspensión
    // =====================================================================

    static void Polvo(Transform g)
    {
        // (centro x, centro z, ancho, fondo) de las naves interiores.
        var zonas = new (string nombre, float x, float z, float ancho, float fondo)[]
        {
            ("Taller_Produccion", 0, 40, 30, 80), ("Almacen", -36, 40, 40, 40), ("Calderas", -36, 90, 40, 40),
            ("Laboratorio", 36, 55, 40, 30), ("Muelle", 15, 105, 60, 48), ("Almacen_Automatizado", -36, -10, 40, 58),
            ("Generadores", 81, 55, 48, 50), ("Fundicion", 76, 105, 60, 48), ("Centro_Seguridad", -36, 130, 40, 38),
        };
        foreach (var z in zonas)
            PolvoZona(g, "Polvo_" + z.nombre, new Vector3(z.x, 3.2f, z.z), new Vector3(z.ancho - 2f, 5.5f, z.fondo - 2f),
                      Mathf.Clamp(z.ancho * z.fondo / 80f, 8f, 26f));
    }

    static void PolvoZona(Transform g, string nombre, Vector3 centro, Vector3 tamano, float tasa)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(g, false);
        go.transform.position = centro;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = true; main.loop = true; main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = new Color(1f, 0.92f, 0.8f, 0.35f);
        main.maxParticles = 220;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = tasa;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = tamano;
        var ruido = ps.noise; ruido.enabled = true; ruido.strength = 0.12f; ruido.frequency = 0.25f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
        col.color = grad;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = matParticulas;
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;
    }

    // =====================================================================
    // Cielo panorámico procedural
    // =====================================================================

    static Material MaterialCielo()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaCielo);
        if (tex == null) tex = GenerarCielo();

        var mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMatCielo);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Skybox/Panoramic"));
            AssetDatabase.CreateAsset(mat, RutaMatCielo);
        }
        mat.SetTexture("_MainTex", tex);
        mat.SetFloat("_Mapping", 1f);   // latitud-longitud
        mat.SetFloat("_ImageType", 0f); // 360 grados
        mat.SetFloat("_Exposure", 1f);
        mat.SetFloat("_Rotation", 0f);
        mat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
        mat.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
        mat.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    struct Chimenea { public float lon, cima, ancho; }

    static Texture2D GenerarCielo()
    {
        const int An = 4096, Al = 2048;
        CrearCarpeta(CarpetaAmbientacion);
        var azar = new System.Random(20261025);
        float Rnd(float a, float b) => a + (float)azar.NextDouble() * (b - a);

        // ---- Siluetas: dos capas de edificios (lejana y cercana), altura en grados por columna.
        var lejana = new float[An];
        var cercana = new float[An];
        var esCercanaVentanas = new bool[An];
        var chimeneas = new List<Chimenea>();
        float GradosPorColumna = 360f / An;
        void Bloque(float[] capa, float lon, float ancho, float alto, int forma)
        {
            int c0 = Mathf.FloorToInt((lon - ancho / 2f) / GradosPorColumna), c1 = Mathf.CeilToInt((lon + ancho / 2f) / GradosPorColumna);
            for (int c = c0; c <= c1; c++)
            {
                float k = (c - c0) / (float)Mathf.Max(1, c1 - c0); // 0..1 a lo ancho
                float h = alto;
                if (forma == 1) h = alto * (0.82f + 0.18f * ((k * 5f) % 1f));                     // tejado en diente de sierra
                else if (forma == 2) h = alto * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(2f * k - 1f, 2f))); // depósito redondeado
                else if (forma == 3) h = alto;                                                    // torre
                int i = ((c % An) + An) % An;
                capa[i] = Mathf.Max(capa[i], h);
            }
        }
        // Capa lejana: muchos bloques bajos y torres de refrigeración.
        for (float lon = 0; lon < 360f; lon += Rnd(1.5f, 4f))
        {
            Bloque(lejana, lon, Rnd(1.5f, 5f), Rnd(0.5f, 1.9f), azar.Next(3));
            if (azar.NextDouble() < 0.06)
            {
                float ancho = Rnd(2.5f, 3.5f), alto = Rnd(2.6f, 3.4f);
                int c0 = Mathf.FloorToInt((lon - ancho / 2f) / GradosPorColumna), c1 = Mathf.CeilToInt((lon + ancho / 2f) / GradosPorColumna);
                for (int c = c0; c <= c1; c++)
                {
                    float x = Mathf.Abs((c - c0) / (float)(c1 - c0) * 2f - 1f); // 0 centro, 1 borde
                    // Perfil hiperbólico: más estrecho a 3/4 de altura.
                    float h = alto * Mathf.Clamp01((1f - x) * 1.6f);
                    int i = ((c % An) + An) % An;
                    lejana[i] = Mathf.Max(lejana[i], h);
                }
            }
        }
        // Capa cercana: naves grandes, depósitos y chimeneas, agrupadas en complejos industriales.
        for (int complejo = 0; complejo < 14; complejo++)
        {
            float centro = Rnd(0f, 360f), extension = Rnd(10f, 26f);
            for (float lon = centro - extension / 2f; lon < centro + extension / 2f; lon += Rnd(1.2f, 3.5f))
            {
                float alto = Rnd(0.8f, 2.6f), ancho = Rnd(2f, 6f);
                Bloque(cercana, lon, ancho, alto, azar.Next(3));
                for (float c = lon - ancho / 2f; c < lon + ancho / 2f; c += GradosPorColumna)
                    esCercanaVentanas[((Mathf.RoundToInt(c / GradosPorColumna) % An) + An) % An] = true;
                if (azar.NextDouble() < 0.35)
                {
                    var ch = new Chimenea { lon = lon + Rnd(-ancho / 3f, ancho / 3f), cima = alto + Rnd(2.5f, 5.5f), ancho = Rnd(0.22f, 0.45f) };
                    Bloque(cercana, ch.lon, ch.ancho, ch.cima, 3);
                    chimeneas.Add(ch);
                }
            }
        }

        // ---- Colores del cielo.
        var cenit = new Color(0.07f, 0.09f, 0.22f);
        var medio = new Color(0.26f, 0.24f, 0.42f);
        var horizonteSol = new Color(1f, 0.58f, 0.32f);
        var horizonteOpuesto = new Color(0.55f, 0.42f, 0.52f);
        var nubeSombra = new Color(0.20f, 0.17f, 0.27f);
        var nubeLuz = new Color(1f, 0.6f, 0.36f);
        var siluetaLejana = Color.Lerp(ColorBruma, new Color(0.2f, 0.18f, 0.27f), 0.5f);
        var siluetaCercana = new Color(0.06f, 0.06f, 0.09f);
        var humoColor = new Color(0.36f, 0.32f, 0.37f);

        float Fbm(float x, float y, int octavas)
        {
            float s = 0f, a = 0.5f, f = 1f;
            for (int o = 0; o < octavas; o++) { s += a * Mathf.PerlinNoise(x * f + 31.7f * o, y * f - 17.3f * o); f *= 2.03f; a *= 0.5f; }
            return s;
        }
        float Hash(int x, int y) { unchecked { uint h = (uint)(x * 73856093 ^ y * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xFFFFFF) / 16777215f; } }

        var px = new Color32[An * Al];
        for (int fila = 0; fila < Al; fila++)
        {
            float v = (fila + 0.5f) / Al;
            float lat = (1f - v) * Mathf.PI;          // 0 = cénit
            float elev = 90f - lat * Mathf.Rad2Deg;   // grados sobre el horizonte
            float sinLat = Mathf.Sin(lat), y = Mathf.Cos(lat);
            for (int col = 0; col < An; col++)
            {
                float u = (col + 0.5f) / An;
                float lon = (0.5f - u) * 2f * Mathf.PI;
                var dir = new Vector3(sinLat * Mathf.Cos(lon), y, sinLat * Mathf.Sin(lon));
                float cosSol = Vector3.Dot(dir, DireccionSol);
                float angSol = Mathf.Acos(Mathf.Clamp(cosSol, -1f, 1f)) * Mathf.Rad2Deg;
                // Componente horizontal hacia el sol (0 = de espaldas, 1 = de frente).
                var hz = new Vector2(dir.x, dir.z).normalized;
                float haciaSol = Vector2.Dot(hz, new Vector2(DireccionSol.x, DireccionSol.z).normalized) * 0.5f + 0.5f;

                Color c;
                if (elev < -0.5f)
                {
                    c = Color.Lerp(ColorBruma, ColorBruma * 0.55f, Mathf.Clamp01(-elev / 25f));
                }
                else
                {
                    float e = Mathf.Max(0f, elev);
                    // Degradado: horizonte (cálido hacia el sol) -> medio -> cénit.
                    var horizonte = Color.Lerp(horizonteOpuesto, horizonteSol, Mathf.Pow(haciaSol, 2.2f));
                    c = Color.Lerp(horizonte, medio, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e / 28f)));
                    c = Color.Lerp(c, cenit, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((e - 18f) / 62f)));
                    // Resplandor y disco solar.
                    c += new Color(1f, 0.55f, 0.25f) * (Mathf.Exp(-angSol / 22f) * 0.35f * (1f - Mathf.Clamp01(e / 50f)));
                    c += new Color(1f, 0.8f, 0.55f) * (Mathf.Exp(-angSol / 4f) * 0.55f);
                    if (angSol < 1.1f) c = Color.Lerp(c, new Color(1f, 0.97f, 0.9f), Mathf.Clamp01((1.1f - angSol) / 0.25f));

                    // Estrellas tenues cerca del cénit, en el lado opuesto al sol.
                    if (e > 30f && Hash(col, fila) > 0.9993f)
                        c += Color.white * (0.5f * Mathf.Clamp01((e - 30f) / 30f) * (1f - haciaSol * 0.8f));

                    // Nubes: ruido proyectado sobre un plano alto (perspectiva natural hacia el horizonte).
                    if (e > 0.5f)
                    {
                        float d = Mathf.Max(dir.y, 0.03f);
                        float nx = dir.x / d * 0.55f, nz = dir.z / d * 0.55f;
                        float n = Fbm(nx * 0.6f + 5f, nz * 1.3f + 9f, 5);
                        float cobertura = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.47f, 0.7f, n));
                        cobertura *= Mathf.Clamp01((e - 1.5f) / 7f) * (1f - 0.6f * Mathf.Clamp01((e - 45f) / 40f));
                        if (cobertura > 0f)
                        {
                            float densidad = Mathf.InverseLerp(0.5f, 0.85f, n);
                            float iluminada = Mathf.Clamp01(Mathf.Exp(-angSol / 35f) * 1.2f + 0.12f) * (1f - densidad * 0.55f);
                            var nube = Color.Lerp(nubeSombra, nubeLuz, iluminada);
                            nube = Color.Lerp(nube, horizonte, Mathf.Clamp01(1f - e / 12f) * 0.5f); // bruma
                            c = Color.Lerp(c, nube, cobertura * 0.92f);
                        }
                    }
                }

                // Bruma del horizonte: todo converge al color de la niebla de la escena.
                c = Color.Lerp(c, ColorBruma, Mathf.Exp(-Mathf.Abs(elev) / 2.2f) * 0.85f);

                // Silueta lejana.
                if (elev > -1f && elev < lejana[col])
                    c = Color.Lerp(siluetaLejana, ColorBruma, Mathf.Clamp01(1f - (elev + 1f) / 1.6f) * 0.5f);

                // Humo de las chimeneas (por detrás de la capa cercana).
                bool bandaChimeneas = elev > -1f && elev < 22f;
                if (bandaChimeneas) foreach (var ch in chimeneas)
                {
                    float dy = elev - ch.cima;
                    if (dy < 0f || dy > 14f) continue;
                    float dLon = Mathf.DeltaAngle(ch.lon, u * 360f);
                    float deriva = dy * 0.3f + Mathf.Sin(dy * 0.5f) * 0.35f;
                    float ancho = ch.ancho * 0.8f + dy * 0.22f;
                    float dx = dLon - deriva;
                    if (Mathf.Abs(dx) > ancho * 1.6f) continue;
                    float ruido = Fbm(dLon * 0.7f + ch.lon, dy * 0.45f - ch.lon, 4);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(dx) / (ancho * (0.7f + ruido))) * (1f - dy / 14f) * 0.75f;
                    if (a > 0f) c = Color.Lerp(c, Color.Lerp(humoColor, horizonteSol * 0.8f, 0.25f * haciaSol), a);
                }

                // Silueta cercana con ventanas encendidas y balizas rojas en las chimeneas.
                if (elev > -1f && elev < cercana[col])
                {
                    c = Color.Lerp(siluetaCercana, ColorBruma, Mathf.Clamp01(1f - (elev + 1f) / 1.4f) * 0.4f);
                    if (esCercanaVentanas[col] && elev > 0.25f && elev < cercana[col] - 0.25f)
                    {
                        int vx = col / 3, vy = fila / 3;
                        if (col % 3 != 0 && fila % 3 != 0 && Hash(vx, vy) > 0.955f)
                            c = Hash(vy, vx) > 0.5f ? new Color(1f, 0.78f, 0.42f) : new Color(0.75f, 0.9f, 1f) * 0.85f;
                    }
                }
                if (bandaChimeneas) foreach (var ch in chimeneas)
                {
                    float dLon = Mathf.DeltaAngle(ch.lon, u * 360f), dy = elev - (ch.cima + 0.12f);
                    float r = Mathf.Sqrt(dLon * dLon + dy * dy);
                    if (r < 0.22f) c = Color.Lerp(c, new Color(1f, 0.2f, 0.12f), Mathf.Clamp01((0.22f - r) / 0.1f));
                }

                // Pequeño tramado para evitar bandas en los degradados.
                float t = (Hash(col + 999, fila) - 0.5f) / 255f;
                px[fila * An + col] = new Color(c.r + t, c.g + t, c.b + t, 1f);
            }
        }

        var tex = new Texture2D(An, Al, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(RutaCielo, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(RutaCielo);
        var imp = (TextureImporter)AssetImporter.GetAtPath(RutaCielo);
        imp.mipmapEnabled = false;   // sin mipmaps no aparece una costura al cerrar la vuelta
        imp.wrapModeU = TextureWrapMode.Repeat;
        imp.wrapModeV = TextureWrapMode.Clamp;
        imp.maxTextureSize = 4096;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        C.Informe.Add("Cielo generado: " + RutaCielo);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(RutaCielo);
    }

    static void CrearCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        CrearCarpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }
}
