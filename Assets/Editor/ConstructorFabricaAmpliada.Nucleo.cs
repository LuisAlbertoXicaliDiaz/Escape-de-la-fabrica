using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Construye el nivel 2, "Nivel_Nucleo": el Núcleo de la Fábrica con el jefe GUARDIAN-01 (parte del constructor).
/// Menú: Escape de la Fabrica > Construir Nivel 2 (Núcleo)
///
/// Parte de una copia de SampleScene (jugador, cámara, HUD, victoria, zona de caída) y reutiliza los sistemas y
/// piezas del nivel 1. Recorrido (R-01 avanza hacia +Z; interior x -25..25):
///   A. Acceso de servicio      z   0..20   inicio, registro de historia
///   B. Sala de refrigeración   z  20..60   3 condensadores (pulso), vapor, placas electrificadas, dron
///   C. Pasarelas del reactor   z  60..110  pasarela elevada con un salto, suelo electrificado, 2 torretas,
///                                           centinela; la llave del núcleo al final de la pasarela
///   D. Cámara del núcleo       z 110..160  combate contra GUARDIAN-01, consola del reactor y compuerta de salida
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    public const string EscenaNucleo = "Assets/Scenes/Nivel_Nucleo.unity";

    [MenuItem("Escape de la Fabrica/Construir Nivel 2 (Núcleo)")]
    static void NucleoDesdeMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorUtility.DisplayDialog("Construir Nivel 2", "Se creará (o se reemplazará) " + EscenaNucleo + ".\n\nLas demás escenas no se modifican.",
                "Construir", "Cancelar")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ConstruirNucleo();
    }

    public static void ConstruirNucleo()
    {
        C.Informe.Clear();
        excluirNavMesh.Clear();
        Scene escena = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(escena, EscenaNucleo, false)) throw new System.Exception("No se pudo guardar " + EscenaNucleo);
        escena = SceneManager.GetActiveScene();

        // Del prototipo solo se conservan los sistemas (jugador, cámara, luz, volumen, HUD, salida, caída).
        foreach (var go in escena.GetRootGameObjects())
            if (System.Array.IndexOf(new[] { "Player", "Main Camera", "Directional Light", "Global Volume", "GestorNivel", "Exit", "ZonaCaida" }, go.name) < 0
                && go.GetComponentInChildren<VictoryScreen>(true) == null)
            {
                C.Informe.Add("Nivel 2: se quita del prototipo " + go.name);
                Object.DestroyImmediate(go);
            }

        CrearMateriales();
        var nivel = new GameObject("Nivel_Nucleo").transform;
        raizJuego = C.Grupo(nivel, "Jugabilidad");

        NucleoEstructura(C.Grupo(nivel, "Estructura"));
        NucleoDecoracion(C.Grupo(nivel, "Decoracion"));
        var refrigeracion = NucleoRefrigeracion(C.Grupo(nivel, "B_Refrigeracion"));
        NucleoAcceso(C.Grupo(nivel, "A_Acceso"));
        var pasarelas = NucleoPasarelas(C.Grupo(nivel, "C_Pasarelas"));
        var camara = NucleoCamara(C.Grupo(nivel, "D_Camara_Nucleo"));

        HornearNavMesh(escena, nivel);
        NucleoEnemigos(C.Grupo(nivel, "Enemigos"), refrigeracion, pasarelas, camara);
        NucleoSistemas(escena);
        NucleoAmbiente(escena, nivel);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        OrdenarBuildSettings();
        C.Informe.Add("Escena guardada: " + EscenaNucleo);
        Debug.Log("[ConstructorNucleo] " + string.Join("\n", C.Informe));
    }

    // =====================================================================
    // Estructura: suelo, muros, tabiques con huecos y techo
    // =====================================================================

    static void NucleoEstructura(Transform g)
    {
        string[] suelos = { "Ground_Tile_50x50m_2", "Ground_Tile_50x50m_1", "Ground_Tile_50x50m_3" };
        int i = 0;
        foreach (float z in new[] { 25f, 75f, 125f, 175f })
            C.Colocar("Industrial_Zone_Tiles_And_Walls/" + suelos[i++ % suelos.Length], g, 0, new Vector3(0, 0, z), new Vector3(0.5f, 1f, 0.5f));

        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(-25, 0, -0.5f), new Vector3(25, 0, -0.5f));
        LineaMuros(muros, new Vector3(-25.5f, 0, 0), new Vector3(-25.5f, 0, 160));
        LineaMuros(muros, new Vector3(25.5f, 0, 0), new Vector3(25.5f, 0, 160));
        foreach (float z in new[] { 20f, 60f, 110f, 160f })
            LineaMuros(muros, new Vector3(-25, 0, z + 0.5f), new Vector3(25, 0, z + 0.5f), new[] { 0f });

        // Techo completo salvo un lucernario sobre el reactor (columna de luz en la cámara del núcleo).
        var techo = C.Grupo(g, "Techo");
        for (float x = -20; x <= 20; x += 10)
            for (float z = 5; z < 160; z += 10)
                if (!(Mathf.Abs(x) < 1f && (z == 135f || z == 145f)))
                    C.Colocar(C.Old("Factory_Old_Roof_Tile"), techo, 0, new Vector3(x, C.AltoMuro, z), new Vector3(0.5f, 0, 0.5f));
    }

    /// <summary>Tuberías a lo largo de los muros, cuadros eléctricos y maquinaria en las esquinas (sin estorbar el paso).</summary>
    static void NucleoDecoracion(Transform g)
    {
        var tub = C.Grupo(g, "Tuberias_Muro");
        foreach (float x in new[] { -24.3f, 24.3f })
            for (float z = 5; z < 160; z += 10)
            {
                if (Mathf.Abs(z - 140f) < 1f) continue;
                SinColliders(C.Colocar(C.Prop("Pipe_Tile_Long"), tub, 90, new Vector3(x, 5.6f, z), new Vector3(0.5f, 0.5f, 0.5f), null, 0.35f));
            }
        foreach (var (pos, rot) in new[] { (new Vector3(-25, 0.3f, 14f), 90f), (new Vector3(25, 0.3f, 36f), -90f), (new Vector3(-25, 0.3f, 96f), 90f), (new Vector3(25, 0.3f, 128f), -90f) })
            SinColliders(C.Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Small_Room_Electric_Props", g, rot, pos,
                                   new Vector3(rot > 0 ? 0f : 1f, 0, 0.5f), "Cuadro_Electrico"));
        var maq = C.Grupo(g, "Maquinaria");
        foreach (var p in new[] { new Vector3(-21, 0, 3.5f), new Vector3(21, 0, 3.5f), new Vector3(-21, 0, 156.5f), new Vector3(21, 0, 156.5f) })
            Kenney("machine_generatorLarge", maq, "Generador_Nucleo", p, 0f, Vector3.one * 3f);
        foreach (Transform t in maq)
        {
            Bounds b = C.Medir(t.gameObject);
            var caja = t.gameObject.AddComponent<BoxCollider>();
            caja.center = t.InverseTransformPoint(b.center);
            Vector3 s = t.lossyScale;
            caja.size = new Vector3(b.size.x / Mathf.Abs(s.x), b.size.y / Mathf.Abs(s.y), b.size.z / Mathf.Abs(s.z));
        }
    }

    // =====================================================================
    // A. Acceso de servicio
    // =====================================================================

    static void NucleoAcceso(Transform g)
    {
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(-6, 1.2f, 12), "Registro 08 — Núcleo de la fábrica",
            "La salida norte no lleva al exterior: baja al núcleo. Desde aquí se controla la demolición de toda la fábrica. " +
            "Para detenerla hay que restaurar la refrigeración, conseguir la llave del núcleo y apagar el reactor. " +
            "GUARDIAN-01 protege la cámara del reactor: su escudo solo cae unos segundos después de cada golpe.");
        C.Colocar(C.Prop("Container_01_Gray"), g, 90, new Vector3(-19, 0, 8), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Yellow"), g, 90, new Vector3(19, 0, 8), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cable_Spool"), g, 0, new Vector3(8, 0, 14), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Big"), g, 0, new Vector3(-3.5f, 0, 18f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Big"), g, 0, new Vector3(3.5f, 0, 18f), new Vector3(0.5f, 0, 0.5f));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(19, 6.3f, 8), "", ""); // sobre el contenedor
        C.Luz(g, "Luz_Acceso", new Vector3(0, 6.5f, 8), new Color(1f, 0.65f, 0.35f), 4f, 16f);
        C.Luz(g, "Luz_Paso_Refrigeracion", new Vector3(0, 6f, 18.5f), new Color(0.35f, 0.9f, 1f), 3f, 9f);
    }

    // =====================================================================
    // B. Sala de refrigeración: condensadores, vapor y placas
    // =====================================================================

    static Transform[] NucleoRefrigeracion(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Refrigeracion", new Vector3(0, 0, 23), 0);
        var condensadores = new[]
        {
            Nodo(g, "Condensador_1", new Vector3(-17, 0, 34)),
            Nodo(g, "Condensador_2", new Vector3(17, 0, 46)),
            Nodo(g, "Condensador_3", new Vector3(-6, 0, 54)),
        };
        foreach (var n in condensadores) { Set(n, "objetivo", "refrigeracion"); Set(n, "etiqueta", "Condensador"); }

        Ventila(g, "Vapor_Refrigeracion_1", new Vector3(0, 0, 30), 10f, 0f);
        Ventila(g, "Vapor_Refrigeracion_2", new Vector3(-12, 0, 42), 8f, 1.2f);
        SueloElectrico(g, "Placas_Condensador", new Vector3(15, 0, 46), new Vector2(10, 10));

        // Depósitos de refrigerante como cobertura frente al dron.
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), g, 0, new Vector3(6, 0, 38), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), g, 90, new Vector3(-17, 0, 50), new Vector3(0.5f, 0, 0.5f));
        ColliderDeMalla(C.Colocar(C.Prop("Silo_Small_1"), g, 0, new Vector3(18, 0, 28), new Vector3(0.5f, 0, 0.5f)));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-21, 1f, 57), "", "");

        // Compuerta hacia las pasarelas: se abre con la refrigeración restaurada.
        var puerta = Porton(g, "Compuerta_Refrigeracion", new Vector3(0, 0, 60.5f), 0f, -0.25f);
        var p = puerta.AddComponent<PuertaObjetivo>();
        Set(p, "objetivoRequerido", "refrigeracion");
        Set(p, "textoAbrir", "Abrir acceso a las pasarelas del reactor");
        Set(p, "textoBloqueada", "Bloqueada: restaura los 3 condensadores de refrigeración");

        foreach (var l in new[] { new Vector3(-12, 6f, 30), new Vector3(12, 6f, 30), new Vector3(-12, 6f, 50), new Vector3(12, 6f, 50) })
            C.Luz(g, "Luz_Refrigeracion", l, new Color(0.45f, 0.85f, 1f), 3f, 14f);
        return Puntos(g, "PatrullaDron_Refrigeracion",
            new Vector3(-20, 0, 26), new Vector3(20, 0, 24), new Vector3(10, 0, 56), new Vector3(-10, 0, 40));
    }

    // =====================================================================
    // C. Pasarelas del reactor
    // =====================================================================

    static Transform[] NucleoPasarelas(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Pasarelas", new Vector3(0, 0, 64), 0);
        // El suelo central se electrifica por ciclos: se cruza calculando el momento o por la pasarela.
        SueloElectrico(g, "Suelo_Reactor", new Vector3(0, 0, 85), new Vector2(30, 30));

        // Pasarela elevada al oeste: escalera, rellano, dos tramos con un salto de 1.5 m y plataforma final.
        var pas = C.Grupo(g, "Pasarela_Reactor");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", pas, 180, new Vector3(-19, 0, 68), new Vector3(0.5f, 0, 1), "Escalera_Pasarela");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", pas, 0, new Vector3(-19, 0, 73), new Vector3(0.5f, 0, 0.5f), "Rellano");
        Pasarela(pas, "Tramo_1", new Vector3(-19.5f, 2, 78), new Vector3(-19.5f, 2, 88), false, true);
        Pasarela(pas, "Tramo_2", new Vector3(-19.5f, 2, 89.5f), new Vector3(-19.5f, 2, 99.5f), false, true);
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", pas, 0, new Vector3(-19, 0, 104.5f), new Vector3(0.5f, 0, 0.5f), "Plataforma_Llave");
        var llave = CrearRecogible(raizJuego, Recogible.TipoRecogible.Tarjeta, new Vector3(-19, 3.2f, 106), "", "");
        Set(llave, "objetivo", "llave");
        llave.name = "Llave_Nucleo";
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(-21, 3.2f, 108.5f), "", "");

        // Columnas del reactor al este (silueta y cobertura frente a las torretas).
        foreach (float z in new[] { 72f, 98f })
            ColliderDeMalla(C.Colocar(C.Prop("Silo_Small_1"), g, 0, new Vector3(20, 0, z), new Vector3(0.5f, 0, 0.5f)));
        C.Colocar(C.Prop("Container_01_Red"), g, 0, new Vector3(8, 0, 103), new Vector3(0.5f, 0, 0.5f));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(4, 1f, 106), "", "");

        // Compuerta a la cámara del núcleo: necesita la llave.
        var puerta = Porton(g, "Compuerta_Nucleo", new Vector3(0, 0, 110.5f), 0f, -0.25f);
        var p = puerta.AddComponent<PuertaObjetivo>();
        Set(p, "objetivoRequerido", "llave");
        Set(p, "textoAbrir", "Abrir la cámara del núcleo");
        Set(p, "textoBloqueada", "Cámara del núcleo bloqueada: necesitas la llave del núcleo");

        foreach (var l in new[] { new Vector3(-19, 6.5f, 80), new Vector3(-19, 6.5f, 100), new Vector3(10, 6f, 75), new Vector3(10, 6f, 100) })
            C.Luz(g, "Luz_Pasarelas", l, new Color(1f, 0.45f, 0.25f), 3f, 14f);
        return Puntos(g, "PatrullaCentinela_Pasarelas",
            new Vector3(10, 0, 66), new Vector3(10, 0, 104), new Vector3(-6, 0, 104), new Vector3(-6, 0, 66));
    }

    // =====================================================================
    // D. Cámara del núcleo: arena del jefe, reactor, consola y salida
    // =====================================================================

    struct CamaraNucleo { public ZonaActivadora entrada; public CompuertaDeslizante salida; }

    static CamaraNucleo NucleoCamara(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Camara", new Vector3(0, 0, 113.5f), 0);

        // Reactor central: silo con anillos de energía y haz de luz por el lucernario.
        var reactor = C.Grupo(g, "Reactor");
        ColliderDeMalla(C.Colocar(C.Prop("Silo_Small_1"), reactor, 0, new Vector3(0, 0, 140), new Vector3(0.5f, 0, 0.5f), "Columna_Reactor"));
        for (int i = 0; i < 4; i++)
        {
            var anillo = Pieza(reactor, PrimitiveType.Cylinder, "Anillo_Energia", Vector3.zero, Vector3.zero, new Vector3(7.4f, 0.08f, 7.4f), matCian);
            anillo.transform.position = new Vector3(0, 1.2f + i * 1.6f, 140);
        }
        C.Luz(reactor, "Luz_Reactor", new Vector3(0, 5f, 140), new Color(0.3f, 0.9f, 1f), 6f, 22f);
        var haz = Pieza(reactor, PrimitiveType.Cylinder, "Haz_Lucernario", Vector3.zero, Vector3.zero, new Vector3(4f, 6f, 4f), MaterialHaz());
        haz.transform.position = new Vector3(0, 9f, 140);
        haz.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Pilares de cobertura y depósitos en las esquinas.
        foreach (var p in new[] { new Vector3(-13, 0, 126), new Vector3(13, 0, 126), new Vector3(-13, 0, 152), new Vector3(13, 0, 152) })
            PiezaPack(C.Prop("Concrete_Pipe_Vertical_Short"), g, "Pilar_Cobertura", p + Vector3.up * 1.1f, Vector3.zero, Vector3.one, null, true);
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-22, 1f, 115), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(22, 1f, 115), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(0, 1.2f, 157), "", "");

        // Consola del reactor (solo funciona con GUARDIAN-01 derrotado) y compuerta de salida que abre.
        var salida = Porton(g, "Compuerta_Salida_Nucleo", new Vector3(0, 0, 160.5f), 0f, -0.25f).GetComponent<CompuertaDeslizante>();
        Set(salida, "duracion", 3f);
        var consola = Panel(g, "Consola_Reactor", new Vector3(0, 0, 133.5f), 180f, "Apagar el reactor", "Reactor apagado: demolición cancelada. ¡La compuerta norte se abre!", true);
        Set(consola, "objetivoRequerido", "guardian");
        Set(consola, "textoBloqueado", "Consola bloqueada por GUARDIAN-01");
        Set(consola, "objetivoQueCompleta", "reactor");
        Set(consola, "activar", new Object[] { salida });

        // Entrada a la cámara: despierta al jefe (se conecta en NucleoEnemigos).
        var zonaGO = new GameObject("Zona_Entrada_Camara");
        zonaGO.transform.SetParent(g, false);
        zonaGO.transform.position = new Vector3(0, 1.5f, 118);
        var caja = zonaGO.AddComponent<BoxCollider>(); caja.isTrigger = true; caja.size = new Vector3(14f, 3f, 4f);
        excluirNavMesh.Add(zonaGO);
        var entrada = zonaGO.AddComponent<ZonaActivadora>();

        foreach (var l in new[] { new Vector3(-18, 6f, 120), new Vector3(18, 6f, 120), new Vector3(-18, 6f, 155), new Vector3(18, 6f, 155) })
            C.Luz(g, "Luz_Camara", l, new Color(1f, 0.3f, 0.2f), 3f, 16f);
        C.Luz(g, "Luz_Salida", new Vector3(0, 6.5f, 158), new Color(0.35f, 1f, 0.5f), 4f, 10f);
        return new CamaraNucleo { entrada = entrada, salida = salida };
    }

    // =====================================================================
    // Enemigos y jefe
    // =====================================================================

    static void NucleoEnemigos(Transform g, Transform[] patrullaRefrigeracion, Transform[] patrullaPasarelas, CamaraNucleo camara)
    {
        Dron(g, "Dron_Refrigeracion", new Vector3(-20, 0, 26), patrullaRefrigeracion);
        Centinela(g, "Centinela_Pasarelas", new Vector3(10, 0, 66), patrullaPasarelas);
        Torreta(g, "Torreta_Pasarela_1", new Vector3(22, 0, 85), 270f, true);
        Torreta(g, "Torreta_Pasarela_2", new Vector3(14, 0, 108), 225f, true);
        var jefe = Guardian(g, new Vector3(0, 0, 152));
        Set(camara.entrada, "activar", new Object[] { jefe });
        Set(camara.entrada, "mensaje", "Cámara del núcleo: algo se mueve detrás del reactor...");
    }

    /// <summary>GUARDIAN-01: cuadrúpedo Enemy_QuadShell (Quaternius, CC0) a gran escala, con núcleo, foco y anillo de aviso.</summary>
    static GuardianJefe Guardian(Transform g, Vector3 pos)
    {
        var raiz = new GameObject("Guardian_01");
        raiz.transform.SetParent(g, false);
        raiz.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 180, 0));
        var agente = raiz.AddComponent<NavMeshAgent>();
        agente.radius = 1.8f; agente.height = 3.4f; agente.speed = 3.2f; agente.angularSpeed = 160f; agente.acceleration = 10f; agente.stoppingDistance = 2.5f;
        var cap = raiz.AddComponent<CapsuleCollider>();
        cap.radius = 1.8f; cap.height = 3.4f; cap.center = new Vector3(0, 1.7f, 0);

        var v = Hijo(raiz.transform, "Visual", Vector3.zero);
        var modelo = InstanciarModelo(RutaQuaternius + "Modelos/Enemy_QuadShell.fbx", v, "Modelo_QuadShell", Vector3.zero, 0f, 2.4f, matQuaternius);
        Bounds bm = AlinearAlSuelo(modelo, "Rig|Idle", pos.y);
        float alto = bm.size.y;
        var nucleo = Pieza(v, PrimitiveType.Sphere, "Nucleo", new Vector3(0, alto * 0.62f, 0.2f), Vector3.zero, Vector3.one * 0.9f, matCian);
        var boca = Hijo(raiz.transform, "Boca", new Vector3(0, alto * 0.55f, bm.extents.z + 0.4f));
        var foco = Foco(Hijo(raiz.transform, "Ojo", new Vector3(0, alto * 0.7f, bm.extents.z)), new Color(1f, 0.3f, 0.2f));
        foco.range = 18f; foco.intensity = 5f;
        var chispas = Chispas(v, new Vector3(0, alto * 0.6f, 0));

        var anilloGO = new GameObject("Anillo_Aviso");
        anilloGO.transform.SetParent(raiz.transform, false);
        var anillo = anilloGO.AddComponent<LineRenderer>();
        anillo.loop = true; anillo.useWorldSpace = true; anillo.positionCount = 48; anillo.widthMultiplier = 0.15f;
        anillo.sharedMaterial = matLaser;
        anillo.startColor = anillo.endColor = new Color(1f, 0.25f, 0.1f, 0.95f);
        anillo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var jefe = raiz.AddComponent<GuardianJefe>();
        Set(jefe, "boca", boca);
        Set(jefe, "materialProyectil", matProyectil);
        Set(jefe, "animacion", modelo.GetComponent<Animation>());
        Set(jefe, "nucleo", new Object[] { nucleo.GetComponent<Renderer>() });
        Set(jefe, "emisivos", modelo.GetComponentsInChildren<Renderer>());
        Set(jefe, "anilloAviso", anillo);
        Set(jefe, "foco", foco);
        Set(jefe, "chispas", chispas);
        C.Informe.Add("GUARDIAN-01: " + bm.size.ToString("F1") + " m.");
        return jefe;
    }

    // =====================================================================
    // Sistemas y ambientación del nivel 2
    // =====================================================================

    static void NucleoSistemas(Scene escena)
    {
        ConfigurarJugador(escena);
        C.Mover(escena, "Player", new Vector3(0, 1.1f, 5), Quaternion.identity);
        C.Mover(escena, "Main Camera", new Vector3(0, 2.95f, -1), Quaternion.Euler(15, 0, 0));

        var gestor = C.Raiz(escena, "GestorNivel");
        var objetivos = gestor.AddComponent<ObjectiveManager>();
        DefinirObjetivos(objetivos, new[]
        {
            ("refrigeracion", "Reactiva los 3 condensadores de refrigeración con el pulso (E)", 3, false),
            ("llave", "Consigue la llave del núcleo al final de las pasarelas del reactor", 1, false),
            ("guardian", "Derrota a GUARDIAN-01: usa el pulso cuando quede expuesto tras su golpe", 1, false),
            ("reactor", "Apaga el reactor desde la consola central", 1, false),
            ("escapar", "¡Escapa por la compuerta norte!", 1, false),
        });
        gestor.AddComponent<RegistroColeccionables>();
        gestor.AddComponent<GameplayHUD>();

        var salida = C.Raiz(escena, "Exit");
        salida.transform.position = new Vector3(0, 2.5f, 163.5f);
        salida.transform.localScale = new Vector3(7f, 5f, 2f);
        var r = salida.GetComponent<Renderer>();
        if (r != null) r.enabled = false;

        var victoria = Object.FindAnyObjectByType<VictoryScreen>();
        if (victoria != null)
        {
            Set(victoria, "titulo", "¡R-01 ha detenido el reactor y ha escapado!");
            Set(victoria, "instrucciones", "Fin del juego · R para repetir el núcleo");
            Set(victoria, "siguienteEscena", "");
        }
    }

    static void NucleoAmbiente(Scene escena, Transform nivel)
    {
        AplicarCieloYLuz(escena, 1.2f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.12f, 0.1f, 0.13f);
        RenderSettings.fogStartDistance = 30f;
        RenderSettings.fogEndDistance = 150f;
        var polvo = C.Grupo(nivel, "Polvo");
        PolvoZona(polvo, "Polvo_Acceso", new Vector3(0, 3.2f, 10), new Vector3(46, 5.5f, 18), 14f);
        PolvoZona(polvo, "Polvo_Refrigeracion", new Vector3(0, 3.2f, 40), new Vector3(46, 5.5f, 38), 22f);
        PolvoZona(polvo, "Polvo_Pasarelas", new Vector3(0, 3.2f, 85), new Vector3(46, 5.5f, 48), 24f);
        PolvoZona(polvo, "Polvo_Camara", new Vector3(0, 3.2f, 135), new Vector3(46, 5.5f, 48), 24f);

        var gestor = C.Raiz(escena, "GestorNivel");
        gestor.AddComponent<MenuPausa>();
        gestor.AddComponent<ReproductorMusica>();
        gestor.AddComponent<FundidoInicial>();
    }
}
