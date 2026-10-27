using System.IO;
using UnityEditor;
using UnityEngine;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Modelos de terceros para los enemigos (parte del constructor). Ver Documentacion/Assets_Enemigos.md.
///   - Dron:      Quaternius "Sci-Fi Essentials Kit" (CC0) — Enemy_EyeDrone, animado.
///   - Centinela: Quaternius "Sci-Fi Essentials Kit" (CC0) — Enemy_Trilobite, bípedo animado.
///   - Torreta:   Kenney "Space Kit" (CC0) — turret_double, estático, con materiales del proyecto.
/// Configura la importación (animaciones Legacy, mapas normales) y crea materiales URP a partir de los mapas
/// PBR del kit. El ORM (oclusión, rugosidad, metal) se convierte a los mapas que espera URP/Lit.
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    const string RutaQuaternius = "Assets/Terceros/Quaternius_SciFiEssentials/";
    const string RutaKenney = "Assets/Terceros/Kenney_SpaceKit/";
    const string CarpetaEnemigos = "Assets/Escape_Fabrica_Generado/Enemigos";
    internal const string ModeloDron = RutaQuaternius + "Modelos/Enemy_EyeDrone.fbx";
    internal const string ModeloCentinela = RutaQuaternius + "Modelos/Enemy_Trilobite.fbx";
    internal const string ModeloTorreta = RutaKenney + "Modelos/turret_double.fbx";

    internal static Material matQuaternius, matQuaterniusGrande, matPropsQ1, matPropsQ2;

    internal static void PrepararModelosEnemigos()
    {
        CrearCarpeta(CarpetaEnemigos);
        foreach (var ruta in new[] { RutaQuaternius + "Modelos/Prop_KeyCard.fbx", RutaQuaternius + "Modelos/Prop_HealthPack_Tube.fbx" })
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(ruta);
            if (imp != null && imp.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.importAnimation = false;
                imp.SaveAndReimport();
            }
        }
        foreach (var ruta in new[] { ModeloDron, ModeloCentinela, RutaQuaternius + "Modelos/Enemy_QuadShell.fbx" })
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(ruta);
            if (imp == null) throw new System.Exception("Falta el modelo " + ruta + " (ver Documentacion/Assets_Enemigos.md)");
            if (imp.animationType != ModelImporterAnimationType.Legacy || imp.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                imp.animationType = ModelImporterAnimationType.Legacy; // un componente Animation sencillo, sin Animator
                imp.importAnimation = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None; // los materiales los pone el constructor
                imp.SaveAndReimport();
            }
        }
        matQuaternius = MaterialQuaternius("T_Enemies", "Enemigo_Quaternius");
        matQuaterniusGrande = MaterialQuaternius("T_Enemies_Large", "Enemigo_Quaternius_Grande");
        // Objetos de misión (tarjeta y baterías): mismo kit, otras texturas.
        matPropsQ1 = MaterialQuaternius("T_Props_Batch1", "Objeto_Quaternius_1");
        matPropsQ2 = MaterialQuaternius("T_Props_Batch2", "Objeto_Quaternius_2");
    }

    static Material MaterialQuaternius(string prefijo, string nombre)
    {
        string tex = RutaQuaternius + "Texturas/" + prefijo;
        var normal = (TextureImporter)AssetImporter.GetAtPath(tex + "_Normal.png");
        if (normal.textureType != TextureImporterType.NormalMap) { normal.textureType = TextureImporterType.NormalMap; normal.SaveAndReimport(); }
        var orm = (TextureImporter)AssetImporter.GetAtPath(tex + "_ORM.png");
        if (orm.sRGBTexture) { orm.sRGBTexture = false; orm.SaveAndReimport(); }

        // ORM -> MetallicSmoothness (R = metal, A = 1 - rugosidad) y Occlusion (G = oclusión).
        string rutaMetal = CarpetaEnemigos + "/" + prefijo + "_MetalSuavidad.png";
        string rutaAO = CarpetaEnemigos + "/" + prefijo + "_Oclusion.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(rutaMetal) == null)
        {
            var origen = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            origen.LoadImage(File.ReadAllBytes(tex + "_ORM.png"));
            var px = origen.GetPixels32();
            var metal = new Color32[px.Length];
            var ao = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                metal[i] = new Color32(px[i].b, px[i].b, px[i].b, (byte)(255 - px[i].g));
                ao[i] = new Color32(px[i].r, px[i].r, px[i].r, 255);
            }
            Guardar(rutaMetal, metal, origen.width, origen.height);
            Guardar(rutaAO, ao, origen.width, origen.height);
            Object.DestroyImmediate(origen);
        }

        string ruta = CarpetaEnemigos + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "_BaseColor.png"));
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "_Normal.png"));
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(rutaMetal));
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Smoothness", 1f);
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(rutaAO));
        m.EnableKeyword("_OCCLUSIONMAP");
        // El mapa emisivo del kit es magenta: se pasa a gris para que el color lo decida el estado del enemigo.
        string rutaEmision = CarpetaEnemigos + "/" + prefijo + "_EmisionGris.png";
        bool conEmision = File.Exists(tex + "_Emissive.png");
        if (conEmision && AssetDatabase.LoadAssetAtPath<Texture2D>(rutaEmision) == null)
        {
            var origen = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            origen.LoadImage(File.ReadAllBytes(tex + "_Emissive.png"));
            var px = origen.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b));
                px[i] = new Color32(v, v, v, 255);
            }
            Guardar(rutaEmision, px, origen.width, origen.height);
            Object.DestroyImmediate(origen);
        }
        if (conEmision)
        {
            m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(rutaEmision));
            m.SetColor("_EmissionColor", PintorEmisivo.Cian * 2.5f);
            m.EnableKeyword("_EMISSION");
        }
        else
        {
            m.SetTexture("_EmissionMap", null);
            m.SetColor("_EmissionColor", Color.black);
            m.DisableKeyword("_EMISSION");
        }
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Guardar(string ruta, Color32[] px, int ancho, int alto)
    {
        var t = new Texture2D(ancho, alto, TextureFormat.RGBA32, false, true);
        t.SetPixels32(px); t.Apply();
        File.WriteAllBytes(ruta, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.sRGBTexture = false;
        imp.SaveAndReimport();
    }

    /// <summary>Instancia un modelo de terceros como hijo, con un material para todas sus mallas.</summary>
    static GameObject InstanciarModelo(string ruta, Transform padre, string nombre, Vector3 local, float yaw, float escala, Material mat)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (prefab == null) throw new System.Exception("Modelo no encontrado: " + ruta);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        go.name = nombre;
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        go.transform.localScale = Vector3.one * escala;
        if (mat != null)
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        AjustarLimites(go);
        SinColliders(go);
        return go;
    }

    /// <summary>
    /// Con la importación Legacy los límites de las mallas con huesos salen 100 veces más grandes (unidades del FBX),
    /// lo que estropea el recorte por cámara y las sombras: se recalculan a partir de la pose actual.
    /// </summary>
    internal static void AjustarLimites(GameObject go)
    {
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var horneada = new Mesh();
            smr.BakeMesh(horneada, true);
            var b = horneada.bounds;
            b.Expand(b.size.magnitude * 0.25f); // margen para las animaciones
            smr.localBounds = b;
            // Con pocos enemigos en escena es asumible recalcular los límites cada frame (recorte exacto).
            smr.updateWhenOffscreen = true;
            Object.DestroyImmediate(horneada);
        }
    }
}
