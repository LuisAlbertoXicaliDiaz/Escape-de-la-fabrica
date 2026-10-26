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
        robot.transform.SetPositionAndRotation(new Vector3(1.6f, 0f, 0.4f), Quaternion.Euler(0, 200, 0));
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
        float a0 = 200f * Mathf.Deg2Rad;
        camara.transform.position = new Vector3(-1.2f + Mathf.Sin(a0) * 10.5f, 2.2f, 1.5f + Mathf.Cos(a0) * 10.5f);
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
