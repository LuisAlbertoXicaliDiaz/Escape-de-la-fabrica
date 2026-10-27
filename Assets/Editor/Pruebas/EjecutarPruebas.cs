using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Utilidades para probar Nivel_FabricaAmpliada desde la línea de comandos (Unity en modo batch):
///
///   Unity.exe -batchmode -projectPath . -executeMethod EjecutarPruebas.PruebaJugabilidad -pruebaFabrica -logFile prueba.log
///   Unity.exe -batchmode -projectPath . -executeMethod EjecutarPruebas.Capturas -quit -logFile capturas.log
///
/// La primera entra en Play Mode y ejecuta PruebaFabricaAmpliada (el código de salida es 0 si todo pasa).
/// La segunda renderiza vistas del nivel en Logs/CapturasNivel (carpeta ignorada por git) para revisar el aspecto.
/// </summary>
public static class EjecutarPruebas
{
    /// <summary>
    /// Hacia dónde mira la cara de R-01 (punto medio de los ojos respecto al centro del modelo) en el prefab,
    /// en el menú y en el nivel 1. Resultado en el log ([ROBOT]).
    /// </summary>
    public static void DiagnosticoRobot()
    {
        string Cara(GameObject raiz)
        {
            Transform ojoI = null, ojoD = null;
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) { if (t.name == "l_eye") ojoI = t; if (t.name == "r_eye") ojoD = t; }
            if (ojoI == null || ojoD == null) return "sin ojos";
            Bounds b = new Bounds(raiz.transform.position, Vector3.zero);
            foreach (var r in raiz.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            Vector3 cara = (ojoI.position + ojoD.position) / 2f - b.center; cara.y = 0f;
            Vector3 local = raiz.transform.InverseTransformDirection(cara.normalized);
            return "cara(mundo)=" + cara.normalized.ToString("F2") + " cara(local raíz)=" + local.ToString("F2") + " forward=" + raiz.transform.forward.ToString("F2")
                   + " rotY=" + raiz.transform.eulerAngles.y.ToString("F0");
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RobotSphere/Assets/Prefab/robotSphere.prefab");
        var inst = (GameObject)Object.Instantiate(prefab);
        Debug.Log("[ROBOT] prefab: " + Cara(inst));
        Object.DestroyImmediate(inst);
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.EscenaMenu);
        var menu = GameObject.Find("R01_Menu");
        var cam = Camera.main;
        Vector3 aCam = cam.transform.position - menu.transform.position; aCam.y = 0;
        Debug.Log("[ROBOT] menú: " + Cara(menu) + " dirección a la cámara=" + aCam.normalized.ToString("F2"));
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
        var anim = GameObject.Find("Player").GetComponentInChildren<Animator>();
        Debug.Log("[ROBOT] jugador (modelo): " + Cara(anim.gameObject) + " forward del Player=" + GameObject.Find("Player").transform.forward.ToString("F2"));
    }

    /// <summary>Construye el nivel 2 dos veces y compara recuentos; también busca materiales rosas o vacíos.</summary>
    public static void IdempotenciaNucleo()
    {
        string Contar()
        {
            EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.EscenaNucleo);
            int rosas = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                    if (!(r is ParticleSystemRenderer) && (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader")) rosas++;
            return "objetos=" + Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length
                 + " enemigos=" + Object.FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None).Length
                 + " torretas=" + Object.FindObjectsByType<TorretaElectrica>(FindObjectsSortMode.None).Length
                 + " jefes=" + Object.FindObjectsByType<GuardianJefe>(FindObjectsSortMode.None).Length
                 + " checkpoints=" + Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length
                 + " renderers=" + Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length
                 + " luces=" + Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length
                 + " materialesRosas=" + rosas;
        }
        ConstructorFabricaAmpliada.ConstruirNucleo();
        string primera = Contar();
        ConstructorFabricaAmpliada.ConstruirNucleo();
        string segunda = Contar();
        Debug.Log("[IDEMPOTENCIA] primera: " + primera + " | segunda: " + segunda + " | " + (primera == segunda ? "IGUALES" : "DIFERENTES"));
    }

