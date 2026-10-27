using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Estilos (skins) de R-01 y corrección del visor (parte del constructor).
/// El paquete RobotSphere solo incluye una textura (body_diff.png), así que los estilos se generan
/// recoloreando esa textura: el blanco del casco pasa al color base y el naranja de "RS1" al color de acento,
/// conservando el desgaste. Los assets originales del paquete no se modifican.
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    const string CarpetaRobot = "Assets/Escape_Fabrica_Generado/Robot";
    const string RutaModeloRobot = "Assets/RobotSphere/Assets/Models/";

    static readonly (string nombre, string id, Color baseCasco, Color acento, Color ojos, string descripcion)[] EstilosRobot =
    {
        ("Industrial original", "Original", Color.white, new Color(1f, 0.4f, 0f), new Color(0f, 1f, 0.87f),
            "El acabado de fábrica: casco blanco y franjas naranjas."),
        ("Cian tecnológico", "Cian", new Color(0.16f, 0.2f, 0.25f), new Color(0.2f, 0.85f, 1f), new Color(0.3f, 0.9f, 1f),
            "Grafito con detalles y ojos cian."),
        ("Rojo de combate", "Rojo", new Color(0.62f, 0.08f, 0.07f), new Color(0.92f, 0.92f, 0.9f), new Color(1f, 0.85f, 0.75f),
            "Rojo intenso con franjas blancas."),
        ("Naranja de seguridad", "Naranja", new Color(1f, 0.5f, 0.08f), new Color(0.08f, 0.08f, 0.09f), new Color(1f, 0.75f, 0.2f),
            "Naranja de alta visibilidad y negro."),
        ("Blanco de laboratorio", "Laboratorio", new Color(0.93f, 0.95f, 0.97f), new Color(0.25f, 0.55f, 0.95f), new Color(0.45f, 0.75f, 1f),
            "Blanco limpio con acentos azules."),
        ("Negro táctico", "Tactico", new Color(0.09f, 0.09f, 0.1f), new Color(0.45f, 0.48f, 0.5f), new Color(1f, 0.25f, 0.2f),
            "Negro mate, gris acero y ojos rojos."),
        ("Verde energético", "Verde", new Color(0.18f, 0.3f, 0.16f), new Color(0.55f, 1f, 0.25f), new Color(0.55f, 1f, 0.3f),
            "Verde oliva con energía lima."),
        ("Violeta futurista", "Violeta", new Color(0.3f, 0.14f, 0.5f), new Color(1f, 0.35f, 0.85f), new Color(0.95f, 0.45f, 1f),
            "Violeta profundo con neón magenta."),
        ("Dorado especial", "Dorado", new Color(0.85f, 0.66f, 0.2f), new Color(0.12f, 0.1f, 0.08f), new Color(1f, 0.9f, 0.55f),
            "Edición especial en oro y negro."),
    };

    /// <summary>Añade AparienciaRobot al modelo de R-01 con todos los estilos y el visor corregido.</summary>
    static AparienciaRobot ConfigurarAparienciaRobot(GameObject modelo)
    {
        var matCuerpo = AssetDatabase.LoadAssetAtPath<Material>(RutaModeloRobot + "Materials/body_diff.mat");
        var matOjo = AssetDatabase.LoadAssetAtPath<Material>(RutaModeloRobot + "Materials/eye_matAi.mat");
        var matVisor = AssetDatabase.LoadAssetAtPath<Material>(RutaModeloRobot + "Materials/visor_matAi.mat");
        if (matCuerpo == null || matOjo == null || matVisor == null) throw new System.Exception("Faltan materiales de RobotSphere");
        CrearCarpeta(CarpetaRobot);

        // Cristal del visor: copia del material transparente del paquete, pero oscuro y con alfa real.
        var cristal = MaterialCopia(matVisor, "Robot_Visor_Cristal");
        cristal.SetColor("_BaseColor", new Color(0.02f, 0.1f, 0.12f, 0.45f));
        cristal.SetColor("_Color", new Color(0.02f, 0.1f, 0.12f, 0.45f));
        cristal.SetFloat("_Smoothness", 0.95f);
        cristal.SetFloat("_Metallic", 0f);

        var lista = new List<(string, Material, Material)>();
        foreach (var e in EstilosRobot)
        {
            string id = e.id;
            Material cuerpo = matCuerpo;
            if (id != "Original")
            {
                cuerpo = MaterialCopia(matCuerpo, "Robot_Cuerpo_" + id);
                var tex = TexturaEstilo(id, e.baseCasco, e.acento);
                cuerpo.SetTexture("_BaseMap", tex);
                cuerpo.SetTexture("_MainTex", tex);
            }
            var ojos = MaterialCopia(matOjo, "Robot_Ojos_" + id);
            ojos.SetColor("_BaseColor", e.ojos);
            ojos.SetColor("_Color", e.ojos);
            ojos.SetColor("_EmissionColor", e.ojos * 6f);
            ojos.EnableKeyword("_EMISSION");
            lista.Add((e.nombre, cuerpo, ojos));
        }

        var rendCuerpo = new List<Object>();
        var rendOjos = new List<Object>();
        var rendVisor = new List<Object>();
        // También reconoce piezas ya configuradas antes (materiales generados), para poder repetirlo sobre la misma escena.
        foreach (var r in modelo.GetComponentsInChildren<Renderer>(true))
        {
            var m = r.sharedMaterial;
            if (m == null) continue;
            if (m == matCuerpo || m.name.StartsWith("Robot_Cuerpo_")) rendCuerpo.Add(r);
            else if (r.name == "body" && r.GetComponentInParent<Animator>() != null)
            {
                // En el jugador de SampleScene la esfera "body" quedó con un material de cartel del paquete industrial:
                // vuelve al casco del robot para que también tome los estilos.
                C.Informe.Add("R-01: la pieza 'body' tenía el material " + m.name + "; se le asigna el casco del robot.");
                r.sharedMaterial = matCuerpo;
                rendCuerpo.Add(r);
            }
            else if (m == matOjo || m.name.StartsWith("Robot_Ojos_")) rendOjos.Add(r);
            else if (m == matVisor || m == cristal) rendVisor.Add(r);
        }

        var ap = modelo.GetComponent<AparienciaRobot>();
        if (ap == null) ap = modelo.AddComponent<AparienciaRobot>();
        var so = new SerializedObject(ap);
        var arr = so.FindProperty("estilos");
        arr.arraySize = lista.Count;
        for (int i = 0; i < lista.Count; i++)
        {
            var el = arr.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("nombre").stringValue = lista[i].Item1;
            el.FindPropertyRelative("cuerpo").objectReferenceValue = lista[i].Item2;
            el.FindPropertyRelative("ojos").objectReferenceValue = lista[i].Item3;
            el.FindPropertyRelative("descripcion").stringValue = EstilosRobot[i].descripcion;
            el.FindPropertyRelative("colorBase").colorValue = EstilosRobot[i].baseCasco;
            el.FindPropertyRelative("colorAcento").colorValue = EstilosRobot[i].acento;
            el.FindPropertyRelative("colorOjos").colorValue = EstilosRobot[i].ojos;
        }
        so.FindProperty("cristalVisor").objectReferenceValue = cristal;
        so.ApplyModifiedPropertiesWithoutUndo();
        Set(ap, "rendCuerpo", rendCuerpo.ToArray());
        Set(ap, "rendOjos", rendOjos.ToArray());
        Set(ap, "rendVisor", rendVisor.ToArray());

        // En el editor (sin Play) se ve ya con el visor corregido y el estilo original.
        foreach (Renderer r in rendVisor) r.sharedMaterial = cristal;
        foreach (Renderer r in rendOjos) r.sharedMaterial = lista[0].Item3;
        C.Informe.Add("R-01: " + lista.Count + " estilos, " + rendCuerpo.Count + " piezas de casco, " + rendOjos.Count + " ojos, " + rendVisor.Count + " visor.");
        return ap;
    }

    static Material MaterialCopia(Material origen, string nombre)
    {
        string ruta = CarpetaRobot + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(origen);
            AssetDatabase.CreateAsset(m, ruta);
        }
        else m.CopyPropertiesFromMaterial(origen);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Recolorea body_diff.png: blancos/grises claros -> color base, naranja -> acento.</summary>
    static Texture2D TexturaEstilo(string id, Color baseCasco, Color acento)
    {
        string ruta = CarpetaRobot + "/Robot_" + id + ".png";
        var existente = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        if (existente != null) return existente;

        var origen = new Texture2D(2, 2);
        origen.LoadImage(File.ReadAllBytes(RutaModeloRobot + "Texture/body_diff.png"));
        var px = origen.GetPixels32();
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            float sat = max > 0.001f ? (max - min) / max : 0f;
            Color salida = c;
            if (c.r > 0.5f && c.g > 0.15f && c.g < 0.65f && c.b < 0.3f && sat > 0.55f)
                salida = acento * (0.55f + 0.45f * c.r);                // naranja de las letras y franjas
            else if (sat < 0.12f && max > 0.45f)
                salida = baseCasco * Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(0.45f, 0.96f, max)); // casco con su desgaste
            salida.a = c.a;
            px[i] = salida;
        }
        var tex = new Texture2D(origen.width, origen.height, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(origen);
        AssetDatabase.ImportAsset(ruta);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }
}
