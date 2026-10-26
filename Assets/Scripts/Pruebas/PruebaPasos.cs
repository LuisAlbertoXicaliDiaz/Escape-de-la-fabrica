using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Prueba de recorrido (Play Mode): mueve el CharacterController real de R-01 a través de cada marco de puerta,
/// hueco de muro y compuerta del nivel, en los dos sentidos, y anota dónde se queda atascado y contra qué collider.
/// Solo se activa con el argumento -pruebaPasos. Abre antes todas las compuertas deslizantes.
/// El informe se guarda en Logs/PruebaPasos.txt.
/// </summary>
public class PruebaPasos : MonoBehaviour
{
    static bool iniciado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if (iniciado || Array.IndexOf(Environment.GetCommandLineArgs(), "-pruebaPasos") < 0) return;
        iniciado = true;
        var go = new GameObject("PruebaPasos");
        DontDestroyOnLoad(go);
        go.AddComponent<PruebaPasos>();
    }

    struct Paso { public string nombre; public Vector3 centro; public Vector3 normal; public float ancho; }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(1.5f);
        var jugador = FindAnyObjectByType<PlayerController>();
        var cc = jugador.GetComponent<CharacterController>();
        jugador.enabled = false; // la prueba mueve el CharacterController directamente
        foreach (var e in FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None)) e.enabled = false;
        foreach (var t in FindObjectsByType<TorretaElectrica>(FindObjectsSortMode.None)) t.enabled = false;
        foreach (var c in FindObjectsByType<CompuertaDeslizante>(FindObjectsSortMode.None)) c.Abrir();
        var salud = jugador.GetComponent<PlayerHealth>();
        yield return new WaitForSeconds(2f);

        // Pasos: marcos de puerta (con o sin nombre de hueco) y compuertas.
        var pasos = new List<Paso>();
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            bool marco = t.name.StartsWith("Factory_Old_Door_Frame") || t.name.StartsWith("Hueco_") || t.name == "Porton_Salida";
            if (!marco) continue;
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) continue;
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            bool normalX = b.size.x < b.size.z; // el marco es delgado en la dirección de paso
            pasos.Add(new Paso
            {
                nombre = Ruta(t),
                centro = new Vector3(b.center.x, b.min.y, b.center.z),
                normal = normalX ? Vector3.right : Vector3.forward,
                ancho = normalX ? b.size.z : b.size.x,
            });
        }

        var informe = new StringBuilder();
        int bloqueados = 0;
        foreach (var p in pasos)
        {
            foreach (float sentido in new[] { 1f, -1f })
            {
                Vector3 desde = p.centro - p.normal * sentido * 3f + Vector3.up * 1.1f;
                Vector3 hasta = p.centro + p.normal * sentido * 3f + Vector3.up * 1.1f;
                cc.enabled = false; jugador.transform.position = desde; cc.enabled = true;
                Physics.SyncTransforms();
                if (salud != null) salud.Curar(5);
                float t0 = Time.time, vy = 0f;
                while (Time.time - t0 < 2.5f)
                {
                    Vector3 d = hasta - jugador.transform.position; d.y = 0f;
                    if (d.magnitude < 0.3f) break;
                    vy = cc.isGrounded ? -1f : vy - 20f * Time.deltaTime;
                    cc.Move(d.normalized * 5f * Time.deltaTime + Vector3.up * vy * Time.deltaTime);
                    yield return null;
                }
                float avance = Vector3.Dot(jugador.transform.position - desde, p.normal * sentido);
                bool ok = avance > 5f;
                string linea = (ok ? "OK      " : "BLOQUEO ") + p.nombre + " sentido " + (sentido > 0 ? "+" : "-") + (p.normal == Vector3.right ? "X" : "Z")
                               + " centro " + p.centro.ToString("F1") + " avance " + avance.ToString("F1") + " m";
                if (!ok)
                {
                    bloqueados++;
                    // ¿Qué lo detiene? Cápsula del tamaño de R-01 desde donde se quedó hacia el destino.
                    Vector3 pos = jugador.transform.position;
                    Vector3 dir = (hasta - pos); dir.y = 0f;
                    float r = cc.radius;
                    Vector3 abajo = pos + cc.center + Vector3.down * (cc.height / 2f - r) + Vector3.up * 0.05f;
                    Vector3 arriba = pos + cc.center + Vector3.up * (cc.height / 2f - r);
                    foreach (var h in Physics.CapsuleCastAll(abajo, arriba, r * 0.95f, dir.normalized, dir.magnitude + 0.5f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (h.collider.transform.IsChildOf(jugador.transform)) continue;
                        linea += "\n        choca con " + Ruta(h.collider.transform) + " [" + h.collider.GetType().Name + ", bounds " + h.collider.bounds.size.ToString("F1")
                                 + " en " + h.collider.bounds.center.ToString("F1") + ", visible " + (h.collider.GetComponent<Renderer>() != null && h.collider.GetComponent<Renderer>().enabled) + "]";
                    }
                }
                informe.AppendLine(linea);
                Debug.Log("[PASOS] " + linea);
            }
        }
        informe.Insert(0, "Pasos revisados: " + pasos.Count + " (x2 sentidos), bloqueos: " + bloqueados + "\n\n");

        // ---- Barrido del suelo: donde el NavMesh deja ir en línea recta, R-01 también debe poder.
        informe.AppendLine("\n== Barrido del suelo (CharacterController radio " + cc.radius + ", alto " + cc.height + ", escalón " + cc.stepOffset + ") ==");
        var porCollider = new Dictionary<string, List<Vector3>>();
        int probados = 0;
        const float paso = 1.5f;
        for (float x = -160f; x <= 175f; x += paso)
            for (float z = -95f; z <= 225f; z += paso)
            {
                if (!UnityEngine.AI.NavMesh.SamplePosition(new Vector3(x, 0.3f, z), out var a, 1.2f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                if (new Vector2(a.position.x - x, a.position.z - z).magnitude > 0.5f) continue;
                foreach (var d in new[] { Vector3.right, Vector3.forward })
                {
                    if (!UnityEngine.AI.NavMesh.SamplePosition(a.position + d * paso, out var b, 0.6f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    if (Mathf.Abs(b.position.y - a.position.y) > 0.6f) continue;
                    if (UnityEngine.AI.NavMesh.Raycast(a.position, b.position, out _, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    probados++;
                    // Movimiento real, varias llamadas en el mismo frame.
                    cc.enabled = false; jugador.transform.position = a.position + Vector3.up * (cc.height / 2f - cc.center.y + 0.05f); cc.enabled = true;
                    Vector3 objetivo = b.position;
                    for (int i = 0; i < 20; i++)
                    {
                        Vector3 falta = objetivo - jugador.transform.position; falta.y = 0f;
                        if (falta.magnitude < 0.1f) break;
                        cc.Move(Vector3.ClampMagnitude(falta, 0.15f) + Vector3.down * 0.05f);
                    }
                    Vector3 resto = objetivo - jugador.transform.position; resto.y = 0f;
                    if (resto.magnitude < 0.5f) continue;
                    // Bloqueo: ¿contra qué?
                    Vector3 pos = jugador.transform.position;
                    float r = cc.radius;
                    Vector3 p1 = pos + cc.center + Vector3.down * (cc.height / 2f - r) + Vector3.up * 0.05f;
                    Vector3 p2 = pos + cc.center + Vector3.up * (cc.height / 2f - r);
                    string quien = "(nada: escalón o pendiente)";
                    foreach (var h in Physics.CapsuleCastAll(p1, p2, r * 0.95f, resto.normalized, resto.magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (h.collider.transform.IsChildOf(jugador.transform)) continue;
                        quien = Ruta(h.collider.transform) + " [" + h.collider.GetType().Name + "]";
                        break;
                    }
                    if (!porCollider.TryGetValue(quien, out var lista)) porCollider[quien] = lista = new List<Vector3>();
                    lista.Add(a.position);
                }
            }
        informe.AppendLine("Tramos probados: " + probados + ", colliders que bloquean donde el NavMesh deja pasar: " + porCollider.Count);
        var orden = new List<KeyValuePair<string, List<Vector3>>>(porCollider);
        orden.Sort((p1, p2) => p2.Value.Count.CompareTo(p1.Value.Count));
        foreach (var kv in orden)
        {
            Bounds zona = new Bounds(kv.Value[0], Vector3.zero);
            foreach (var v in kv.Value) zona.Encapsulate(v);
            informe.AppendLine(kv.Value.Count.ToString().PadLeft(4) + " tramos  " + kv.Key + "  zona " + zona.min.ToString("F0") + " - " + zona.max.ToString("F0"));
            if (kv.Key.Contains("escalón") || kv.Key.Contains("Muros") || kv.Key.Contains("Hueco"))
                foreach (var v in kv.Value) informe.AppendLine("           en " + v.ToString("F1"));
        }
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "..", "Logs", "PruebaPasos.txt"), informe.ToString());
        Debug.Log("[PASOS] RESULTADO pasos=" + pasos.Count + " bloqueos=" + bloqueados);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#endif
    }

    static string Ruta(Transform t)
    {
        string s = t.name;
        for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
        return s;
    }
}