    /// <summary>Prueba del nivel 2: Unity.exe -batchmode -projectPath . -executeMethod EjecutarPruebas.PruebaNucleo -pruebaNucleo</summary>
    public static void PruebaNucleo()
    {
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.EscenaNucleo);
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    /// <summary>Capturas de la interfaz en Play Mode (ver CapturaInterfaz): ejecutar con -capturaInterfaz.</summary>
    public static void CapturaInterfaz()
    {
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.EscenaMenu);
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    /// <summary>Lista renderers y materiales del R-01 jugable y del menú (diagnóstico de estilos).</summary>
    public static void MaterialesRobot()
    {
        foreach (var escena in new[] { ConstructorFabricaAmpliada.EscenaNucleo, ConstructorFabricaAmpliada.EscenaMenu })
        {
            EditorSceneManager.OpenScene(escena);
            var ap = Object.FindAnyObjectByType<AparienciaRobot>();
            foreach (var r in ap.GetComponentsInChildren<Renderer>(true))
                Debug.Log("[MAT] " + System.IO.Path.GetFileNameWithoutExtension(escena) + " " + r.name + " -> " + string.Join(",", System.Array.ConvertAll(r.sharedMaterials, m => m != null ? m.name : "null")));
        }
    }

    public static void PruebaJugabilidad()
    {
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    /// <summary>
    /// Construye el nivel dos veces seguidas y compara el número de objetos de cada tipo:
    /// el constructor debe partir siempre de SampleScene y no acumular duplicados.
    /// </summary>
    public static void Idempotencia()
    {
        string Contar()
        {
            EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
            return "objetos=" + Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length
                 + " enemigos=" + Object.FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None).Length
                 + " torretas=" + Object.FindObjectsByType<TorretaElectrica>(FindObjectsSortMode.None).Length
                 + " checkpoints=" + Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length
                 + " gestores=" + Object.FindObjectsByType<ObjectiveManager>(FindObjectsSortMode.None).Length
                 + " jugadores=" + Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length;
        }
        ConstructorFabricaAmpliada.Construir();
        string primera = Contar();
        ConstructorFabricaAmpliada.Construir();
        string segunda = Contar();
        Debug.Log("[IDEMPOTENCIA] primera: " + primera + " | segunda: " + segunda + " | " + (primera == segunda ? "IGUALES" : "DIFERENTES"));
    }

    public static void Capturas()
    {
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
        string salida = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "CapturasNivel");
        Directory.CreateDirectory(salida);

        var camGO = new GameObject("CamCaptura");
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = 60; cam.farClipPlane = 1500; cam.nearClipPlane = 0.1f;
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;

