using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Mide Nivel_FabricaAmpliada para comparar versiones con cifras verificables:
/// área caminable del NavMesh, caja que ocupan los muros, distancia del recorrido principal,
/// y número de objetos, luces y enemigos.
///   Unity.exe -batchmode -quit -nographics -projectPath . -executeMethod MedirNivel.Ejecutar -logFile medir.log
/// Resultado en Logs/MedidasNivel.txt.
/// </summary>
public static class MedirNivel
{
    // Puntos del recorrido principal (inicio, tarjeta, nodo A, nodos B y C, interruptor, palanca, portón del muelle).
    static readonly Vector3[] RecorridoBase =
    {
        new Vector3(0, 0, 6), new Vector3(-12, 0, 35), new Vector3(-44, 0, 53), new Vector3(-51, 0, 62),
        new Vector3(-21, 0, 72), new Vector3(-29, 0, 86), new Vector3(-42, 2, 93), new Vector3(-21, 0, 72),
        new Vector3(-20, 0, 65), new Vector3(12, 0, 55), new Vector3(26, 0, 58), new Vector3(38, 0, 44),
        new Vector3(46, 0, 62), new Vector3(-11, 0, 58), new Vector3(0, 0, 67), new Vector3(0, 0, 84),
        new Vector3(40, 1, 89), new Vector3(20, 0, 104), new Vector3(20, 0, 131),
    };

    public static void Ejecutar()
    {
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
        var sb = new StringBuilder();

        var muros = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(t => t.name.StartsWith("Factory_Old_Wall") || t.name.StartsWith("Factory_Old_Door_Frame") || t.name.StartsWith("Hueco_"))
            .Select(t => t.position).ToList();
        Vector3 min = muros.Aggregate(Vector3.Min), max = muros.Aggregate(Vector3.Max);
        sb.AppendLine($"Muros y marcos: {muros.Count}; caja x [{min.x:F0}, {max.x:F0}] z [{min.z:F0}, {max.z:F0}] = {(max.x - min.x):F0} x {(max.z - min.z):F0} m");

        // Área del NavMesh dentro de la caja de muros, por debajo de 5.5 m (sin tejados ni el suelo exterior del horizonte).
        var tri = NavMesh.CalculateTriangulation();
        float areaInterior = 0f;
        for (int i = 0; i < tri.indices.Length; i += 3)
        {
            Vector3 a = tri.vertices[tri.indices[i]], b = tri.vertices[tri.indices[i + 1]], c = tri.vertices[tri.indices[i + 2]];
            Vector3 g = (a + b + c) / 3f;
            if (g.y < 5.5f && g.x > min.x && g.x < max.x && g.z > min.z && g.z < max.z)
                areaInterior += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
        }
        sb.AppendLine($"Área caminable (NavMesh) dentro de la caja de muros: {areaInterior:F0} m²");

        float recorrido = 0f;
        var puntos = RecorridoBase.ToList();
        var exit = GameObject.Find("Exit");
        if (exit != null) puntos.Add(exit.transform.position);
        for (int i = 1; i < puntos.Count; i++) recorrido += Vector3.Distance(puntos[i - 1], puntos[i]);
        sb.AppendLine($"Recorrido principal (línea recta entre objetivos, mínimo): {recorrido:F0} m; a 5 m/s sin desvíos ni esperas: {recorrido / 5f / 60f:F1} min");
        if (exit != null) sb.AppendLine($"Salida en {exit.transform.position}");

        sb.AppendLine($"Objetos en escena: {Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length}");
        sb.AppendLine($"Renderers: {Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}; colliders: {Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length}");
        // Materiales rosas: material vacío o shader de error / no compatible con URP.
        int rosas = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m == null || m.shader == null || m.shader.name.Contains("InternalError") || !m.shader.isSupported)
                { rosas++; sb.AppendLine("  Material problemático en " + r.name + ": " + (m == null ? "vacío" : m.shader.name)); }
        sb.AppendLine($"Materiales rosas o vacíos: {rosas}");
        var luces = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        sb.AppendLine($"Luces: {luces.Length} (con sombras: {luces.Count(l => l.shadows != LightShadows.None)})");
        sb.AppendLine($"Enemigos patrulla: {Object.FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None).Length}; torretas: {Object.FindObjectsByType<TorretaElectrica>(FindObjectsSortMode.None).Length}");
        sb.AppendLine($"Checkpoints: {Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length}; recogibles: {Object.FindObjectsByType<Recogible>(FindObjectsSortMode.None).Length}; paneles: {Object.FindObjectsByType<PanelInteractivo>(FindObjectsSortMode.None).Length}");
        sb.AppendLine($"Zonas raíz: {string.Join(", ", GameObject.Find("Nivel_FabricaAmpliada").transform.Cast<Transform>().Select(t => t.name))}");

        string ruta = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "MedidasNivel.txt");
        File.WriteAllText(ruta, sb.ToString());
        Debug.Log("[MEDIDAS]\n" + sb);
    }
}
