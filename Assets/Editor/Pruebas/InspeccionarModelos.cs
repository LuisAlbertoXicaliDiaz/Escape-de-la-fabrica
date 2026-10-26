using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Diagnóstico de los modelos de terceros (Assets/Terceros): animaciones, materiales, jerarquía y tamaño,
/// más una vista previa renderizada de cada uno en Logs/ModelosTerceros.
///   Unity.exe -batchmode -quit -projectPath . -executeMethod InspeccionarModelos.Ejecutar
/// </summary>
public static class InspeccionarModelos
{
    public static void Ejecutar()
    {
        string salida = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "ModelosTerceros");
        Directory.CreateDirectory(salida);
        var informe = new StringBuilder();
        ConstructorFabricaAmpliada.PrepararModelosEnemigos();
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.35f, 0.37f, 0.4f);
        var rt = new RenderTexture(900, 600, 24) { hideFlags = HideFlags.DontSave };
        cam.targetTexture = rt;

        foreach (string ruta in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Terceros" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            informe.AppendLine("== " + ruta);
            var clips = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            informe.AppendLine("Animaciones: " + string.Join(", ", clips.Select(c => c.name + " (" + c.length.ToString("F2") + " s)")));
            var go = (GameObject)Object.Instantiate(modelo);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m1 = new Mesh(); smr.BakeMesh(m1, true);
                var m2 = new Mesh(); smr.BakeMesh(m2, false);
                informe.AppendLine("  " + smr.name + " lossyScale=" + smr.transform.lossyScale.ToString("F3") + " rootBone=" + (smr.rootBone ? smr.rootBone.name + " " + smr.rootBone.lossyScale.ToString("F3") : "-")
                    + " bake(true)=" + m1.bounds.size.ToString("F3") + " bake(false)=" + m2.bounds.size.ToString("F3") + " sharedMesh=" + smr.sharedMesh.bounds.size.ToString("F3")
                    + " localBounds=" + smr.localBounds.size.ToString("F3"));
            }
            ConstructorFabricaAmpliada.AjustarLimites(go);
            var mat = ruta.Contains("Trilobite") || ruta.Contains("QuadShell") ? ConstructorFabricaAmpliada.matQuaterniusGrande
                    : ruta.Contains("Quaternius") ? ConstructorFabricaAmpliada.matQuaternius : null;
            if (mat != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            // Marcador rojo en +Z para comprobar hacia dónde mira el modelo.
            var marca = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marca.transform.SetParent(go.transform, true);
            var rends = go.GetComponentsInChildren<Renderer>().Where(r => r.gameObject != marca).ToArray();
            informe.AppendLine("Renderers: " + string.Join(", ", rends.Select(r => r.name + "[" + r.GetType().Name + "] mats=" +
                string.Join("/", r.sharedMaterials.Select(m => m == null ? "null" : m.name + ":" + m.shader.name)))));
            informe.AppendLine("Huesos/hijos: " + go.GetComponentsInChildren<Transform>().Length + " · Animator: " + (go.GetComponentInChildren<Animator>() != null));
            Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
            informe.AppendLine("Tamaño: " + b.size.ToString("F2") + " centro " + b.center.ToString("F2") + " escala import " + ((ModelImporter)AssetImporter.GetAtPath(ruta)).globalScale);
            informe.AppendLine("Jerarquía: " + string.Join(" | ", go.GetComponentsInChildren<Transform>().Take(40).Select(t => t.name)));

            marca.transform.position = new Vector3(b.center.x, b.min.y, b.max.z + 0.3f);
            marca.transform.localScale = Vector3.one * 0.15f;
            float r0 = b.extents.magnitude * 2.4f;
            foreach (var (nombre, dir) in new[] { ("frente", new Vector3(0.5f, 0.35f, 1f)), ("lado", new Vector3(1f, 0.3f, -0.3f)), ("arriba", new Vector3(0f, 1f, 0.001f)) })
            {
                cam.transform.position = b.center + dir.normalized * r0;
                cam.transform.LookAt(b.center, nombre == "arriba" ? Vector3.forward : Vector3.up);
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(salida, Path.GetFileNameWithoutExtension(ruta) + "_" + nombre + ".png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            Object.DestroyImmediate(go);
        }
        // Piezas del Industrial Zone Pack aún sin usar: tamaño, centro respecto al pivote y vista previa.
        foreach (string carpeta in new[] { "Industrial_Zone_Factory_Set", "Industrial_Zone_Hangar_Concrete" })
            foreach (string ruta in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Industrial_Zone_Modular_Pack/Prefabs/" + carpeta }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ruta));
                var rends = go.GetComponentsInChildren<Renderer>();
                if (rends.Length == 0) { Object.DestroyImmediate(go); continue; }
                Bounds b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
                informe.AppendLine("PACK " + Path.GetFileNameWithoutExtension(ruta) + " tamaño " + b.size.ToString("F2") + " centro " + b.center.ToString("F2")
                                   + " min " + b.min.ToString("F2") + " colliders " + go.GetComponentsInChildren<Collider>().Length);
                cam.transform.position = b.center + new Vector3(0.6f, 0.4f, 1f).normalized * b.extents.magnitude * 2.4f;
                cam.transform.LookAt(b.center);
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(salida, "PACK_" + Path.GetFileNameWithoutExtension(ruta) + ".png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(go);
            }
        File.WriteAllText(Path.Combine(salida, "informe.txt"), informe.ToString());
        Debug.Log("[MODELOS]\n" + informe);
    }
}