        void Foto(string nombre, Vector3 pos, Vector3 mirar)
        {
            cam.transform.position = pos; cam.transform.LookAt(mirar);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(salida, nombre + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        Foto("01_almacen", new Vector3(-18, 3.2f, 26), new Vector3(-40, 1.5f, 45));
        Foto("02_almacen_secreto", new Vector3(-50, 2.5f, 51), new Vector3(-57, 2f, 44));
        Foto("03_pasillos", new Vector3(-50, 3f, 64), new Vector3(-20, 1.5f, 66));
        Foto("04_calderas", new Vector3(-20, 3.5f, 73), new Vector3(-42, 2f, 98));
        Foto("05_laboratorio_sala1", new Vector3(17.5f, 3.2f, 50), new Vector3(30, 1.5f, 64));
        Foto("06_laboratorio_sala2", new Vector3(38, 3.2f, 43), new Vector3(50, 1, 64));
        Foto("07_muelle", new Vector3(0, 3.2f, 82), new Vector3(20, 2f, 110));
        Foto("08_pasillo_final", new Vector3(20, 3f, 101), new Vector3(20, 3f, 131));
        Foto("09_ruta_elevada", new Vector3(5, 4f, 88), new Vector3(-10, 3f, 112));
        Foto("10_acceso_hub", new Vector3(8, 3f, 52), new Vector3(-15, 2f, 64));

        // Primeros planos de los enemigos (el dron se eleva a su altura de vuelo, como haría el NavMeshAgent).
        void Retrato(string nombreObjeto, string foto, float elevar, Vector3 desde, float alturaMirada)
        {
            var go = GameObject.Find(nombreObjeto);
            if (go == null) { Debug.LogWarning("[CAPTURAS] No existe " + nombreObjeto); return; }
            go.transform.position += Vector3.up * elevar;
            Vector3 c = go.transform.position + Vector3.up * alturaMirada;
            Foto(foto, c + go.transform.TransformDirection(desde), c);
        }
        Retrato("Dron_Almacen", "11_dron_frente", 2.2f, new Vector3(1.6f, 0.6f, 2.6f), 0f);
        Retrato("Dron_Calderas", "12_dron_lado", 2.2f, new Vector3(-2.8f, 1.2f, -0.6f), 0f);
        Retrato("Centinela_Muelle", "13_centinela", 0f, new Vector3(2.4f, 1.0f, 3.6f), 1.3f);
        Retrato("Torreta_Laboratorio", "14_torreta", 0f, new Vector3(-2.6f, 1.2f, -2.8f), 1.8f);

        // Zonas de la expansión.
        Foto("15_almacen_automatizado", new Vector3(-19, 4f, -38), new Vector3(-40, 1.5f, -5));
        Foto("16_generadores", new Vector3(60, 4f, 33), new Vector3(90, 2f, 60));
        Foto("17_fundicion", new Vector3(50, 4.5f, 84), new Vector3(78, 2f, 118));
        Foto("18_pasarela_fundicion", new Vector3(101.5f, 4.6f, 99.5f), new Vector3(101.5f, 3f, 125));
        Foto("19_centro_seguridad", new Vector3(-20, 4f, 113), new Vector3(-38, 2f, 146));
        Foto("20_sector_exterior", new Vector3(20, 4.5f, 133), new Vector3(28, 2f, 175));
        Foto("21_salida_norte", new Vector3(28, 3.5f, 172), new Vector3(40, 3f, 191));

        cam.orthographic = true; cam.orthographicSize = 122; cam.aspect = 1280f / 720f;
        cam.transform.SetPositionAndRotation(new Vector3(20, 200, 75), Quaternion.Euler(90, 0, 0));
        Foto("00_planta", new Vector3(20, 200, 75), new Vector3(20, 0, 75.01f));
        Object.DestroyImmediate(camGO);
        Debug.Log("[CAPTURAS] Guardadas en " + salida);
    }
    /// <summary>Capturas del nivel 2 (Núcleo) en Logs/CapturasNucleo.</summary>
    public static void CapturasNucleo()
    {
        string salida = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "CapturasNucleo");
        Directory.CreateDirectory(salida);
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.EscenaNucleo);
        var rt = new RenderTexture(1600, 900, 24) { hideFlags = HideFlags.DontSave };
        var cam = new GameObject("CamCaptura").AddComponent<Camera>();
        cam.fieldOfView = 60; cam.farClipPlane = 800; cam.nearClipPlane = 0.05f;
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        cam.targetTexture = rt;
        void Foto(string nombre, Vector3 pos, Vector3 mirar)
        {
            cam.transform.position = pos; cam.transform.LookAt(mirar);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(salida, nombre + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        Foto("01_patio", new Vector3(0, 4f, 3), new Vector3(0, 2f, 40));
        Foto("02_almacen", new Vector3(-48, 4f, 8), new Vector3(-85, 2f, 45));
        Foto("03_electrico", new Vector3(50, 5f, 6), new Vector3(85, 1.5f, 35));
        Foto("04_produccion", new Vector3(0, 5f, 64), new Vector3(0, 1.5f, 115));
        Foto("05_seguridad", new Vector3(-70, 4.5f, 64), new Vector3(-80, 1.5f, 115));
        Foto("06_ensamblaje", new Vector3(50, 5f, 92), new Vector3(90, 2f, 150));
        Foto("07_nucleo", new Vector3(0, 5f, 134), new Vector3(0, 2f, 170));
        Foto("08_escape", new Vector3(0, 4f, 192), new Vector3(0, 2.5f, 220));
        // Plano general sin techos.
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == "Techos") t.gameObject.SetActive(false);
        Foto("00_plano", new Vector3(0, 260f, 70), new Vector3(0, 0, 110));
        Foto("00_plano_oblicuo", new Vector3(0, 140f, -90), new Vector3(0, 0, 100));
        Debug.Log("[CAPTURAS] Guardadas en " + salida);
    }

