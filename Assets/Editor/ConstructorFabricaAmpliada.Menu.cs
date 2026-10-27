using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Construye la escena "MenuPrincipal" (parte del constructor): un diorama al atardecer con R-01 y un dron
/// de vigilancia flotando, una cámara que orbita despacio, música del menú y la interfaz de MenuPrincipal.
/// Menú: Escape de la Fabrica > Construir Menú Principal
/// Deja el orden de Build Settings: MenuPrincipal, Nivel_FabricaAmpliada, Nivel_SalaMantenimiento, SampleScene.
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    public const string EscenaMenu = "Assets/Scenes/MenuPrincipal.unity";
    const string PrefabRobot = "Assets/RobotSphere/Assets/Prefab/robotSphere.prefab";

    [MenuItem("Escape de la Fabrica/Construir Menú Principal")]
    static void MenuDesdeMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ConstruirMenu();
    }

    /// <summary>Construye el nivel y el menú (para la línea de comandos).</summary>
    public static void ConstruirTodo()
    {
        Construir();
        ConstruirMenu();
    }

    public static void ConstruirMenu()
    {
        CrearMateriales();
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var camara = Camera.main;
        if (camara.GetComponent<UniversalAdditionalCameraData>() == null) camara.gameObject.AddComponent<UniversalAdditionalCameraData>();
        camara.fieldOfView = 50f;
        camara.nearClipPlane = 0.1f;
        var volumen = new GameObject("Global Volume").AddComponent<Volume>();
        volumen.isGlobal = true;

        AplicarCieloYLuz(escena, 1.5f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = ColorBruma;
        RenderSettings.fogStartDistance = 30f;
        RenderSettings.fogEndDistance = 260f;
        foreach (var luz in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (luz.type == LightType.Directional) luz.shadows = LightShadows.Soft;

        // ---- Diorama: el patio de la fábrica al atardecer. R-01 mira hacia la cámara con el sol a su espalda.
        var dio = C.Grupo(null, "Diorama");
        string[] suelos = { "Ground_Tile_50x50m_1", "Ground_Tile_50x50m_2", "Ground_Tile_50x50m_3" };
        int s = 0;
        for (float x = -75; x <= 75; x += 50)
            for (float z = -50; z <= 150; z += 50)
                C.Colocar("Industrial_Zone_Tiles_And_Walls/" + suelos[s++ % suelos.Length], dio, 0, new Vector3(x, 0, z), new Vector3(0.5f, 1f, 0.5f));

        C.Colocar(C.Old("Factory_Old_Smokestack"), dio, 0, new Vector3(-22, 0, 46), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Silo_Big_1_Composed"), dio, 0, new Vector3(34, 0, 14), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Silo_Small_1"), dio, 0, new Vector3(-30, 0, 30), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Electric_Pillar_Set"), dio, 90, new Vector3(-6, 0, 70), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), dio, 70, new Vector3(16, 0, 10), new Vector3(0.5f, 0, 0.5f));
        string[] colores = { "Container_01_Red", "Container_01_Blue_Yellow", "Container_01_Gray", "Container_01_Yellow" };
        C.Colocar(C.Prop(colores[0]), dio, 75, new Vector3(-10, 0, 9), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop(colores[1]), dio, 80, new Vector3(-10.3f, 5.16f, 9.4f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop(colores[2]), dio, 95, new Vector3(-16, 0, 15), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop(colores[3]), dio, 10, new Vector3(-6, 0, 22), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cable_Spool"), dio, 0, new Vector3(-3.6f, 0, 2.2f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Support_Bars_Pile"), dio, 30, new Vector3(4.5f, 0, 5.5f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Road_Blocker_03"), dio, -20, new Vector3(-1.5f, 0, 5.5f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Small"), dio, 0, new Vector3(1.2f, 0, -1.6f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Small"), dio, 40, new Vector3(-2.2f, 0, -2.4f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Concrete_Pipe_Hirizontal_10m"), dio, 70, new Vector3(13, 0, 2), new Vector3(0.5f, 0, 0.5f));
        C.Colocar("Industrial_Zone_Canal/Canal_Support_Arc", dio, 0, new Vector3(0, 0, 40), new Vector3(0.5f, 0, 0.5f));
        foreach (var col in dio.GetComponentsInChildren<Collider>()) col.enabled = false;

        // ---- R-01 (modelo del jugador, sin control) y un dron de vigilancia de adorno.
        var robotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRobot);
        var robot = (GameObject)PrefabUtility.InstantiatePrefab(robotPrefab);
        robot.name = "R01_Menu";
        robot.transform.localScale = Vector3.one * 20f; // la misma escala que tiene en las escenas de juego
        // R-01 mira a la cámara (posición inicial de la órbita) en tres cuartos; su cara es el +Z local del modelo.
        Vector3 posRobot = new Vector3(1.6f, 0f, 0.4f), aCamara = PosicionOrbitaMenu() - posRobot;
        robot.transform.SetPositionAndRotation(posRobot, Quaternion.Euler(0, Mathf.Atan2(aCamara.x, aCamara.z) * Mathf.Rad2Deg + 15f, 0));
        foreach (var demo in robot.GetComponentsInChildren<RobotFreeAnim>(true)) demo.enabled = false;
        var bRobot = C.Medir(robot);
        robot.transform.position += Vector3.up * (0f - bRobot.min.y);
        C.Informe.Add("Menú: R-01 mide " + bRobot.size.y.ToString("F2") + " m de alto.");

        var dron = Dron(C.Grupo(null, "Decorado_Dron"), "Dron_Menu", new Vector3(-0.6f, 2.3f, 1.8f), new Transform[0]);
        Object.DestroyImmediate(dron.GetComponent<VisualDron>());
        Object.DestroyImmediate(dron.GetComponent<ModeloEnemigoAnimado>());
        Object.DestroyImmediate(dron.GetComponent<EnemigoPatrulla>());
        var animDron = dron.GetComponentInChildren<Animation>();
        if (animDron != null)
        {
            // Sin IA, el modelo reproduce en bucle su animación de mirar alrededor.
            animDron.clip = animDron.GetClip("Rig|Look");
            animDron.playAutomatically = true;
            animDron.wrapMode = WrapMode.Loop;
        }
        Object.DestroyImmediate(dron.GetComponent<VisionEnemigo>());
        Object.DestroyImmediate(dron.GetComponent<NavMeshAgent>());
        foreach (var col in dron.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
        dron.transform.rotation = Quaternion.Euler(0, 160, 0);
        var flotar = dron.AddComponent<AnimacionDecorativa>();
        Set(flotar, "amplitud", 0.18f);
        Set(flotar, "balanceo", 5f);
        foreach (Transform t in dron.GetComponentsInChildren<Transform>())
        {
            if (t.name != "Rotor") continue;
            var giro = t.gameObject.AddComponent<AnimacionDecorativa>();
            Set(giro, "amplitud", 0f);
            Set(giro, "balanceo", 0f);
            Set(giro, "giroGrados", 1100f);
        }

        // Luces de relleno: cálida sobre R-01 y contraluz cian.
        var luces = C.Grupo(null, "Luces");
        C.Luz(luces, "Luz_Calida", new Vector3(3.5f, 3f, -2.5f), new Color(1f, 0.72f, 0.45f), 3f, 9f);
        C.Luz(luces, "Contraluz_Cian", new Vector3(0.5f, 2.2f, 3.5f), new Color(0.3f, 0.85f, 1f), 4f, 7f);
        C.Luz(luces, "Luz_Contenedores", new Vector3(-7, 4, 5), new Color(1f, 0.55f, 0.3f), 3f, 12f);

        // Polvo flotando delante de la cámara.
        PolvoZona(C.Grupo(null, "Polvo"), "Polvo_Menu", new Vector3(0, 2f, 0), new Vector3(16, 4, 16), 14f);

        // ---- Cámara, sistemas y música.
        var orbita = camara.gameObject.AddComponent<CamaraMenu>();
        Set(orbita, "centro", new Vector3(-1.2f, 0f, 1.5f));
        Set(orbita, "radio", 10.5f);
        Set(orbita, "altura", 2.2f);
        Set(orbita, "anguloInicial", 200f);
        Set(orbita, "amplitudArco", 18f);
        Set(orbita, "velocidadGrados", 5f);
        Set(orbita, "desplazamientoMirada", new Vector3(0f, 2.4f, 0f));
        // Posición inicial = la de la órbita en t = 0 (así la vista del editor coincide con la del juego).
        camara.transform.position = PosicionOrbitaMenu();
        camara.transform.LookAt(new Vector3(-1.2f, 2.4f, 1.5f));

        var menu = new GameObject("Menu");
        var menuPrincipal = menu.AddComponent<MenuPrincipal>();
        Set(menuPrincipal, "robot", robot.GetComponentInChildren<Animator>(true));
        Set(menuPrincipal, "apariencia", ConfigurarAparienciaRobot(robot));
        menu.AddComponent<FundidoInicial>();
        var musica = new GameObject("Musica").AddComponent<ReproductorMusica>();
        Set(musica, "pistaInicial", (int)MusicaProcedural.Pista.Menu);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena, EscenaMenu);
        OrdenarBuildSettings();
        C.Informe.Add("Escena guardada: " + EscenaMenu);
        Debug.Log("[ConstructorMenu] " + string.Join("\n", C.Informe));
    }

    static Vector3 PosicionOrbitaMenu()
    {
        float a0 = 200f * Mathf.Deg2Rad;
        return new Vector3(-1.2f + Mathf.Sin(a0) * 10.5f, 2.2f, 1.5f + Mathf.Cos(a0) * 10.5f);
    }

    /// <summary>
    /// Actualiza el menú existente sin reconstruirlo (conserva los cambios hechos a mano en la escena): vuelve a
    /// configurar los estilos del R-01 del decorado y genera las vistas previas de los niveles.
    /// Menú: Escape de la Fabrica > Actualizar Menú (estilos y vistas previas)
    /// </summary>
    [MenuItem("Escape de la Fabrica/Actualizar Menú (estilos y vistas previas)")]
    public static void ActualizarMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GenerarVistasPrevias();
        var escena = EditorSceneManager.OpenScene(EscenaMenu, OpenSceneMode.Single);
        var menu = Object.FindAnyObjectByType<MenuPrincipal>();
        var robot = GameObject.Find("R01_Menu");
        if (menu == null || robot == null) throw new System.Exception("La escena del menú no tiene MenuPrincipal o R01_Menu");
        Set(menu, "apariencia", ConfigurarAparienciaRobot(robot));
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[ConstructorMenu] Menú actualizado. " + string.Join("\n", C.Informe));
    }

    const string CarpetaVistas = "Assets/Escape_Fabrica_Generado/Resources/Previews";

    /// <summary>Fotografía cada nivel desde un punto representativo y guarda la imagen como Sprite (Resources/Previews).</summary>
    static void GenerarVistasPrevias()
    {
        CrearCarpeta(CarpetaVistas);
        var vistas = new[]
        {
            (Escena, "Nivel1", new Vector3(20, 4.5f, 133), new Vector3(28, 2f, 175)),
            (EscenaNucleo, "Nivel2", new Vector3(50, 5f, 6), new Vector3(85, 1.5f, 35)),
        };
        foreach (var (escena, nombre, desde, hacia) in vistas)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(escena) == null) continue;
            EditorSceneManager.OpenScene(escena, OpenSceneMode.Single);
            var rt = new RenderTexture(768, 432, 24) { hideFlags = HideFlags.DontSave };
            var cam = new GameObject("CamVistaPrevia").AddComponent<Camera>();
            cam.fieldOfView = 60; cam.farClipPlane = 800; cam.nearClipPlane = 0.05f;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.targetTexture = rt;
            cam.transform.position = desde; cam.transform.LookAt(hacia);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = null;
            string ruta = CarpetaVistas + "/" + nombre + ".png";
            System.IO.File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(cam.gameObject);
            rt.Release();
            AssetDatabase.ImportAsset(ruta);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            C.Informe.Add("Vista previa: " + ruta);
        }
    }

    /// <summary>Deja las escenas del juego en orden: menú, nivel ampliado, sala de mantenimiento y SampleScene.</summary>
    internal static void OrdenarBuildSettings()
    {
        string[] orden = { EscenaMenu, Escena, EscenaNucleo, "Assets/Scenes/Nivel_SalaMantenimiento.unity", "Assets/Scenes/SampleScene.unity" };
        var actuales = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        var nueva = new List<EditorBuildSettingsScene>();
        foreach (var ruta in orden)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ruta) == null) continue;
            actuales.RemoveAll(e => e.path == ruta);
            nueva.Add(new EditorBuildSettingsScene(ruta, true));
        }
        nueva.AddRange(actuales);
        EditorBuildSettings.scenes = nueva.ToArray();
    }
}
