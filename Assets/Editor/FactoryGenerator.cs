using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Generador de escenario para "Escape de la Fábrica".
/// Archivo: Assets/Editor/FactoryGenerator.cs
/// Menú: Escape de la Fabrica > Generador
///
/// Construye una nave industrial lineal en cuatro zonas (Mantenimiento, Línea de producción,
/// Acceso eléctrico y Salida) usando los prefabs de Assets/Industrial_Zone_Modular_Pack.
///
/// Principios de diseño:
///  - No se inventa ningún nombre de prefab ni dimensión: los prefabs se buscan por palabras clave en
///    su nombre, se instancian en un entorno aislado y se MIDEN (bounds, pivote, orientación).
///  - Las paredes solo se aceptan si su geometría es una lámina plana; los arcos solo si su luz y su
///    profundidad son coherentes. Si algo no encaja se usa una alternativa modular con primitivas.
///  - Todo lo generado cuelga de "Factory_Generated". Los objetos de juego que ya existen en la escena
///    (Player, Puerta, Interruptor, Exit) NO se duplican: se reposicionan y se configuran.
///  - Todo se registra en un único paso de Undo (Ctrl+Z deshace la generación completa).
/// </summary>
public class FactoryGenerator : EditorWindow
{
    // =====================================================================
    // Constantes
    // =====================================================================

    private const string RaizNombre = "Factory_Generated";
    private const string UndoNombre = "Generar fábrica";
    private const string PrefijoRegistro = "Registro_RendererOculto_";
    private const string CarpetaMateriales = "Assets/Escape_Fabrica_Generado/Materiales";
    private const int MaxCandidatosPorRol = 25;

    private static readonly string[] CarpetasConocidas =
    {
        "Industrial_Zone_Hangar_Rounded",
        "Industrial_Zone_Props",
        "Industrial_Zone_Factory_Set",
        "Industrial_Zone_Tiles_And_Walls",
        "Industrial_Zone_Factory_Old_Set",
        "Industrial_Zone_Hangar_Concrete",
        "Industrial_Zone_Canal",
        "Industrial_Zone_Construction_Set",
        "Industrial_Zone_Hangar_Wooden"
    };

    private static readonly string[] NombresZona = { "Mantenimiento", "Produccion", "Acceso_Electrico", "Salida" };

    // Longitud aproximada deseada de cada zona en metros (se redondea a módulos de pared enteros).
    private static readonly float[] LongitudObjetivo = { 16f, 24f, 16f, 10f };

    // =====================================================================
    // Parámetros editables en la ventana
    // =====================================================================

    [SerializeField] private string carpetaPack = "Assets/Industrial_Zone_Modular_Pack";
    [SerializeField] private float anchoNaveManual = 12f;
    [SerializeField] private float alturaParedManual = 6f;
    [SerializeField] private float grosorParedManual = 0.5f;
    [SerializeField] private float anchoPasoMamparas = 4f;
    [SerializeField] private float alturaMamparas = 2.4f;
    [SerializeField] private bool ocultarSueloExistente = true;
    [SerializeField] private bool ajustarSalida = true;
    [SerializeField] private Vector2 scroll;
    [SerializeField] private string informe = "Pulsa 'Validar prefabs' para ver qué recursos se encontraron.";

    // =====================================================================
    // Datos internos
    // =====================================================================

    private class InfoPrefab
    {
        public string ruta;
        public string nombre;
        public GameObject prefab;
        public Bounds bounds;          // en el espacio de la raíz, con la raíz en posición 0 y rotación identidad
        public bool legible;           // si se pudo leer la malla para comprobar planitud
        public bool plano;
        public bool tieneColliders;
        public string rechazo;         // null = medido correctamente

        public Vector3 Tamano { get { return bounds.size; } }
        public float Largo { get { return Mathf.Max(bounds.size.x, bounds.size.z); } }
        public float Ancho { get { return Mathf.Min(bounds.size.x, bounds.size.z); } }
        public bool LargoEnX { get { return bounds.size.x >= bounds.size.z; } }
    }

    private class Biblioteca
    {
        public bool packEncontrado;
        public string carpetaBusqueda = "";
        public int totalPrefabs;
        public List<KeyValuePair<string, int>> porCarpeta = new List<KeyValuePair<string, int>>();
        public List<InfoPrefab> paredes = new List<InfoPrefab>();
        public List<InfoPrefab> arcos = new List<InfoPrefab>();
        public List<InfoPrefab> obstaculos = new List<InfoPrefab>();
        public List<InfoPrefab> maquinas = new List<InfoPrefab>();
        public List<InfoPrefab> tuberias = new List<InfoPrefab>();
        public List<string> rechazados = new List<string>();
        public InfoPrefab pared;
        public InfoPrefab arco;
    }

    private Dictionary<string, InfoPrefab> cacheMedidas = new Dictionary<string, InfoPrefab>();
    private Dictionary<string, Material> cacheMateriales = new Dictionary<string, Material>();
    private Shader shaderCache;

    // Grupos de la jerarquía generada.
    private Transform gSuelo, gParedes, gEstructura, gObstaculos, gDecoracion, gInteracciones, gRegistro;

    // Medidas de la nave actual.
    private float fModulo, fGrosor, fAltoPared, fAncho;
    private float[] fZ = new float[5];

    // Materiales de las piezas hechas con primitivas.
    private Material[] matSuelos = new Material[4];
    private Material matPared, matEstructura, matMarco, matObstaculo, matSalida, matAparicion, matPuerta;

    // =====================================================================
    // Ventana
    // =====================================================================

    [MenuItem("Escape de la Fabrica/Generador")]
    private static void AbrirVentana()
    {
        FactoryGenerator ventana = GetWindow<FactoryGenerator>("Generador de fábrica");
        ventana.minSize = new Vector2(460f, 600f);
        ventana.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Escape de la Fábrica · Generador de escenario", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Genera una nave lineal de cuatro zonas: Mantenimiento → Línea de producción → Acceso eléctrico → Salida.\n" +
            "Todo cuelga de '" + RaizNombre + "'. Ctrl+Z deshace la generación completa.",
            MessageType.Info);

        EditorGUILayout.LabelField("Recursos", EditorStyles.boldLabel);
        carpetaPack = EditorGUILayout.TextField("Carpeta del pack", carpetaPack);

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Medidas de respaldo (solo si no hay prefabs válidos)", EditorStyles.boldLabel);
        anchoNaveManual = Mathf.Max(6f, EditorGUILayout.FloatField("Ancho de la nave (m)", anchoNaveManual));
        alturaParedManual = Mathf.Max(3f, EditorGUILayout.FloatField("Altura de paredes (m)", alturaParedManual));
        grosorParedManual = Mathf.Max(0.2f, EditorGUILayout.FloatField("Grosor de paredes (m)", grosorParedManual));

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Zonas y escena", EditorStyles.boldLabel);
        anchoPasoMamparas = Mathf.Max(2f, EditorGUILayout.FloatField("Ancho de pasos entre zonas (m)", anchoPasoMamparas));
        alturaMamparas = Mathf.Max(1.5f, EditorGUILayout.FloatField("Altura de mamparas (m)", alturaMamparas));
        ocultarSueloExistente = EditorGUILayout.ToggleLeft("Ocultar el Renderer de los objetos 'Ground*' existentes", ocultarSueloExistente);
        ajustarSalida = EditorGUILayout.ToggleLeft("Ajustar posición y escala del objeto 'Exit' a la zona final", ajustarSalida);

        EditorGUILayout.Space(8f);

        EditorGUI.BeginDisabledGroup(EditorApplication.isPlayingOrWillChangePlaymode);

        if (GUILayout.Button("Validar prefabs", GUILayout.Height(30f)))
        {
            ValidarPrefabs();
        }

