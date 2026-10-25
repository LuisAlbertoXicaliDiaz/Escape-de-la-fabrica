using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Busca "muros invisibles": colliders sólidos sin geometría visible que los justifique.
/// Para cada collider no-trigger compara sus bounds con los de los renderers visibles de su prefab
/// (o de su jerarquía) y lista los que sobresalen más de 0.4 m o no tienen nada visible.
///   Unity.exe -batchmode -quit -projectPath . -executeMethod DiagnosticoColisiones.Ejecutar -logFile diag.log
/// El informe se guarda en Logs/DiagnosticoColisiones.txt.
/// </summary>
public static class DiagnosticoColisiones
{
    const float Margen = 0.4f;

    public static void Ejecutar()
    {
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        int sospechosos = 0;

        foreach (var col in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!col.enabled || col.isTrigger || col is CharacterController) continue;

            GameObject raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(col.gameObject);
            if (raiz == null) raiz = col.transform.parent != null && col.GetComponent<Renderer>() == null ? col.transform.parent.gameObject : col.gameObject;

            Bounds visible = new Bounds(); bool hay = false;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer) continue;
                if (!hay) { visible = r.bounds; hay = true; } else visible.Encapsulate(r.bounds);
            }

            Bounds b = col.bounds;
            string motivo = null;
            if (!hay) motivo = "sin geometría visible";
            else
            {
                Vector3 exceso = Vector3.Max(visible.min - b.min, b.max - visible.max);
                if (exceso.x > Margen || exceso.y > Margen || exceso.z > Margen)
                    motivo = "sobresale de lo visible " + exceso.ToString("F2");
            }
            if (motivo == null) continue;

            sospechosos++;
            sb.AppendLine(Ruta(col.transform) + " [" + col.GetType().Name + "] centro=" + b.center.ToString("F1") + " tam=" + b.size.ToString("F1") + " -> " + motivo);
        }

        // Segunda pasada: colliders primitivos cuyo volumen, a la altura de R-01, está casi vacío.
        // Se crean MeshColliders temporales (capa 31) con las mallas visibles y se lanzan rayos horizontales
        // a través de cada caja: si la mayoría no encuentra geometría dentro, es un muro invisible.
        var temporales = new List<GameObject>();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var rend = mf.GetComponent<Renderer>();
            if (mf.sharedMesh == null || rend == null || !rend.enabled) continue;
            var go = new GameObject("TMP_Malla");
            go.layer = 31;
            go.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
            go.transform.localScale = mf.transform.lossyScale;
            go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            temporales.Add(go);
        }
        Physics.SyncTransforms();
        // Las mallas visibles pueden tener la cara orientada hacia dentro: los rayos deben detectar ambas caras.
        bool caraTrasera = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        sb.AppendLine("\nColliders con volumen vacío a la altura del jugador (rayos sin geometría):");
        foreach (var col in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!col.enabled || col.isTrigger || col is CharacterController || col is MeshCollider || col.gameObject.layer == 31) continue;
            Bounds b = col.bounds;
            if (b.min.y > 2.5f || b.size.x * b.size.z < 0.5f) continue;
            bool largoX = b.size.x >= b.size.z;
            int total = 0, vacios = 0;
            foreach (float y in new[] { 0.4f, 1.0f, 1.6f })
            {
                if (y < b.min.y || y > b.max.y) continue;
                float largo = largoX ? b.size.x : b.size.z;
                for (float s = 0.25f; s < largo; s += 0.5f)
                {
                    Vector3 p = largoX ? new Vector3(b.min.x + s, y, b.min.z - 1f) : new Vector3(b.min.x - 1f, y, b.min.z + s);
                    Vector3 dir = largoX ? Vector3.forward : Vector3.right;
                    float dist = (largoX ? b.size.z : b.size.x) + 2f;
                    total++;
                    bool dentro = false;
                    foreach (var h in Physics.RaycastAll(p, dir, dist, 1 << 31, QueryTriggerInteraction.Ignore))
                        if (b.Contains(h.point) || (h.point - b.ClosestPoint(h.point)).sqrMagnitude < 0.04f) { dentro = true; break; }
                    if (!dentro) vacios++;
                }
            }
            if (total == 0 || vacios < total * 0.5f) continue;
            sospechosos++;
            sb.AppendLine(Ruta(col.transform) + " [" + col.GetType().Name + "] centro=" + b.center.ToString("F1") + " tam=" + b.size.ToString("F1") +
                          " -> " + (100 * vacios / total) + "% vacío");
        }
        Physics.queriesHitBackfaces = caraTrasera;
        foreach (var go in temporales) Object.DestroyImmediate(go);

        string ruta = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "DiagnosticoColisiones.txt");
        File.WriteAllText(ruta, "Colliders sospechosos: " + sospechosos + "\n" + sb);
        Debug.Log("[DIAGNOSTICO] " + sospechosos + " colliders sospechosos. Informe: " + ruta);
    }

    static string Ruta(Transform t)
    {
        var partes = new List<string>();
        for (; t != null; t = t.parent) partes.Insert(0, t.name);
        return string.Join("/", partes);
    }
}