    /// <summary>
    /// Capturas de los objetos de misión, el interruptor, la etapa final, el portón de salida y el complejo
    /// industrial, con postprocesado. Se guardan en Logs/CapturasFinal.
    /// </summary>
    public static void CapturasFinal()
    {
        string salida = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "CapturasFinal");
        Directory.CreateDirectory(salida);
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
        var rt = new RenderTexture(1600, 900, 24) { hideFlags = HideFlags.DontSave };
        var cam = new GameObject("CamCaptura").AddComponent<Camera>();
        cam.fieldOfView = 60; cam.farClipPlane = 1500; cam.nearClipPlane = 0.05f;
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        cam.targetTexture = rt;
        void Foto(string nombre, Vector3 pos, Vector3 mirar)
        {
            cam.transform.position = pos; cam.transform.LookAt(mirar);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(salida, nombre + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        Foto("01_interruptor", new Vector3(-9.5f, 2.2f, 55.5f), new Vector3(-13, 0.6f, 58));
        Foto("02_tarjeta_cerca", new Vector3(-41.5f, 2.3f, 52.5f), new Vector3(-44, 1.5f, 55));
        Foto("03_tarjeta_lejos", new Vector3(-24, 3f, 40), new Vector3(-44, 1.5f, 55));
        Foto("04_bateria", new Vector3(-28.5f, 1.8f, 36), new Vector3(-31, 1f, 38));
        Foto("05_etapa_final_entrada", new Vector3(20, 4f, 133), new Vector3(30, 2f, 165));
        Foto("06_etapa_final_medio", new Vector3(5, 4f, 150), new Vector3(45, 2f, 175));
        Foto("07_porton_salida", new Vector3(40, 3f, 176), new Vector3(40, 4f, 191));
        Foto("08_vista_desde_salida", new Vector3(40, 3f, 186), new Vector3(30, 8f, 240));
        Foto("09_complejo_este", new Vector3(104, 26f, 60), new Vector3(150, 8f, 80));
        Foto("10_complejo_oeste", new Vector3(-54, 26f, 140), new Vector3(-145, 8f, 150));
        Foto("11_complejo_sur", new Vector3(10, 26f, -38), new Vector3(35, 6f, -88));
        Foto("14_tarjeta_pasillo", new Vector3(-31, 2.5f, 54), new Vector3(-44, 1.6f, 55));
        Foto("12_fabrica_moderna_norte", new Vector3(80, 10f, 195), new Vector3(110, 5f, 228));
        // Portón abierto: se simula la apertura moviendo la compuerta a su posición final.
        var porton = GameObject.Find("Porton_Salida");
        if (porton != null)
        {
            porton.transform.position += Vector3.up * 6.06f;
            Foto("13_porton_abierto", new Vector3(40, 3f, 182), new Vector3(40, 3f, 200));
        }
        cam.orthographic = true; cam.orthographicSize = 190; cam.aspect = 1600f / 900f;
        cam.transform.SetPositionAndRotation(new Vector3(20, 300, 90), Quaternion.Euler(90, 0, 0));
        Foto("00_planta_complejo", new Vector3(20, 300, 90), new Vector3(20, 0, 90.01f));
        Debug.Log("[CAPTURAS] Guardadas en " + salida);
    }

    /// <summary>
    /// Capturas con postprocesado del cielo, la iluminación, el menú principal (con su interfaz) y el menú de pausa.
    /// Las interfaces se construyen invocando su Awake y se dibujan sobre la cámara de captura.
    /// </summary>
    public static void CapturasAmbiente()
    {
        string salida = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "CapturasAmbiente");
        Directory.CreateDirectory(salida);
        var rt = new RenderTexture(1600, 900, 24) { hideFlags = HideFlags.DontSave }; // sobrevive al cambio de escena

        Camera NuevaCamara()
        {
            var cam = new GameObject("CamCaptura").AddComponent<Camera>();
            cam.fieldOfView = 60; cam.farClipPlane = 1500; cam.nearClipPlane = 0.1f;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.targetTexture = rt;
            return cam;
        }
        void Guardar(Camera cam, string nombre)
        {
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(salida, nombre + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        void Interfaz(MonoBehaviour comp, Camera cam)
        {
            comp.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(comp, null);
            foreach (var c in comp.GetComponentsInChildren<Canvas>(true))
            {
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.5f;
            }
        }

        // Nivel.
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
        var cam1 = NuevaCamara();
        void Foto(string nombre, Vector3 pos, Vector3 mirar) { cam1.transform.position = pos; cam1.transform.LookAt(mirar); Guardar(cam1, nombre); }
        Foto("01_exterior_norte", new Vector3(20, 3.5f, 140), new Vector3(30, 8f, 200));
        Foto("02_exterior_salida", new Vector3(28, 3f, 168), new Vector3(42, 5f, 210));
        Foto("03_muelle_porton", new Vector3(20, 3f, 112), new Vector3(20, 5f, 140));
        Foto("04_cielo_oeste", new Vector3(20, 3f, 160), new Vector3(-40, 12f, 170));
        Foto("05_cielo_sur", new Vector3(30, 3f, 170), new Vector3(30, 10f, 100));
        Foto("06_taller_inicio", new Vector3(0, 3f, 2), new Vector3(0, 2f, 30));
        Foto("07_almacen", new Vector3(-18, 3.2f, 26), new Vector3(-40, 1.5f, 45));
        Foto("08_calderas", new Vector3(-20, 3.5f, 73), new Vector3(-42, 2f, 98));
        Foto("09_fundicion", new Vector3(50, 4.5f, 84), new Vector3(78, 2f, 118));
        Foto("10_cielo_alto", new Vector3(20, 3f, 160), new Vector3(25, 60f, 200));
        var pausa = Object.FindAnyObjectByType<MenuPausa>();
        Interfaz(pausa, cam1);
        ((GameObject)typeof(MenuPausa).GetField("raiz", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(pausa)).SetActive(true);
        typeof(MenuPausa).GetMethod("MostrarPrincipal", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(pausa, null);
        Foto("11_menu_pausa", new Vector3(0, 3f, 2), new Vector3(0, 2f, 30));

        // Menú principal.
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.EscenaMenu);
        var camMenu = Camera.main;
        camMenu.targetTexture = rt;
        Guardar(camMenu, "12_menu_fondo");
        Interfaz(Object.FindAnyObjectByType<MenuPrincipal>(), camMenu);
        var anim = GameObject.Find("R01_Menu").GetComponentInChildren<Animator>();
        anim.Rebind(); anim.SetBool("Open_Anim", true);
        for (int i = 0; i < 40; i++) anim.Update(0.1f); // simula la animación de apertura en el editor
        Guardar(camMenu, "13_menu_principal");
        // Un primer plano de R-01 con cada estilo (se restaura la preferencia guardada al terminar).
        var ap = Object.FindAnyObjectByType<AparienciaRobot>();
        int previo = Ajustes.Estilo;
        var camRobot = NuevaCamara();
        camRobot.fieldOfView = 35;
        Vector3 centroRobot = ap.transform.position + Vector3.up * 1.2f;
        camRobot.transform.position = centroRobot + ap.transform.forward * 4.2f + Vector3.up * 0.5f;
        camRobot.transform.LookAt(centroRobot);
        for (int i = 0; i < ap.Cantidad; i++)
        {
            Ajustes.Estilo = i; ap.Aplicar();
            Guardar(camRobot, "14_estilo_" + i + "_" + ap.Nombre(i));
        }
        Ajustes.Estilo = previo;
        camMenu.targetTexture = null;
        Debug.Log("[CAPTURAS] Guardadas en " + salida);
    }
}