        Color colorPrevio = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.55f, 0.9f, 0.6f);
        if (GUILayout.Button("Generar fábrica completa", GUILayout.Height(36f)))
        {
            GenerarFabrica();
        }
        GUI.backgroundColor = new Color(1f, 0.65f, 0.6f);
        if (GUILayout.Button("Eliminar fábrica generada", GUILayout.Height(30f)))
        {
            EliminarFabrica();
        }
        GUI.backgroundColor = colorPrevio;

        EditorGUI.EndDisabledGroup();

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Informe", EditorStyles.boldLabel);

        GUIStyle estilo = new GUIStyle(EditorStyles.textArea);
        estilo.wordWrap = true;
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.TextArea(informe, estilo, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    // =====================================================================
    // Botón: Validar prefabs
    // =====================================================================

    private void ValidarPrefabs()
    {
        try
        {
            Biblioteca bib = Descubrir();
            informe = ConstruirInforme(bib);
            Debug.Log(informe);
        }
        catch (Exception e)
        {
            informe = "Error al validar: " + e.Message;
            Debug.LogException(e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        Repaint();
    }

    // =====================================================================
    // Botón: Eliminar fábrica generada
    // =====================================================================

    private void EliminarFabrica()
    {
        Scene escena = SceneManager.GetActiveScene();
        GameObject raiz = BuscarRaiz(escena);
        if (raiz == null)
        {
            informe = "No hay ninguna '" + RaizNombre + "' en la escena activa. No se eliminó nada.";
            Repaint();
            return;
        }

        if (!EditorUtility.DisplayDialog(
                "Eliminar fábrica generada",
                "Se eliminará '" + RaizNombre + "' y todo lo que contiene.\n\n" +
                "No se tocan Player, Camera, Ground ni tus scripts. Los objetos Puerta, Interruptor y Exit " +
                "que ya existían conservan su nueva posición (usa Ctrl+Z justo tras generar para volver atrás).",
                "Eliminar", "Cancelar"))
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Eliminar fábrica generada");
        int grupo = Undo.GetCurrentGroup();

        EliminarRaiz(raiz);

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(escena);

        informe = "Fábrica generada eliminada.";
        Repaint();
    }

    private void EliminarRaiz(GameObject raiz)
    {
        // Antes de borrar, se reactivan los Renderers de suelo que el generador había ocultado.
        List<string> nombresSuelo = new List<string>();
        foreach (Transform hijo in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (hijo.name.StartsWith(PrefijoRegistro, StringComparison.Ordinal))
            {
                nombresSuelo.Add(hijo.name.Substring(PrefijoRegistro.Length));
            }
        }

        foreach (string nombre in nombresSuelo)
        {
            GameObject objetivo = BuscarPorNombre(nombre, raiz.transform);
            if (objetivo == null) continue;

            MeshRenderer mr = objetivo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Undo.RecordObject(mr, "Restaurar suelo existente");
                mr.enabled = true;
            }
        }

        Undo.DestroyObjectImmediate(raiz);
    }

    // =====================================================================
    // Botón: Generar fábrica completa
    // =====================================================================

    private void GenerarFabrica()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Generador", "Sal del modo Play antes de generar la fábrica.", "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        if (!escena.IsValid() || !escena.isLoaded)
        {
            EditorUtility.DisplayDialog("Generador", "No hay una escena activa cargada.", "Aceptar");
            return;
        }

        GameObject existente = BuscarRaiz(escena);
        if (existente != null)
        {
            bool reemplazar = EditorUtility.DisplayDialog(
                "Reemplazar fábrica",
                "Ya existe '" + RaizNombre + "'. Se eliminará por completo (incluido cualquier objeto que hayas " +
                "añadido dentro) y se generará de nuevo.\n\n¿Continuar?",
                "Reemplazar", "Cancelar");
            if (!reemplazar) return;
        }

        StringBuilder log = new StringBuilder();

        try
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(UndoNombre);
            int grupoUndo = Undo.GetCurrentGroup();

            if (existente != null)
            {
                EliminarRaiz(existente);
            }

            Biblioteca bib = Descubrir();
            if (!bib.packEncontrado)
            {
                log.AppendLine("No se encontró la carpeta '" + carpetaPack + "'. Se generará solo con primitivas.");
            }

            EditorUtility.DisplayProgressBar("Generando fábrica", "Construyendo la nave...", 0.9f);
            Construir(bib, log);

            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(grupoUndo);
            EditorSceneManager.MarkSceneDirty(escena);
        }
        catch (Exception e)
        {
            log.AppendLine("ERROR durante la generación: " + e.Message);
            Debug.LogException(e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        informe = log.ToString();
        Debug.Log(informe);
        Repaint();
    }

    // =====================================================================
    // Descubrimiento y medición de prefabs
    // =====================================================================

    private Biblioteca Descubrir()
    {
        cacheMedidas = new Dictionary<string, InfoPrefab>();
        Biblioteca bib = new Biblioteca();

        if (!AssetDatabase.IsValidFolder(carpetaPack)) return bib;
        bib.packEncontrado = true;

        string raizBusqueda = AssetDatabase.IsValidFolder(carpetaPack + "/Prefabs") ? carpetaPack + "/Prefabs" : carpetaPack;
        bib.carpetaBusqueda = raizBusqueda;

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { raizBusqueda });
        List<string> rutas = new List<string>();
        foreach (string g in guids) rutas.Add(AssetDatabase.GUIDToAssetPath(g));
        rutas.Sort(StringComparer.Ordinal);
        bib.totalPrefabs = rutas.Count;

        foreach (string carpeta in CarpetasConocidas)
        {
            int n = 0;
            foreach (string r in rutas)
            {
                if (r.Contains("/" + carpeta + "/")) n++;
            }
            bib.porCarpeta.Add(new KeyValuePair<string, int>(carpeta, n));
        }

        // --- Selección de candidatos por palabras clave del nombre ---
        List<string> cPared = new List<string>();
        List<string> cArco = new List<string>();
        List<string> cObst = new List<string>();
        List<string> cMaq = new List<string>();
        List<string> cTub = new List<string>();

        foreach (string r in rutas)
        {
            string n = Path.GetFileNameWithoutExtension(r).ToLowerInvariant();
            string rl = r.ToLowerInvariant();

            if (Contiene(n, "wall") &&
                !Contiene(n, "door", "window", "corner", "gate", "round", "curve", "arc", "fence", "half", "pillar",
                             "column", "roof", "floor", "stair", "ramp", "hole", "broken", "destroy", "pipe") &&
                Contiene(rl, "tiles_and_walls", "factory_set", "factory_old_set", "hangar_concrete", "construction_set"))
            {
                cPared.Add(r);
            }

            if (Contiene(n, "_arc", "arch") && !Contiene(n, "door", "frame", "window", "gate", "wall"))
            {
                cArco.Add(r);
            }

            if (Contiene(n, "container", "crate", "barrier", "barrel", "pallet", "drum", "cargo", "cabinet", "locker", "box") &&
                !Contiene(n, "wall", "door", "pipe", "arc", "roof", "floor", "window"))
            {
                cObst.Add(r);
            }

            if (Contiene(n, "machine", "generator", "tank", "pump", "boiler", "press", "motor", "engine", "compressor",
                             "turbine", "transformer", "silo", "control", "conveyor", "lathe", "furnace") &&
                !Contiene(n, "wall", "door", "roof", "floor", "window", "pipe"))
            {
                cMaq.Add(r);
            }

            if (Contiene(n, "pipe", "tube", "duct") && !Contiene(n, "wall", "door", "roof", "window"))
            {
                cTub.Add(r);
            }
        }

        Priorizar(cPared, "wall_concrete");
        Priorizar(cArco, "support_arc");
        Priorizar(cObst, "container", "crate", "barrier");
        Priorizar(cMaq, "generator", "machine");

        Limitar(cPared);
        Limitar(cArco);
        Limitar(cObst);
        Limitar(cMaq);
        Limitar(cTub);

        int total = cPared.Count + cArco.Count + cObst.Count + cMaq.Count + cTub.Count;
        int hecho = 0;

        Procesar(cPared, "Pared", ValidarPared, bib.paredes, bib, ref hecho, total);
        Procesar(cArco, "Arco", ValidarArco, bib.arcos, bib, ref hecho, total);
        Procesar(cObst, "Obstáculo", ValidarObstaculo, bib.obstaculos, bib, ref hecho, total);
        Procesar(cMaq, "Maquinaria", ValidarMaquina, bib.maquinas, bib, ref hecho, total);
        Procesar(cTub, "Tubería", ValidarTuberia, bib.tuberias, bib, ref hecho, total);

        bib.pared = Mejor(bib.paredes, delegate (InfoPrefab i)
        {
            float s = 0f;
            if (i.nombre.ToLowerInvariant().Contains("wall_concrete")) s += 100f;
            if (i.plano) s += 20f;
            if (i.Largo >= 3f && i.Largo <= 10f) s += 10f;
            if (i.Tamano.y >= 3f) s += 10f;
            s -= Mathf.Abs(i.Largo - 4f) * 0.5f;
            return s;
        });

        bib.arco = Mejor(bib.arcos, delegate (InfoPrefab i)
        {
            float s = 0f;
            if (i.nombre.ToLowerInvariant().Contains("support_arc")) s += 100f;
            s -= Mathf.Abs(i.Largo - 14f) * 0.2f;
            return s;
        });

        return bib;
    }

    private void Procesar(List<string> candidatos, string rol, Func<InfoPrefab, string> validar,
                          List<InfoPrefab> destino, Biblioteca bib, ref int hecho, int total)
    {
        foreach (string ruta in candidatos)
        {
            hecho++;
            EditorUtility.DisplayProgressBar("Analizando prefabs", Path.GetFileName(ruta),
                                             total > 0 ? (float)hecho / total : 1f);

            InfoPrefab info = Medir(ruta);
            string motivo = validar(info);
            if (motivo == null)
            {
                destino.Add(info);
            }
            else
            {
                bib.rechazados.Add(rol + " · " + info.nombre + ": " + motivo);
            }
        }
    }

    private static void Limitar(List<string> lista)
    {
        if (lista.Count > MaxCandidatosPorRol)
        {
            lista.RemoveRange(MaxCandidatosPorRol, lista.Count - MaxCandidatosPorRol);
        }
    }

    private static void Priorizar(List<string> lista, params string[] preferidas)
    {
        List<string> primeros = new List<string>();
        List<string> resto = new List<string>();
        foreach (string r in lista)
        {
            string n = Path.GetFileNameWithoutExtension(r).ToLowerInvariant();
            if (Contiene(n, preferidas)) primeros.Add(r);
            else resto.Add(r);
        }
        lista.Clear();
        lista.AddRange(primeros);
        lista.AddRange(resto);
    }

    private static bool Contiene(string texto, params string[] palabras)
    {
        foreach (string p in palabras)
        {
            if (texto.Contains(p)) return true;
        }
        return false;
    }

    private static InfoPrefab Mejor(List<InfoPrefab> lista, Func<InfoPrefab, float> puntuar)
    {
        InfoPrefab mejor = null;
        float mejorPuntuacion = float.MinValue;
        foreach (InfoPrefab i in lista)
        {
            float p = puntuar(i);
            if (p > mejorPuntuacion)
            {
                mejorPuntuacion = p;
                mejor = i;
            }
        }
        return mejor;
    }

    /// <summary>
    /// Carga el prefab en un entorno aislado (sin tocar la escena), coloca la raíz en el origen sin rotación
    /// y mide la caja envolvente de todos sus renderers.
    /// </summary>
    private InfoPrefab Medir(string ruta)
    {
        InfoPrefab previo;
        if (cacheMedidas.TryGetValue(ruta, out previo)) return previo;

        InfoPrefab info = new InfoPrefab();
        info.ruta = ruta;
        info.nombre = Path.GetFileNameWithoutExtension(ruta);
        info.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        cacheMedidas[ruta] = info;

        if (info.prefab == null)
        {
            info.rechazo = "no se pudo cargar el prefab";
            return info;
        }

        GameObject raiz = null;
        try
        {
            raiz = PrefabUtility.LoadPrefabContents(ruta);
            raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            bool primero = true;
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;

                if (primero)
                {
                    b = r.bounds;
                    primero = false;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }

            if (primero || b.size.sqrMagnitude < 0.0001f)
            {
                info.rechazo = "sin geometría visible";
            }
            else
            {
                info.bounds = b;
                info.tieneColliders = raiz.GetComponentInChildren<Collider>(true) != null;

                bool legible;
                info.plano = EvaluarPlano(raiz, b, out legible);
                info.legible = legible;
            }
        }
        catch (Exception e)
        {
            info.rechazo = "error al medir: " + e.Message;
        }
        finally
        {
            if (raiz != null) PrefabUtility.UnloadPrefabContents(raiz);
        }

        return info;
    }

    /// <summary>
    /// Comprueba si la geometría es una lámina plana: la mayoría de los vértices deben estar sobre las dos
    /// caras exteriores del eje más delgado. Una pared curva o irregular no cumple esta condición.
    /// </summary>
    private static bool EvaluarPlano(GameObject raiz, Bounds b, out bool legible)
    {
        legible = false;

        int eje = b.size.x <= b.size.z ? 0 : 2;
        float min = b.min[eje];
        float max = b.max[eje];
        float grosor = max - min;
        float tolerancia = Mathf.Max(0.03f, grosor * 0.2f);

        long total = 0;
        long cerca = 0;

        foreach (MeshFilter mf in raiz.GetComponentsInChildren<MeshFilter>())
        {
            Mesh malla = mf.sharedMesh;
            if (malla == null) continue;

            Vector3[] vertices;
            try
            {
                vertices = malla.vertices;
            }
            catch (Exception)
            {
                return false;
            }

            if (vertices == null || vertices.Length == 0) continue;

            Matrix4x4 matriz = mf.transform.localToWorldMatrix;
            int paso = Mathf.Max(1, vertices.Length / 4000);

            for (int i = 0; i < vertices.Length; i += paso)
            {
                float valor = matriz.MultiplyPoint3x4(vertices[i])[eje];
                total++;
                if (Mathf.Abs(valor - min) <= tolerancia || Mathf.Abs(valor - max) <= tolerancia) cerca++;
            }
        }

        if (total == 0) return false;

        legible = true;
        return (float)cerca / total >= 0.7f;
    }

    // ---- Validadores por rol (devuelven null si la pieza sirve, o el motivo del rechazo) ----

    private static string ValidarPared(InfoPrefab i)
    {
        if (i.rechazo != null) return i.rechazo;
        if (i.Tamano.y < 2f) return "altura menor de 2 m";
        if (i.Largo < 1.5f) return "largo menor de 1.5 m";
        if (i.Ancho > i.Largo * 0.4f) return "no es una lámina delgada";
        if (i.legible && !i.plano) return "geometría no plana (curva o irregular)";
        return null;
    }

    private static string ValidarArco(InfoPrefab i)
    {
        if (i.rechazo != null) return i.rechazo;
        if (i.Tamano.y < 3f) return "altura menor de 3 m";
        if (i.Largo < 6f || i.Largo > 30f) return "luz fuera del rango 6-30 m";
        if (i.Ancho > i.Largo * 0.5f) return "demasiado profundo para ser un arco de pórtico";
        return null;
    }

    private static string ValidarObstaculo(InfoPrefab i)
    {
        if (i.rechazo != null) return i.rechazo;
        if (i.Tamano.y < 0.5f || i.Tamano.y > 3.2f) return "altura fuera del rango 0.5-3.2 m";
        if (i.Largo > 6f) return "demasiado grande";
        if (i.Ancho < 0.4f) return "demasiado fino";
        return null;
    }

    private static string ValidarMaquina(InfoPrefab i)
    {
        if (i.rechazo != null) return i.rechazo;
        if (i.Tamano.y < 1f || i.Tamano.y > 6f) return "altura fuera del rango 1-6 m";
        if (i.Largo > 7f) return "demasiado grande";
        if (i.Ancho < 0.6f) return "demasiado fina";
        return null;
    }

    private static string ValidarTuberia(InfoPrefab i)
    {
        if (i.rechazo != null) return i.rechazo;
        if (i.Largo < 2f) return "largo menor de 2 m";
        if (i.Ancho > 1.2f) return "sección demasiado ancha";
        if (i.Tamano.y > 1.5f) return "demasiado alta para ir en el suelo";
        return null;
    }

    // =====================================================================
    // Informe de validación
    // =====================================================================

    private string ConstruirInforme(Biblioteca bib)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== VALIDACIÓN DE PREFABS ===");

        if (!bib.packEncontrado)
        {
            sb.AppendLine("No se encontró la carpeta '" + carpetaPack + "'.");
            sb.AppendLine("Corrige la ruta en 'Carpeta del pack'. Sin ella, la generación usa solo primitivas.");
            return sb.ToString();
        }

        sb.AppendLine("Carpeta analizada: " + bib.carpetaBusqueda + " (" + bib.totalPrefabs + " prefabs)");
        sb.AppendLine();
        sb.AppendLine("Carpetas del pack:");
        foreach (KeyValuePair<string, int> kv in bib.porCarpeta)
        {
            sb.AppendLine("  " + (kv.Value > 0 ? "[OK] " : "[NO ENCONTRADA] ") + kv.Key + ": " + kv.Value + " prefabs");
        }

        sb.AppendLine();
        sb.AppendLine("Piezas válidas (medidas y verificadas):");
        AnadirRol(sb, "Paredes", bib.paredes, bib.pared);
        AnadirRol(sb, "Arcos", bib.arcos, bib.arco);
        AnadirRol(sb, "Obstáculos", bib.obstaculos, null);
        AnadirRol(sb, "Maquinaria", bib.maquinas, null);
        AnadirRol(sb, "Tuberías", bib.tuberias, null);

        if (bib.rechazados.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Candidatos rechazados (primeros 15 de " + bib.rechazados.Count + "):");
            for (int i = 0; i < bib.rechazados.Count && i < 15; i++)
            {
                sb.AppendLine("  - " + bib.rechazados[i]);
            }
        }

        sb.AppendLine();
        sb.AppendLine("Objetos de la escena que se reutilizarán:");
        sb.AppendLine("  Player:      " + EstadoObjeto(BuscarObjeto("PlayerController", "Player")));
        sb.AppendLine("  Puerta:      " + EstadoObjeto(BuscarObjeto("PulseDoor", "Puerta")));
        sb.AppendLine("  Interruptor: " + EstadoObjeto(BuscarObjeto("PulseSwitch", "Interruptor")));
        sb.AppendLine("  Exit:        " + EstadoObjeto(BuscarObjeto("ExitTrigger", "Exit")));

        sb.AppendLine();
        sb.AppendLine("Plan de la nave con estas piezas:");
        float modulo = bib.pared != null ? bib.pared.Largo : 4f;
        float ancho = Mathf.Max(6f, bib.arco != null ? bib.arco.Largo : anchoNaveManual);
        sb.AppendLine("  Módulo de pared: " + modulo.ToString("F2") + " m" + (bib.pared == null ? " (valor de respaldo)" : ""));
        sb.AppendLine("  Ancho interior:  " + ancho.ToString("F2") + " m" + (bib.arco == null ? " (valor manual)" : " (luz del arco)"));
        sb.AppendLine("  Paredes laterales: " + (bib.pared != null ? "prefab '" + bib.pared.nombre + "'" : "primitivas"));
        sb.AppendLine("  Estructura nave:   " + (bib.arco != null ? "arcos '" + bib.arco.nombre + "' + viga cumbrera" : "pórticos modulares con primitivas"));
        sb.AppendLine("  Obstáculos:        " + (bib.obstaculos.Count > 0 ? bib.obstaculos.Count + " prefabs" : "cajas con primitivas"));

        return sb.ToString();
    }

    private static void AnadirRol(StringBuilder sb, string titulo, List<InfoPrefab> lista, InfoPrefab elegido)
    {
        sb.AppendLine("  " + titulo + ": " + lista.Count + " válidos");
        int mostrar = Mathf.Min(lista.Count, 4);
        for (int i = 0; i < mostrar; i++)
        {
            InfoPrefab p = lista[i];
            sb.AppendLine("     · " + p.nombre + "  [" + p.Tamano.x.ToString("F2") + " x " + p.Tamano.y.ToString("F2") +
                          " x " + p.Tamano.z.ToString("F2") + " m]" + (p == elegido ? "  <-- elegido" : ""));
        }
        if (elegido != null && !lista.GetRange(0, mostrar).Contains(elegido))
        {
            sb.AppendLine("     · " + elegido.nombre + "  <-- elegido");
        }
    }

    private static string EstadoObjeto(GameObject go)
    {
        return go != null ? "encontrado ('" + go.name + "')" : "no existe (se creará si corresponde)";
    }

    // =====================================================================
    // Construcción de la fábrica
    // =====================================================================

    private void Construir(Biblioteca bib, StringBuilder log)
    {
        Scene escena = SceneManager.GetActiveScene();
        List<string> avisos = new List<string>();

        // ---------- Medidas derivadas de las piezas reales ----------
        bool usaPared = bib.pared != null;
        bool usaArco = bib.arco != null;

        fModulo = usaPared ? bib.pared.Largo : 4f;
        fGrosor = usaPared ? Mathf.Max(0.2f, bib.pared.Ancho) : Mathf.Max(0.2f, grosorParedManual);
        fAltoPared = usaPared ? bib.pared.Tamano.y : Mathf.Max(3f, alturaParedManual);
        fAncho = Mathf.Max(6f, usaArco ? bib.arco.Largo : anchoNaveManual);

        // ---------- Zonas: se arrancan en Z = -10 para dejar sitio a la cámara tras el jugador ----------
        int[] modulos = new int[4];
        int totalModulos = 0;
        fZ = new float[5];
        fZ[0] = -10f;
        for (int i = 0; i < 4; i++)
        {
            modulos[i] = Mathf.Max(1, Mathf.RoundToInt(LongitudObjetivo[i] / fModulo));
            totalModulos += modulos[i];
            fZ[i + 1] = fZ[i] + modulos[i] * fModulo;
        }

        // ---------- Objetos de juego que ya existen (se reutilizan, no se duplican) ----------
        GameObject jugador = BuscarObjeto("PlayerController", "Player");
        GameObject puerta = BuscarObjeto("PulseDoor", "Puerta");
        GameObject interruptor = BuscarObjeto("PulseSwitch", "Interruptor");
        GameObject salida = BuscarObjeto("ExitTrigger", "Exit");

        float puertaAncho = 4f, puertaAlto = 3f, puertaGrueso = 0.5f;
        if (puerta != null)
        {
            Bounds pb = LimitesMundo(puerta);
            if (pb.size.x > 0.5f && pb.size.y > 0.5f && pb.size.z > 0.05f)
            {
                puertaAncho = pb.size.x;
                puertaAlto = pb.size.y;
                puertaGrueso = pb.size.z;
            }
        }
        puertaAncho = Mathf.Min(puertaAncho, fAncho - 1f);
        float aperturaPuerta = Mathf.Max(1.5f, puertaAncho - 0.1f);   // la puerta solapa 5 cm cada jamba

        // ---------- Materiales ----------
        matSuelos[0] = Mat("Suelo_Mantenimiento", new Color(0.38f, 0.40f, 0.43f));
        matSuelos[1] = Mat("Suelo_Produccion", new Color(0.30f, 0.32f, 0.34f));
        matSuelos[2] = Mat("Suelo_Electrico", new Color(0.22f, 0.30f, 0.42f));
        matSuelos[3] = Mat("Suelo_Salida", new Color(0.25f, 0.45f, 0.30f));
        matPared = Mat("Pared", new Color(0.55f, 0.57f, 0.60f));
        matEstructura = Mat("Estructura", new Color(0.22f, 0.24f, 0.27f));
        matMarco = Mat("Marco", new Color(0.90f, 0.50f, 0.10f));
        matObstaculo = Mat("Obstaculo", new Color(0.65f, 0.35f, 0.15f));
        matSalida = Mat("Salida", new Color(0.20f, 0.90f, 0.40f));
        matAparicion = Mat("Aparicion", new Color(0.30f, 0.70f, 1.00f));
        matPuerta = Mat("Puerta", new Color(0.60f, 0.62f, 0.68f));

        // ---------- Raíz y grupos ----------
        GameObject raiz = new GameObject(RaizNombre);
        Undo.RegisterCreatedObjectUndo(raiz, UndoNombre);
        gSuelo = CrearGrupo("Suelo", raiz.transform);
        gParedes = CrearGrupo("Paredes", raiz.transform);
        gEstructura = CrearGrupo("Estructura", raiz.transform);
        gObstaculos = CrearGrupo("Obstaculos", raiz.transform);
        gDecoracion = CrearGrupo("Decoracion", raiz.transform);
        gInteracciones = CrearGrupo("Interacciones", raiz.transform);
        gRegistro = CrearGrupo("_Registro", raiz.transform);

        // ---------- Suelo existente: se oculta el Renderer para evitar parpadeos (z-fighting) ----------
        if (ocultarSueloExistente)
        {
            foreach (Transform t in TodosLosTransforms(escena, raiz.transform))
            {
                if (!t.name.StartsWith("Ground", StringComparison.Ordinal)) continue;

                MeshRenderer mr = t.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;

                Undo.RecordObject(mr, "Ocultar suelo existente");
                mr.enabled = false;

                GameObject marca = new GameObject(PrefijoRegistro + t.name);
                Undo.RegisterCreatedObjectUndo(marca, UndoNombre);
                marca.transform.SetParent(gRegistro, false);
            }
        }

        float interior = fAncho / 2f;
        float exterior = interior + fGrosor;

        // ---------- 1. SUELO continuo (una losa por zona, sin huecos) ----------
        for (int i = 0; i < 4; i++)
        {
            float largo = fZ[i + 1] - fZ[i];
            Caja("Suelo_" + NombresZona[i], gSuelo,
                 new Vector3(0f, -0.25f, fZ[i] + largo / 2f),
                 new Vector3(exterior * 2f, 0.5f, largo), matSuelos[i]);
        }

        // ---------- 2. PAREDES perimetrales ----------
        if (usaPared)
        {
            // Los módulos se colocan por sus bounds medidos: contiguos y apoyados en Y = 0.
            float yawBase = bib.pared.LargoEnX ? 90f : 0f;
            for (int lado = 0; lado < 2; lado++)
            {
                float signo = lado == 0 ? -1f : 1f;
                for (int i = 0; i < totalModulos; i++)
                {
                    float zc = fZ[0] + (i + 0.5f) * fModulo;
                    Vector3 basePunto = new Vector3(signo * (interior + fGrosor / 2f), 0f, zc);
                    Colocar(bib.pared, gParedes,
                            "Pared_" + (lado == 0 ? "Izq" : "Der") + "_" + (i + 1).ToString("00"),
                            basePunto, yawBase + (lado == 0 ? 0f : 180f), true);
                }
            }
        }
        else
        {
            float largoTotal = fZ[4] - fZ[0];
            float zCentro = fZ[0] + largoTotal / 2f;
            Caja("Pared_Izq", gParedes, new Vector3(-(interior + fGrosor / 2f), fAltoPared / 2f, zCentro),
                 new Vector3(fGrosor, fAltoPared, largoTotal), matPared);
            Caja("Pared_Der", gParedes, new Vector3(interior + fGrosor / 2f, fAltoPared / 2f, zCentro),
                 new Vector3(fGrosor, fAltoPared, largoTotal), matPared);
        }

        // Paredes de los extremos: cubren todo el ancho exterior para cerrar las esquinas.
        Caja("Pared_Fondo", gParedes, new Vector3(0f, fAltoPared / 2f, fZ[0] - fGrosor / 2f),
             new Vector3(exterior * 2f, fAltoPared, fGrosor), matPared);
        Caja("Pared_Frontal", gParedes, new Vector3(0f, fAltoPared / 2f, fZ[4] + fGrosor / 2f),
             new Vector3(exterior * 2f, fAltoPared, fGrosor), matPared);

        // ---------- 3. MAMPARAS entre zonas (los huecos de paso quedan libres) ----------
        float paso = Mathf.Min(anchoPasoMamparas, fAncho - 2f);
        ConstruirMampara("Mampara_Mantenimiento_Produccion", fZ[1], paso, alturaMamparas, alturaMamparas, fGrosor);
        ConstruirMampara("Mampara_Produccion_Electrico", fZ[2], paso, alturaMamparas, alturaMamparas, fGrosor);

        float alturaMamparaPuerta = Mathf.Max(alturaMamparas, puertaAlto + 0.3f);
        ConstruirMampara("Mampara_Electrico_Salida", fZ[3], aperturaPuerta, puertaAlto, alturaMamparaPuerta,
                         Mathf.Max(puertaGrueso, 0.3f));

        // ---------- 4. ESTRUCTURA de la línea de producción: arcos o pórticos + viga cumbrera ----------
        float zi = fZ[1];
        float zf = fZ[2];
        float largoProd = zf - zi;
        int marcos = Mathf.Max(2, Mathf.FloorToInt(largoProd / (2f * fModulo)));
        float pasoMarco = largoProd / marcos;
        float zPrimero = 0f, zUltimo = 0f;

        for (int i = 0; i < marcos; i++)
        {
            float z = zi + (i + 0.5f) * pasoMarco;
            if (i == 0) zPrimero = z;
            zUltimo = z;

            if (usaArco)
            {
                // La luz del arco es el ancho de la nave, por lo que sus apoyos coinciden con las paredes.
                Colocar(bib.arco, gEstructura, "Arco_" + (i + 1).ToString("00"),
                        new Vector3(0f, 0f, z), bib.arco.LargoEnX ? 0f : 90f, false);
            }
            else
            {
                ConstruirPortico(i + 1, z);
            }
        }

        float cima = usaArco ? bib.arco.bounds.max.y : fAltoPared;
        float profundidadMarco = usaArco ? bib.arco.Ancho : 0.5f;
        Caja("Viga_Cumbrera", gEstructura,
             new Vector3(0f, cima - 0.15f, (zPrimero + zUltimo) / 2f),
             new Vector3(0.3f, 0.3f, (zUltimo - zPrimero) + profundidadMarco), matEstructura);

        // ---------- 5. OBSTÁCULOS y MAQUINARIA de la línea de producción (el centro queda libre) ----------
        int filas = Mathf.Max(3, Mathf.FloorToInt(largoProd / 6f));
        float pasoFila = largoProd / filas;
        int obstaculosColocados = 0;
        int maquinasColocadas = 0;

        for (int i = 0; i < filas; i++)
        {
            float z = zi + (i + 0.5f) * pasoFila;
            float lado = (i % 2 == 0) ? -1f : 1f;

            if (bib.obstaculos.Count > 0)
            {
                InfoPrefab info = bib.obstaculos[i % bib.obstaculos.Count];
                if (ColocarObstaculo(info, "Obstaculo_" + (i + 1).ToString("00"), lado, z, i)) obstaculosColocados++;
            }
            else
            {
                float x = lado * (1.5f + 0.6f);
                Caja("Caja_" + (i + 1).ToString("00"), gObstaculos, new Vector3(x, 0.6f, z),
                     new Vector3(1.2f, 1.2f, 1.2f), matObstaculo);
                obstaculosColocados++;
            }
        }

        if (bib.maquinas.Count > 0)
        {
            for (int i = 0; i < filas - 1; i++)
            {
                float z = zi + (i + 1) * pasoFila;
                float lado = (i % 2 == 0) ? 1f : -1f;
                InfoPrefab info = bib.maquinas[i % bib.maquinas.Count];

                if (z - info.Largo / 2f < zi + 1f || z + info.Largo / 2f > zf - 1f) continue;
                if (ColocarEnPared(info, gObstaculos, "Maquina_" + (i + 1).ToString("00"), lado, z, 1.5f)) maquinasColocadas++;
            }
        }

        // ---------- 6. Zona de MANTENIMIENTO: punto de aparición y decoración junto a las paredes ----------
        Vector3 posAparicion = new Vector3(0f, 0f, 0f);
        if (!(posAparicion.z > fZ[0] + 2f && posAparicion.z < fZ[1] - 2f))
        {
            posAparicion.z = fZ[0] + 6f;
        }

        Caja("Plataforma_Aparicion", gInteracciones, new Vector3(posAparicion.x, 0.02f, posAparicion.z),
             new Vector3(3.2f, 0.04f, 3.2f), matAparicion, false);

        int decoracion = 0;
        List<InfoPrefab> fuenteDecor = bib.maquinas.Count > 0 ? bib.maquinas : bib.obstaculos;
        int idx = 0;
        for (float z = fZ[0] + 2.5f; z < fZ[1] - 2.5f; z += 5f)
        {
            if (Mathf.Abs(z - posAparicion.z) < 3.5f) { idx++; continue; }

            float lado = (idx % 2 == 0) ? -1f : 1f;
            if (fuenteDecor.Count > 0)
            {
                InfoPrefab info = fuenteDecor[idx % fuenteDecor.Count];
                if (z - info.Largo / 2f > fZ[0] + 0.5f && z + info.Largo / 2f < fZ[1] - 0.5f)
                {
                    if (ColocarEnPared(info, gDecoracion, "Decoracion_Mantenimiento_" + (idx + 1).ToString("00"), lado, z, 2f)) decoracion++;
                }
            }
            else
            {
                Caja("Caja_Mantenimiento_" + (idx + 1).ToString("00"), gDecoracion,
                     new Vector3(lado * (interior - 1f), 0.8f, z), new Vector3(1.6f, 1.6f, 1.6f), matObstaculo);
                decoracion++;
            }
            idx++;
        }

        // ---------- 7. Zona ELÉCTRICA: tuberías por las paredes que guían hacia la puerta ----------
        if (bib.tuberias.Count > 0)
        {
            for (int lado = 0; lado < 2; lado++)
            {
                float signo = lado == 0 ? -1f : 1f;
                float cursor = fZ[2] + 1f;
                int n = 0;
                while (n < 3)
                {
                    InfoPrefab info = bib.tuberias[n % bib.tuberias.Count];
                    if (cursor + info.Largo > fZ[3] - 1.5f) break;

                    float zc = cursor + info.Largo / 2f;
                    if (ColocarEnPared(info, gDecoracion, "Tuberia_" + (lado == 0 ? "Izq" : "Der") + "_" + (n + 1).ToString("00"),
                                       signo, zc, 2f))
                    {
                        decoracion++;
                    }
                    cursor += info.Largo + 0.5f;
                    n++;
                }
            }
        }

        // ---------- 8. INTERACCIONES: aparición, interruptor, puerta y salida ----------
        // Punto de aparición (si ya existe un Spawn_R01 se reutiliza).
        GameObject spawn = BuscarPorNombre("Spawn_R01", null);
        if (spawn == null)
        {
            spawn = new GameObject("Spawn_R01");
            Undo.RegisterCreatedObjectUndo(spawn, UndoNombre);
            spawn.transform.SetParent(gInteracciones, false);
        }
        else
        {
            Undo.RecordObject(spawn.transform, "Mover Spawn_R01");
        }
        spawn.transform.position = posAparicion;

        if (jugador != null)
        {
            Vector3 p = jugador.transform.position;
            bool dentro = Mathf.Abs(p.x) < interior && p.z > fZ[0] && p.z < fZ[1];
            if (!dentro)
            {
                avisos.Add("El Player está fuera de la zona de Mantenimiento: muévelo a Spawn_R01 antes de probar.");
            }
        }
        else
        {
            avisos.Add("No se encontró el Player; no se modificó nada relacionado con él.");
        }

        // Interruptor: junto al inicio de la zona eléctrica, lejos de la puerta (> 4 unidades).
        Vector3 posInterruptor = new Vector3(-Mathf.Min(2.5f, interior - 1f), 0f, fZ[2] + 2.5f);
        if (interruptor == null)
        {
            interruptor = Caja("Interruptor", gInteracciones, new Vector3(posInterruptor.x, 0.5f, posInterruptor.z),
                               new Vector3(0.8f, 1f, 0.8f), matObstaculo);
            AnadirSiFalta(interruptor, "PulseSwitch", avisos);
        }
        else
        {
            PosicionarPorLimites(interruptor, posInterruptor, "Colocar interruptor");
            AnadirSiFalta(interruptor, "PulseSwitch", avisos);
        }

        // Puerta: en el hueco de la mampara entre la zona eléctrica y la salida.
        if (puerta == null)
        {
            puerta = Caja("Puerta", gInteracciones, new Vector3(0f, puertaAlto / 2f, fZ[3]),
                          new Vector3(puertaAncho, puertaAlto, puertaGrueso), matPuerta);
        }
        else
        {
            PosicionarPorLimites(puerta, new Vector3(0f, 0f, fZ[3]), "Colocar puerta");
        }
        AnadirSiFalta(puerta, "PulseDoor", avisos);
        ConfigurarPuerta(puerta, interruptor, puertaAlto, avisos);

        // Salida: plataforma verde, marco y trigger.
        float padAncho = Mathf.Max(2f, Mathf.Min(6f, fAncho - 2f));
        float zPad = fZ[4] - 3.5f;
        Caja("Salida_Plataforma", gInteracciones, new Vector3(0f, 0.025f, zPad),
             new Vector3(padAncho, 0.05f, 3.5f), matSalida, false);
        Caja("Salida_Poste_Izq", gInteracciones, new Vector3(-(padAncho / 2f + 0.2f), 1.8f, zPad + 1.5f),
             new Vector3(0.4f, 3.6f, 0.4f), matSalida);
        Caja("Salida_Poste_Der", gInteracciones, new Vector3(padAncho / 2f + 0.2f, 1.8f, zPad + 1.5f),
             new Vector3(0.4f, 3.6f, 0.4f), matSalida);
        Caja("Salida_Dintel", gInteracciones, new Vector3(0f, 3.8f, zPad + 1.5f),
             new Vector3(padAncho + 0.8f, 0.4f, 0.4f), matSalida);

        if (salida == null)
        {
            salida = Caja("Exit", gInteracciones, new Vector3(0f, 1.25f, zPad),
                          new Vector3(padAncho - 0.4f, 2.5f, 3f), matSalida);
            BoxCollider bc = salida.GetComponent<BoxCollider>();
            if (bc != null) bc.isTrigger = true;
            AnadirSiFalta(salida, "ExitTrigger", avisos);
        }
        else
        {
            Undo.RecordObject(salida.transform, "Configurar salida");
            Vector3 p = salida.transform.position;
            if (ajustarSalida)
            {
                salida.transform.localScale = new Vector3(padAncho - 0.4f, 2.5f, 3f);
                salida.transform.position = new Vector3(0f, 1.25f, zPad);
            }
            else
            {
                salida.transform.position = new Vector3(0f, p.y, zPad);
            }
            AnadirSiFalta(salida, "ExitTrigger", avisos);

            Collider cs = salida.GetComponent<Collider>();
            if (cs != null && !cs.isTrigger)
            {
                avisos.Add("El collider de 'Exit' no es Trigger; ExitTrigger lo avisará al empezar. Actívalo.");
            }
        }

        // ---------- 9. Objetos previos de tu escena que pueden solaparse con la nave ----------
        string[] posiblesSolapes = { "Obstacle_01", "Obstacle_02", "Obstacle_03", "Building_Small_Factory_Entrance" };
        foreach (string nombre in posiblesSolapes)
        {
            if (BuscarPorNombre(nombre, raiz.transform) != null)
            {
                avisos.Add("'" + nombre + "' sigue en su sitio y puede solaparse con la nave: muévelo o elimínalo.");
            }
        }

        // ---------- 10. Estáticos para batching (suelo, paredes, estructura, obstáculos, decoración) ----------
        MarcarEstatico(gSuelo);
        MarcarEstatico(gParedes);
        MarcarEstatico(gEstructura);
        MarcarEstatico(gObstaculos);
        MarcarEstatico(gDecoracion);

        Selection.activeGameObject = raiz;

        // ---------- Resumen ----------
        log.AppendLine("=== FÁBRICA GENERADA ===");
        log.AppendLine("Ancho interior: " + fAncho.ToString("F2") + " m | módulo de pared: " + fModulo.ToString("F2") +
                       " m | longitud total: " + (fZ[4] - fZ[0]).ToString("F1") + " m");
        for (int i = 0; i < 4; i++)
        {
            log.AppendLine("  Zona " + (i + 1) + " " + NombresZona[i] + ": Z " + fZ[i].ToString("F1") + " → " + fZ[i + 1].ToString("F1"));
        }
        log.AppendLine("Paredes laterales: " + (usaPared ? "prefab '" + bib.pared.nombre + "' x" + (totalModulos * 2) : "primitivas"));
        log.AppendLine("Estructura: " + (usaArco ? "arcos '" + bib.arco.nombre + "' x" + marcos : "pórticos modulares x" + marcos) + " + viga cumbrera");
        log.AppendLine("Obstáculos: " + obstaculosColocados + " | Maquinaria: " + maquinasColocadas + " | Decoración: " + decoracion);
        log.AppendLine("Interacciones: Spawn_R01, Interruptor, Puerta, Exit (reutilizados si ya existían)");

        if (!usaPared) log.AppendLine("AVISO: no hubo pared válida en el pack; se usaron primitivas. Revisa 'Validar prefabs'.");
        if (!usaArco) log.AppendLine("AVISO: no hubo arco válido; se usaron pórticos con primitivas.");
        foreach (string aviso in avisos) log.AppendLine("AVISO: " + aviso);
    }

    // =====================================================================
    // Piezas de construcción
    // =====================================================================

    /// <summary>
    /// Mampara entre zonas: dos paños laterales y, si la apertura es más baja que la mampara, un dintel.
    /// La apertura queda libre (sin colliders), con postes de marco a cada lado.
    /// </summary>
    private void ConstruirMampara(string nombre, float z, float aperturaAncho, float aperturaAlto, float altoTotal, float grueso)
    {
        float semiApertura = aperturaAncho / 2f;
        float interior = fAncho / 2f;
        float anchoLado = Mathf.Max(0.1f, interior - semiApertura);
        float centroX = semiApertura + anchoLado / 2f;

        Caja(nombre + "_Izq", gParedes, new Vector3(-centroX, altoTotal / 2f, z), new Vector3(anchoLado, altoTotal, grueso), matPared);
        Caja(nombre + "_Der", gParedes, new Vector3(centroX, altoTotal / 2f, z), new Vector3(anchoLado, altoTotal, grueso), matPared);

        if (altoTotal > aperturaAlto + 0.01f)
        {
            float altoDintel = altoTotal - aperturaAlto;
            Caja(nombre + "_Dintel", gParedes, new Vector3(0f, aperturaAlto + altoDintel / 2f, z),
                 new Vector3(aperturaAncho, altoDintel, grueso), matPared);
        }

        // Postes del marco: 2 cm hacia dentro de la apertura y más gruesos que la mampara (sin caras coplanares).
        float altoPoste = altoTotal + 0.1f;
        float posteX = semiApertura - 0.02f + 0.35f / 2f;
        Caja(nombre + "_Poste_Izq", gEstructura, new Vector3(-posteX, altoPoste / 2f, z), new Vector3(0.35f, altoPoste, grueso + 0.2f), matMarco);
        Caja(nombre + "_Poste_Der", gEstructura, new Vector3(posteX, altoPoste / 2f, z), new Vector3(0.35f, altoPoste, grueso + 0.2f), matMarco);
    }

    /// <summary>
    /// Pórtico modular de respaldo: dos columnas y una viga cuya longitud es exactamente el ancho de la nave.
    /// </summary>
    private void ConstruirPortico(int numero, float z)
    {
        string sufijo = numero.ToString("00");
        float interior = fAncho / 2f;
        float columna = 0.5f;

        Caja("Portico_" + sufijo + "_ColumnaIzq", gEstructura,
             new Vector3(-(interior - columna / 2f), fAltoPared / 2f, z), new Vector3(columna, fAltoPared, columna), matEstructura);
        Caja("Portico_" + sufijo + "_ColumnaDer", gEstructura,
             new Vector3(interior - columna / 2f, fAltoPared / 2f, z), new Vector3(columna, fAltoPared, columna), matEstructura);
        Caja("Portico_" + sufijo + "_Viga", gEstructura,
             new Vector3(0f, fAltoPared - 0.2f, z), new Vector3(fAncho, 0.4f, columna), matEstructura);
    }

    /// <summary>
    /// Instancia un prefab de forma que la base de su caja envolvente quede en el punto indicado,
    /// con la rotación Y indicada. Usa los bounds medidos, por lo que no depende de dónde esté el pivote.
    /// </summary>
    private GameObject Colocar(InfoPrefab info, Transform padre, string nombre, Vector3 puntoBase, float yaw, bool colliderSiFalta)
    {
        GameObject go = PrefabUtility.InstantiatePrefab(info.prefab, padre) as GameObject;
        if (go == null) return null;

        Undo.RegisterCreatedObjectUndo(go, UndoNombre);
        go.name = nombre;

        Quaternion rotacion = Quaternion.Euler(0f, yaw, 0f);
        Vector3 desfase = new Vector3(info.bounds.center.x, info.bounds.min.y, info.bounds.center.z);
        go.transform.SetPositionAndRotation(puntoBase - rotacion * desfase, rotacion);

        if (colliderSiFalta)
        {
            AsegurarCollider(go, info);
        }

        return go;
    }

    /// <summary>
    /// Si el prefab no trae ningún collider, añade un BoxCollider ajustado a sus bounds medidos.
    /// (Los arcos no pasan por aquí: una caja taparía el paso bajo ellos.)
    /// </summary>
    private static void AsegurarCollider(GameObject go, InfoPrefab info)
    {
        if (go.GetComponentInChildren<Collider>(true) != null) return;

        Vector3 escala = go.transform.localScale;
        Vector3 inversa = new Vector3(
            Mathf.Abs(escala.x) > 0.0001f ? 1f / escala.x : 1f,
            Mathf.Abs(escala.y) > 0.0001f ? 1f / escala.y : 1f,
            Mathf.Abs(escala.z) > 0.0001f ? 1f / escala.z : 1f);

        BoxCollider caja = go.AddComponent<BoxCollider>();
        caja.center = Vector3.Scale(info.bounds.center, inversa);
        caja.size = Vector3.Scale(info.bounds.size, inversa);
    }

    /// <summary>
    /// Coloca un objeto pegado a una pared lateral, con su lado largo paralelo a ella.
    /// Devuelve false si dejaría menos de "pasilloLibre" metros libres desde el eje central.
    /// </summary>
    private bool ColocarEnPared(InfoPrefab info, Transform grupo, string nombre, float lado, float z, float pasilloLibre)
    {
        float yaw = info.LargoEnX ? 90f : 0f;
        float profundidad = info.Ancho;
        float interior = fAncho / 2f;

        float bordeInterior = interior - 0.15f - profundidad;
        if (bordeInterior < pasilloLibre) return false;

        float x = lado * (interior - 0.15f - profundidad / 2f);
        return Colocar(info, grupo, nombre, new Vector3(x, 0f, z), yaw, true) != null;
    }

    /// <summary>
    /// Coloca un obstáculo a un lado del recorrido, dejando siempre al menos 1.5 m libres a cada lado del eje.
    /// </summary>
    private bool ColocarObstaculo(InfoPrefab info, string nombre, float lado, float z, int indice)
    {
        float yaw = (indice % 2 == 0) ? 0f : 90f;
        float semiAncho = (yaw == 0f ? info.Tamano.x : info.Tamano.z) / 2f;
        float xAbs = 1.5f + semiAncho;

        if (xAbs + semiAncho > fAncho / 2f - 0.3f) return false;

        return Colocar(info, gObstaculos, nombre, new Vector3(lado * xAbs, 0f, z), yaw, true) != null;
    }

    private GameObject Caja(string nombre, Transform padre, Vector3 centro, Vector3 tamano, Material mat, bool conCollider = true)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(go, UndoNombre);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = centro;
        go.transform.localScale = tamano;

        if (mat != null)
        {
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        if (!conCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) UnityEngine.Object.DestroyImmediate(c);
        }

        return go;
    }

    private Transform CrearGrupo(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(go, UndoNombre);
        go.transform.SetParent(padre, false);
        return go.transform;
    }

    private static void MarcarEstatico(Transform grupo)
    {
        foreach (Transform t in grupo.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.isStatic = true;
        }
    }

    // =====================================================================
    // Configuración de los scripts de juego existentes (sin modificarlos)
    // =====================================================================

    /// <summary>
    /// Ajusta la puerta usando SerializedObject: asigna el interruptor si el campo está vacío y se asegura de
    /// que la altura de apertura permita pasar por debajo. No cambia ningún script.
    /// </summary>
    private static void ConfigurarPuerta(GameObject puerta, GameObject interruptor, float alturaPuerta, List<string> avisos)
    {
        Type tPuerta = BuscarTipo("PulseDoor");
        Type tInterruptor = BuscarTipo("PulseSwitch");
        if (tPuerta == null) return;

        Component componente = puerta.GetComponent(tPuerta);
        if (componente == null) return;

        SerializedObject so = new SerializedObject(componente);

        SerializedProperty pAltura = so.FindProperty("alturaApertura");
        if (pAltura != null && pAltura.propertyType == SerializedPropertyType.Float)
        {
            float minima = alturaPuerta + 0.3f;
            if (pAltura.floatValue < minima)
            {
                pAltura.floatValue = minima;
                avisos.Add("Se subió 'alturaApertura' de la puerta a " + minima.ToString("F1") + " m para dejar el paso libre.");
            }
        }

        SerializedProperty pInterruptor = so.FindProperty("interruptor");
        if (pInterruptor != null && pInterruptor.propertyType == SerializedPropertyType.ObjectReference &&
            pInterruptor.objectReferenceValue == null && interruptor != null && tInterruptor != null)
        {
            Component ci = interruptor.GetComponent(tInterruptor);
            if (ci != null)
            {
                pInterruptor.objectReferenceValue = ci;
                avisos.Add("Se asignó el Interruptor al campo 'interruptor' de la puerta.");
            }
        }

        so.ApplyModifiedProperties();
    }

    private static void AnadirSiFalta(GameObject go, string tipoNombre, List<string> avisos)
    {
        Type tipo = BuscarTipo(tipoNombre);
        if (tipo == null)
        {
            avisos.Add("No se encontró el script '" + tipoNombre + "'; añádelo manualmente a '" + go.name + "'.");
            return;
        }

        if (go.GetComponent(tipo) == null)
        {
            Undo.AddComponent(go, tipo);
            avisos.Add("Se añadió '" + tipoNombre + "' a '" + go.name + "' porque faltaba.");
        }
    }

    // =====================================================================
    // Utilidades de escena
    // =====================================================================

    private static GameObject BuscarRaiz(Scene escena)
    {
        foreach (GameObject go in escena.GetRootGameObjects())
        {
            if (go.name == RaizNombre) return go;
        }
        return null;
    }

    private static IEnumerable<Transform> TodosLosTransforms(Scene escena, Transform excluirRaiz)
    {
        foreach (GameObject r in escena.GetRootGameObjects())
        {
            if (excluirRaiz != null && r.transform == excluirRaiz) continue;
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
            {
                yield return t;
            }
        }
    }

    private static GameObject BuscarPorNombre(string nombre, Transform excluirRaiz)
    {
        foreach (Transform t in TodosLosTransforms(SceneManager.GetActiveScene(), excluirRaiz))
        {
            if (t.name == nombre) return t.gameObject;
        }
        return null;
    }

    /// <summary>
    /// Busca un objeto por el script que lleva (si el script existe) y, si no, por su nombre.
    /// </summary>
    private static GameObject BuscarObjeto(string tipoNombre, string nombreObjeto)
    {
        Scene escena = SceneManager.GetActiveScene();

        Type tipo = BuscarTipo(tipoNombre);
        if (tipo != null)
        {
            foreach (Transform t in TodosLosTransforms(escena, null))
            {
                if (t.GetComponent(tipo) != null) return t.gameObject;
            }
        }

        foreach (Transform t in TodosLosTransforms(escena, null))
        {
            if (t.name == nombreObjeto) return t.gameObject;
        }
        return null;
    }

    /// <summary>
    /// Localiza un MonoBehaviour por nombre sin depender de él en tiempo de compilación.
    /// </summary>
    private static Type BuscarTipo(string nombre)
    {
        foreach (Type t in TypeCache.GetTypesDerivedFrom<MonoBehaviour>())
        {
            if (t.Name == nombre) return t;
        }
        return null;
    }

    private static Bounds LimitesMundo(GameObject go)
    {
        bool primero = true;
        Bounds b = new Bounds(go.transform.position, Vector3.zero);

        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (primero) { b = r.bounds; primero = false; }
            else b.Encapsulate(r.bounds);
        }

        if (primero)
        {
            foreach (Collider c in go.GetComponentsInChildren<Collider>())
            {
                if (primero) { b = c.bounds; primero = false; }
                else b.Encapsulate(c.bounds);
            }
        }

        return b;
    }

    /// <summary>
    /// Mueve un objeto existente para que el centro de la base de su caja envolvente quede en "baseDestino".
    /// </summary>
    private static void PosicionarPorLimites(GameObject go, Vector3 baseDestino, string accion)
    {
        Bounds b = LimitesMundo(go);
        Vector3 baseActual = new Vector3(b.center.x, b.min.y, b.center.z);

        Undo.RecordObject(go.transform, accion);
        go.transform.position += baseDestino - baseActual;
    }

    // =====================================================================
    // Materiales generados (se guardan como assets para que persistan con la escena)
    // =====================================================================

    private Material Mat(string clave, Color color)
    {
        Material m;
        if (cacheMateriales.TryGetValue(clave, out m) && m != null) return m;

        AsegurarCarpeta(CarpetaMateriales);
        string ruta = CarpetaMateriales + "/FG_" + clave + ".mat";

        m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(ShaderPorDefecto());
            m.color = color;
            AssetDatabase.CreateAsset(m, ruta);
        }

        cacheMateriales[clave] = m;
        return m;
    }

    /// <summary>
    /// Usa el shader del material por defecto del pipeline activo (Built-in o URP) leyéndolo de un cubo temporal.
    /// </summary>
    private Shader ShaderPorDefecto()
    {
        if (shaderCache != null) return shaderCache;

        GameObject temporal = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Renderer r = temporal.GetComponent<Renderer>();
        if (r != null && r.sharedMaterial != null)
        {
            shaderCache = r.sharedMaterial.shader;
        }
        UnityEngine.Object.DestroyImmediate(temporal);

        if (shaderCache == null) shaderCache = Shader.Find("Standard");
        return shaderCache;
    }

    private static void AsegurarCarpeta(string ruta)
    {
        string[] partes = ruta.Split('/');
        string actual = partes[0];
        for (int i = 1; i < partes.Length; i++)
        {
            string siguiente = actual + "/" + partes[i];
            if (!AssetDatabase.IsValidFolder(siguiente))
            {
                AssetDatabase.CreateFolder(actual, partes[i]);
            }
            actual = siguiente;
        }
    }
}
