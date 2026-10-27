using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Construye el nivel 2, "Nivel_Nucleo": el complejo central de la fábrica (parte del constructor).
/// Menú: Escape de la Fabrica > Construir Nivel 2 (Núcleo)
///
/// Parte de una copia de SampleScene (jugador, cámara, HUD, victoria, zona de caída) y reutiliza los sistemas y
/// piezas del nivel 1. Ocho sectores conectados (R-01 avanza hacia +Z), unos 210 x 225 m:
///
///            x -105        -45          45          105
///   z 190..220            [ H Escape ]
///   z 130..190            [ G Núcleo  ]  [ F       ]
///   z  60..130  [ E Seg. ][ B Producc. ][ Ensambl. ]
///   z   0.. 60  [ C Alm. ][ A Patio    ][ D Eléct. ]
///
/// Progresión (C y D en cualquier orden; E y F se alcanzan por caminos distintos):
///   A -> D: 3 generadores con el pulso ("energia")      A -> C: tarjeta de seguridad ("tarjeta")
///   A -> B (necesita energía): arrancar la línea ("linea") -> se abre B -> F (planta de ensamblaje)
///   C -> E (necesita tarjeta): desbloquear la seguridad ("seguridad"), que apaga sus torretas;
///                              un atajo E -> B se abre desde E
///   B -> G (necesita seguridad)   o   F -> G (opcional: reactivar la grúa, "grua")
///   G: GUARDIAN-01 ("guardian") y consola del reactor ("reactor") -> H: portón de salida ("escapar")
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

    // Referencias que se conectan al final (patrullas y entradas de la cámara del jefe).
    static readonly Dictionary<string, Transform[]> patrullasNucleo = new Dictionary<string, Transform[]>();
    static readonly List<ZonaActivadora> entradasCamara = new List<ZonaActivadora>();
    static readonly List<Object> torretasSeguridad = new List<Object>();

    public static void ConstruirNucleo()
    {
        C.Informe.Clear();
        excluirNavMesh.Clear();
        patrullasNucleo.Clear();
        entradasCamara.Clear();
        torretasSeguridad.Clear();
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
        SectorPatio(C.Grupo(nivel, "A_Patio"));
        SectorAlmacen(C.Grupo(nivel, "C_Almacen"));
        SectorElectrico(C.Grupo(nivel, "D_Electrico"));
        SectorProduccion(C.Grupo(nivel, "B_Produccion"));
        SectorSeguridad(C.Grupo(nivel, "E_Seguridad"));
        SectorEnsamblaje(C.Grupo(nivel, "F_Ensamblaje"));
        SectorNucleo(C.Grupo(nivel, "G_Nucleo"));
        SectorEscape(C.Grupo(nivel, "H_Escape"));
        NucleoInteriores(C.Grupo(nivel, "Interiores"));

        HornearNavMesh(escena, nivel);
        NucleoEnemigos(C.Grupo(nivel, "Enemigos"));
        NucleoSistemas(escena);
        NucleoAmbiente(escena, nivel);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        OrdenarBuildSettings();
        C.Informe.Add("Escena guardada: " + EscenaNucleo);
        Debug.Log("[ConstructorNucleo] " + string.Join("\n", C.Informe));
    }

    // =====================================================================
    // Estructura: suelo, muros con huecos entre sectores y techos de las naves
    // =====================================================================

    static void NucleoEstructura(Transform g)
    {
        var suelo = C.Grupo(g, "Suelo");
        string[] variantes = { "Ground_Tile_50x50m_2", "Ground_Tile_50x50m_1", "Ground_Tile_50x50m_3", "Ground_Tile_50x50m_4" };
        int i = 0;
        foreach (float x in new[] { -100f, -50f, 0f, 50f, 100f })
            foreach (float z in new[] { 25f, 75f, 125f, 175f, 225f })
                C.Colocar("Industrial_Zone_Tiles_And_Walls/" + variantes[i++ % variantes.Length], suelo, 0, new Vector3(x, 0, z), new Vector3(0.5f, 1f, 0.5f));

        var m = C.Grupo(g, "Muros");
        // Perímetro.
        LineaMuros(m, new Vector3(-105, 0, -0.5f), new Vector3(105, 0, -0.5f));
        LineaMuros(m, new Vector3(-105.5f, 0, 0), new Vector3(-105.5f, 0, 130));
        LineaMuros(m, new Vector3(-105, 0, 130.5f), new Vector3(-45, 0, 130.5f));
        LineaMuros(m, new Vector3(-45.5f, 0, 130), new Vector3(-45.5f, 0, 190));
        LineaMuros(m, new Vector3(-45, 0, 190.5f), new Vector3(45, 0, 190.5f), new[] { 0f });   // G -> H
        LineaMuros(m, new Vector3(45, 0, 190.5f), new Vector3(105, 0, 190.5f));
        LineaMuros(m, new Vector3(105.5f, 0, 0), new Vector3(105.5f, 0, 190));
        LineaMuros(m, new Vector3(-15.5f, 0, 190), new Vector3(-15.5f, 0, 220));
        LineaMuros(m, new Vector3(15.5f, 0, 190), new Vector3(15.5f, 0, 220));
        LineaMuros(m, new Vector3(-15, 0, 220.5f), new Vector3(15, 0, 220.5f), new[] { 0f });   // portón de salida
        // Separaciones entre sectores (cada hueco es un marco de 7 m; algunos llevan compuerta).
        LineaMuros(m, new Vector3(-45.5f, 0, 0), new Vector3(-45.5f, 0, 60), new[] { 25f });    // A - C
        LineaMuros(m, new Vector3(-45.5f, 0, 60), new Vector3(-45.5f, 0, 130), new[] { 95f });  // E - B (atajo)
        LineaMuros(m, new Vector3(45.5f, 0, 0), new Vector3(45.5f, 0, 60), new[] { 25f });      // A - D
        LineaMuros(m, new Vector3(45.5f, 0, 60), new Vector3(45.5f, 0, 130), new[] { 95f });    // B - F (línea)
        LineaMuros(m, new Vector3(45.5f, 0, 130), new Vector3(45.5f, 0, 190), new[] { 165f });  // F - G (grúa)
        LineaMuros(m, new Vector3(-105, 0, 60.5f), new Vector3(-45, 0, 60.5f), new[] { -70f }); // C - E (tarjeta)
        LineaMuros(m, new Vector3(-45, 0, 60.5f), new Vector3(45, 0, 60.5f), new[] { 0f });     // A - B (energía)
        LineaMuros(m, new Vector3(45, 0, 60.5f), new Vector3(105, 0, 60.5f));                   // D | F
        LineaMuros(m, new Vector3(-45, 0, 130.5f), new Vector3(45, 0, 130.5f), new[] { 0f });   // B - G (seguridad)

        // Techos de las naves (patio, sector eléctrico y escape quedan al aire libre).
        var t = C.Grupo(g, "Techos");
        Techo(t, -45, 45, 60, 130);
        Techo(t, -105, -45, 0, 60);
        Techo(t, -105, -45, 60, 130);
        Techo(t, 45, 105, 60, 190);
        for (float x = -40; x <= 40; x += 10)
            for (float z = 135; z < 190; z += 10)
                if (!(Mathf.Abs(x) < 6f && (z == 155f || z == 165f))) // lucernario sobre el reactor
                    C.Colocar(C.Old("Factory_Old_Roof_Tile"), t, 0, new Vector3(x, C.AltoMuro, z), new Vector3(0.5f, 0, 0.5f));
    }

    /// <summary>Añade un BoxCollider ajustado a la geometría visible (maquinaria de Kenney, sin collider propio).</summary>
    static void ColliderCaja(GameObject go)
    {
        Bounds b = C.Medir(go);
        var caja = go.AddComponent<BoxCollider>();
        caja.center = go.transform.InverseTransformPoint(b.center);
        Vector3 s = go.transform.lossyScale;
        caja.size = Quaternion.Inverse(go.transform.rotation) * b.size;
        caja.size = new Vector3(Mathf.Abs(caja.size.x / s.x), Mathf.Abs(caja.size.y / s.y), Mathf.Abs(caja.size.z / s.z));
    }

    static GameObject Maquina(Transform g, string modelo, string nombre, Vector3 suelo, float rotY, float escala)
    {
        var go = Kenney(modelo, g, nombre, suelo, rotY, Vector3.one * escala);
        ColliderCaja(go);
        return go;
    }

    /// <summary>Luz con su lámpara: campana metálica y difusor encendido (cian o cálido según la luz).</summary>
    static Light LuzSector(Transform g, string nombre, Vector3 pos, Color color, float intensidad = 3f, float alcance = 16f)
    {
        var luz = C.Luz(g, nombre, pos, color, intensidad * 1.3f, alcance * 1.15f);
        var campana = Caja(g, "Lampara", pos + Vector3.up * 0.35f, new Vector3(1.3f, 0.22f, 0.5f), 0f, matMetalOscuro);
        var difusor = Caja(g, "Lampara_Difusor", pos + Vector3.up * 0.2f, new Vector3(1.1f, 0.06f, 0.35f), 0f, color.b > color.r ? matCian : matAmbar);
        campana.GetComponent<Renderer>().shadowCastingMode = difusor.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (pos.y > 5.5f) Barra(g, "Lampara_Cable", pos + Vector3.up * 0.45f, new Vector3(pos.x, C.AltoMuro, pos.z), 0.04f, matMetalOscuro);
        return luz;
    }

    /// <summary>Compuerta en un marco de muro orientado en Z (rotY 0) o en X (rotY 90/-90) que exige un objetivo.</summary>
    static CompuertaDeslizante CompuertaObjetivo(Transform g, string nombre, Vector3 centro, float rotY, string objetivo, string abrir, string bloqueada)
    {
        var puerta = Porton(g, nombre, centro, rotY, -0.25f);
        var p = puerta.AddComponent<PuertaObjetivo>();
        Set(p, "objetivoRequerido", objetivo);
        Set(p, "textoAbrir", abrir);
        Set(p, "textoBloqueada", bloqueada);
        return puerta.GetComponent<CompuertaDeslizante>();
    }

    // =====================================================================
    // A. Patio industrial de entrada (exterior)
    // =====================================================================

    static void SectorPatio(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Patio", new Vector3(0, 0, 10), 0);
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(-6, 1.2f, 12), "Registro 08 — Complejo central",
            "La salida norte lleva al complejo central, desde donde se controla la demolición. El acceso a producción no tiene " +
            "energía: restaura los generadores del sector eléctrico (este). La tarjeta de seguridad está en el almacén (oeste). " +
            "Con ambas se llega al núcleo, protegido por GUARDIAN-01.");
        // Edificios del patio: torres de ventilación, depósitos y tendido eléctrico.
        foreach (var p in new[] { new Vector3(-36, 0, 50), new Vector3(36, 0, 50) })
            Maquina(g, "chimney_detailed", "Torre_Ventilacion", p, 0f, 7f);
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), g, 0, new Vector3(-20, 0, 42), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), g, 0, new Vector3(20, 0, 42), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Red"), g, 90, new Vector3(-14, 0, 26), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Blue_Yellow"), g, 90, new Vector3(14, 0, 30), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Gray"), g, 90, new Vector3(14, 5.16f, 30), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Electric_Pillar_Set"), g, 0, new Vector3(28, 0, 56), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Advert_Panel_Pillar_Symmetry"), g, 0, new Vector3(-8, 0, 50), new Vector3(0.5f, 0, 0.5f));
        TuberiaElevada(C.Grupo(g, "Tuberia_Patio"), new Vector3(-40, 7, 34), new Vector3(40, 7, 34));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(9, 1f, 22), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(14, 6.3f, 30), "", ""); // sobre los contenedores
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", g, 0, new Vector3(6, 0, 30), new Vector3(0.5f, 0, 0.5f), "Bloque_Subida");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", g, 180, new Vector3(6, 0, 25), new Vector3(0.5f, 0, 1), "Escalera_Bloque");
        // Luces que identifican cada acceso: ámbar almacén (O), cian eléctrico (E), rojo producción (N, sin energía).
        LuzSector(g, "Luz_Acceso_Almacen", new Vector3(-42, 5.5f, 25), new Color(1f, 0.65f, 0.25f), 4f, 12f);
        LuzSector(g, "Luz_Acceso_Electrico", new Vector3(42, 5.5f, 25), new Color(0.3f, 0.9f, 1f), 4f, 12f);
        LuzSector(g, "Luz_Acceso_Produccion", new Vector3(0, 6f, 57), new Color(1f, 0.3f, 0.2f), 4f, 12f);
        C.Colocar(C.Prop("Cone_Big"), g, 0, new Vector3(-41, 0, 21), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Big"), g, 0, new Vector3(41, 0, 21), new Vector3(0.5f, 0, 0.5f));
        CompuertaObjetivo(g, "Compuerta_Produccion", new Vector3(0, 0, 60.5f), 0f, "energia",
            "Abrir la nave de producción", "Sin energía: restaura los 3 generadores del sector eléctrico (este)");
    }

    // =====================================================================
    // C. Almacén y logística (oeste)
    // =====================================================================

    static void SectorAlmacen(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Almacen", new Vector3(-50, 0, 25), -90);
        // Columnas de contenedores: pasillos de 6–8 m con cruces que permiten rodear al dron.
        string[] colores = { "Container_01_Gray", "Container_01_Red", "Container_01_Green", "Container_01_Blue_Yellow", "Container_01_White", "Container_01_Yellow" };
        int c = 0;
        foreach (float x in new[] { -96f, -86f, -64f, -55f })
            foreach (float z in new[] { 4f, 29f })
            {
                C.Colocar(C.Prop(colores[c++ % colores.Length]), g, 0, new Vector3(x, 0, z), new Vector3(0.5f, 0, 0), "Contenedor_Almacen");
                if (c % 3 == 0) C.Colocar(C.Prop(colores[c % colores.Length]), g, 0, new Vector3(x, 5.16f, z), new Vector3(0.5f, 0, 0), "Contenedor_Apilado");
            }
        foreach (float z in new[] { 46f, 54f })
            C.Colocar(C.Prop("Shelf_Big_1"), g, 90, new Vector3(-101, 0, z), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Support_Bars_Pile"), g, 0, new Vector3(-75, 0, 47), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Wooden_Plate"), g, 30, new Vector3(-70, 0, 20), new Vector3(0.5f, 0, 0.5f));
        // Plataforma de la tarjeta (2 m) con escalera desde el este.
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", g, 0, new Vector3(-90, 0, 52), new Vector3(0.5f, 0, 0.5f), "Plataforma_Tarjeta");
        EscaleraOrientada(g, "Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", new Vector3(-80, 0, 52), Vector3.left, "Escalera_Tarjeta");
        var tarjeta = CrearRecogible(raizJuego, Recogible.TipoRecogible.Tarjeta, new Vector3(-91, 3.6f, 53), "", "");
        Set(tarjeta, "objetivo", "tarjeta");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-60, 1f, 52), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(-101, 1.2f, 22), "", "");
        foreach (var p in new[] { new Vector3(-90, 6f, 15), new Vector3(-60, 6f, 15), new Vector3(-90, 6f, 45), new Vector3(-60, 6f, 45) })
            LuzSector(g, "Luz_Almacen", p, new Color(1f, 0.82f, 0.6f), 3f, 16f);
        CompuertaObjetivo(g, "Compuerta_Seguridad", new Vector3(-70, 0, 60.5f), 0f, "tarjeta",
            "Abrir el sector de seguridad", "Sector de seguridad: necesitas la tarjeta de seguridad");
        patrullasNucleo["Dron_Almacen"] = Puntos(g, "PatrullaDron_Almacen",
            new Vector3(-75, 0, 8), new Vector3(-75, 0, 42), new Vector3(-50, 0, 52), new Vector3(-100, 0, 24));
    }

    // =====================================================================
    // D. Instalación eléctrica (este, exterior)
    // =====================================================================

    static void SectorElectrico(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Electrico", new Vector3(50, 0, 25), 90);
        var gens = new[]
        {
            Generador(g, "Generador_A", new Vector3(62, 0, 14)),
            Generador(g, "Generador_B", new Vector3(96, 0, 22)),
            Generador(g, "Generador_C", new Vector3(80, 0, 52)),
        };
        foreach (var n in gens) { Set(n, "objetivo", "energia"); Set(n, "etiqueta", "Generador"); }
        SueloElectrico(g, "Placas_Transformador", new Vector3(96, 0, 22), new Vector2(10, 10));
        // Transformadores y tendido: cobertura frente al centinela y siluetas altas.
        foreach (var (p, r) in new[] { (new Vector3(72, 0, 30), 0f), (new Vector3(88, 0, 40), 90f), (new Vector3(58, 0, 44), 0f) })
            Maquina(g, "machine_generatorLarge", "Transformador", p, r, 6f);
        C.Colocar(C.Prop("Electric_Pillar_Set"), g, 90, new Vector3(76, 0, 6), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Electric_Pillar_Set"), g, 0, new Vector3(101, 0, 46), new Vector3(0.5f, 0, 0.5f));
        Maquina(g, "satelliteDish_large", "Antena_Electrica", new Vector3(100, 0, 8), 230f, 5f);
        C.Colocar(C.Prop("Container_01_Yellow"), g, 0, new Vector3(66, 0, 26), new Vector3(0.5f, 0, 0.5f));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(100, 1f, 30), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(102, 1.2f, 57), "", "");
        foreach (var p in new[] { new Vector3(62, 5f, 14), new Vector3(96, 5f, 22), new Vector3(80, 5f, 52) })
            LuzSector(g, "Luz_Generador", p, new Color(0.35f, 0.85f, 1f), 3f, 12f);
        patrullasNucleo["Centinela_Electrico"] = Puntos(g, "PatrullaCentinela_Electrico",
            new Vector3(56, 0, 26), new Vector3(84, 0, 22), new Vector3(96, 0, 52), new Vector3(66, 0, 54));
    }

    // =====================================================================
    // B. Nave de producción (centro)
    // =====================================================================

    static void SectorProduccion(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Produccion", new Vector3(0, 0, 64), 0);
        // Dos líneas de producción con un paso central: se rodean o se saltan (1 m de alto).
        foreach (float z in new[] { 80f, 112f })
        {
            LineaProduccion(C.Grupo(g, "Linea_z" + z), z, -36f, -4f);
            LineaProduccion(C.Grupo(g, "Linea_z" + z), z, 4f, 36f);
        }
        foreach (var p in new[] { new Vector3(-20, 0, 72), new Vector3(20, 0, 120), new Vector3(28, 0, 72) })
            Maquina(g, "machine_generatorLarge", "Maquina_Produccion", p, 90f, 6f);
        CrearPrensa(g, "Prensa_Linea_1", new Vector3(-20, 0, 95), 0f);
        CrearPrensa(g, "Prensa_Linea_2", new Vector3(20, 0, 95), 1.2f);

        // Pasarela elevada oeste: vista de toda la nave, componente al final.
        var pas = C.Grupo(g, "Pasarela_Produccion");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", pas, 180, new Vector3(-39, 0, 68), new Vector3(0.5f, 0, 1), "Escalera_Pasarela");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", pas, 0, new Vector3(-39, 0, 73), new Vector3(0.5f, 0, 0.5f), "Rellano");
        Pasarela(pas, "Tramo_1", new Vector3(-39.5f, 2, 78), new Vector3(-39.5f, 2, 88), false, true);
        Pasarela(pas, "Tramo_2", new Vector3(-39.5f, 2, 102), new Vector3(-39.5f, 2, 122), false, true);
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(-39.5f, 3.2f, 120), "", "");

        var consola = Panel(g, "Consola_Linea", new Vector3(0, 0, 100), 180f, "Arrancar la línea de producción",
            "Línea en marcha: la compuerta a la planta de ensamblaje se desbloquea", true);
        Set(consola, "objetivoQueCompleta", "linea");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-30, 1f, 100), "", "");
        foreach (var p in new[] { new Vector3(-25, 6.5f, 75), new Vector3(25, 6.5f, 75), new Vector3(-25, 6.5f, 110), new Vector3(25, 6.5f, 110), new Vector3(0, 6.5f, 95) })
            LuzSector(g, "Luz_Produccion", p, new Color(1f, 0.75f, 0.45f), 3f, 18f);

        CompuertaObjetivo(g, "Compuerta_Ensamblaje", new Vector3(45.5f, 0, 95), 90f, "linea",
            "Abrir la planta de ensamblaje", "Planta de ensamblaje: arranca la línea de producción");
        CompuertaObjetivo(g, "Compuerta_Nucleo", new Vector3(0, 0, 130.5f), 0f, "seguridad",
            "Abrir el núcleo", "Núcleo bloqueado: desactiva el bloqueo en el sector de seguridad (oeste)");
        patrullasNucleo["Dron_Produccion_1"] = Puntos(g, "PatrullaDron_Produccion_1",
            new Vector3(-38, 0, 95), new Vector3(38, 0, 95), new Vector3(30, 0, 66), new Vector3(-30, 0, 66));
        patrullasNucleo["Dron_Produccion_2"] = Puntos(g, "PatrullaDron_Produccion_2",
            new Vector3(36, 0, 126), new Vector3(-36, 0, 126), new Vector3(-10, 0, 100));
    }

    /// <summary>Cinta transportadora sobre soportes (base oscura, rodillos de acero, laterales amarillos) a 1 m de altura.</summary>
    static void LineaProduccion(Transform g, float z, float x0, float x1)
    {
        float largo = x1 - x0, cx = (x0 + x1) / 2f;
        Caja(g, "Cinta_Base", new Vector3(cx, 0.55f, z), new Vector3(largo, 0.3f, 2.2f), 0, matMetalOscuro).AddComponent<BoxCollider>();
        Caja(g, "Cinta_Lateral_N", new Vector3(cx, 0.85f, z + 1.15f), new Vector3(largo, 0.3f, 0.12f), 0, matAmarillo);
        Caja(g, "Cinta_Lateral_S", new Vector3(cx, 0.85f, z - 1.15f), new Vector3(largo, 0.3f, 0.12f), 0, matAmarillo);
        for (float x = x0 + 0.5f; x < x1; x += 1.2f)
            Barra(g, "Rodillo", new Vector3(x, 0.74f, z - 1.05f), new Vector3(x, 0.74f, z + 1.05f), 0.16f, matAcero);
        for (float x = x0 + 1f; x < x1; x += 4f)
            foreach (float dz in new[] { -0.9f, 0.9f })
                Caja(g, "Soporte", new Vector3(x, 0.2f, z + dz), new Vector3(0.25f, 0.4f, 0.25f), 0, matAcero);
        // Cajas de piezas sobre la cinta.
        for (float x = x0 + 3f; x < x1 - 2f; x += 7f)
            Kenney("machine_generator", g, "Pieza_En_Cinta", new Vector3(x, 0.72f, z), 0f, Vector3.one * 1.1f);
    }

    // =====================================================================
    // E. Sector de seguridad (oeste, tras el almacén)
    // =====================================================================

    static void SectorSeguridad(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Seguridad", new Vector3(-70, 0, 64), 0);
        // Barreras de cobertura: el pasillo central está cubierto por dos torretas.
        foreach (var (p, r) in new[] { (new Vector3(-76, 0, 80), 0f), (new Vector3(-64, 0, 92), 0f), (new Vector3(-80, 0, 104), 0f), (new Vector3(-90, 0, 92), 90f) })
            C.Colocar(C.Prop("Road_Blocker_03"), g, r, p, new Vector3(0.5f, 0, 0.5f), "Barrera_Cobertura");
        PiezaPack(C.Prop("Concrete_Pipe_Vertical_Short"), g, "Pilar_Seguridad", new Vector3(-70, 1.1f, 98), Vector3.zero, Vector3.one, null, true);
        torretasSeguridad.Add(Torreta(g, "Torreta_Seguridad_1", new Vector3(-62, 0, 122), 210f, true));
        torretasSeguridad.Add(Torreta(g, "Torreta_Seguridad_2", new Vector3(-100, 0, 96), 100f, true));
        var panel = Panel(g, "Panel_Bloqueo_Nucleo", new Vector3(-98, 0, 124), 0f, "Desbloquear el acceso al núcleo",
            "Bloqueo desactivado: el núcleo se abre desde producción y las torretas del sector se apagan", true);
        Set(panel, "objetivoQueCompleta", "seguridad");
        Set(panel, "desactivar", torretasSeguridad.ToArray());
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-100, 1f, 70), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(-56, 1.2f, 70), "Registro 09 — Seguridad",
            "Las torretas del sector siguen a quien cruza el pasillo central. Los muros de hormigón paran sus disparos. " +
            "El panel del fondo libera el acceso al núcleo y desconecta estas defensas. Hay un atajo de vuelta a producción al este.");
        foreach (var p in new[] { new Vector3(-90, 6f, 80), new Vector3(-60, 6f, 80), new Vector3(-90, 6f, 115), new Vector3(-60, 6f, 115) })
            LuzSector(g, "Luz_Seguridad", p, new Color(1f, 0.35f, 0.25f), 3f, 16f);
        var atajo = Porton(g, "Atajo_Seguridad_Produccion", new Vector3(-45.5f, 0, 95), -90f, 0.25f);
        atajo.AddComponent<PuertaAtajo>();
        patrullasNucleo["Centinela_Seguridad"] = Puntos(g, "PatrullaCentinela_Seguridad",
            new Vector3(-70, 0, 70), new Vector3(-85, 0, 110), new Vector3(-55, 0, 100));
    }

    // =====================================================================
    // F. Planta de ensamblaje (este, varias alturas)
    // =====================================================================

    static void SectorEnsamblaje(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Ensamblaje", new Vector3(50, 0, 95), 90);
        // Planta baja: maquinaria pesada y andamios.
        foreach (var p in new[] { new Vector3(62, 0, 75), new Vector3(92, 0, 80), new Vector3(70, 0, 125), new Vector3(96, 0, 118) })
            Maquina(g, "machine_generatorLarge", "Maquina_Ensamblaje", p, 0f, 7f);
        foreach (var p in new[] { new Vector3(84, 0, 98), new Vector3(58, 0, 110) })
            for (int i = 0; i < 2; i++) ColliderCaja(Kenney("structure_detailed", g, "Andamio", p + Vector3.up * 4f * i, 0f, Vector3.one * 4f));
        CrearPrensa(g, "Prensa_Ensamblaje", new Vector3(75, 0, 100), 0.6f);

        // Nivel 1 (2 m): rellano, pasarela este y plataforma con escalera a un segundo nivel (4 m).
        var alto = C.Grupo(g, "Plataformas");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", alto, 180, new Vector3(95, 0, 133), new Vector3(0.5f, 0, 1), "Escalera_Nivel1");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", alto, 0, new Vector3(95, 0, 138), new Vector3(0.5f, 0, 0.5f), "Rellano_Nivel1");
        Pasarela(alto, "Pasarela_Este", new Vector3(95.5f, 2, 143), new Vector3(95.5f, 2, 163), true, false);
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", alto, 0, new Vector3(95, 0, 168), new Vector3(0.5f, 0, 0.5f), "Plataforma_Nivel1");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", alto, 0, new Vector3(85, 0, 178), new Vector3(0.5f, 0, 0.5f), "Base_Nivel2");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", alto, 0, new Vector3(85, 2, 178), new Vector3(0.5f, 0, 0.5f), "Plataforma_Nivel2");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", alto, 90, new Vector3(95, 2, 178), new Vector3(0, 0, 0.5f), "Escalera_Nivel2");
        // Grúa de ensamblaje (opcional): dos nodos, uno arriba (4 m) y otro abajo, abren el atajo al núcleo.
        var grua = new[] { Nodo(alto, "Grua_Nodo_Alto", new Vector3(83, 4, 180)), Nodo(g, "Grua_Nodo_Bajo", new Vector3(62, 0, 150)) };
        foreach (var n in grua) { Set(n, "objetivo", "grua"); Set(n, "etiqueta", "Grúa de ensamblaje"); }
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(88, 5.2f, 182), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(100, 1f, 70), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(55, 1f, 185), "", "");
        foreach (var p in new[] { new Vector3(65, 6.5f, 80), new Vector3(90, 6.5f, 100), new Vector3(65, 6.5f, 140), new Vector3(90, 6.5f, 170), new Vector3(60, 6.5f, 175) })
            LuzSector(g, "Luz_Ensamblaje", p, new Color(0.65f, 0.85f, 1f), 3f, 18f);
        CompuertaObjetivo(g, "Compuerta_Grua_Nucleo", new Vector3(45.5f, 0, 165), 90f, "grua",
            "Atajo al núcleo", "Atajo bloqueado: reactiva los dos nodos de la grúa de ensamblaje");
        patrullasNucleo["Pesado_Ensamblaje"] = Puntos(g, "PatrullaPesado",
            new Vector3(56, 0, 85), new Vector3(100, 0, 92), new Vector3(85, 0, 130), new Vector3(56, 0, 128));
        patrullasNucleo["Elite_Ensamblaje"] = Puntos(g, "PatrullaElite",
            new Vector3(55, 0, 140), new Vector3(75, 0, 150), new Vector3(70, 0, 182), new Vector3(52, 0, 172));
    }

    // =====================================================================
    // G. Núcleo: arena de GUARDIAN-01, reactor y consola
    // =====================================================================

    static void SectorNucleo(Transform g)
    {
        CrearCheckpoint(raizJuego, "PuntoControl_Camara", new Vector3(0, 0, 133.5f), 0);
        CrearCheckpoint(raizJuego, "PuntoControl_Camara_Este", new Vector3(41, 0, 165), -90);
        var reactor = C.Grupo(g, "Reactor");
        ColliderDeMalla(C.Colocar(C.Prop("Silo_Small_1"), reactor, 0, new Vector3(0, 0, 160), new Vector3(0.5f, 0, 0.5f), "Columna_Reactor"));
        for (int i = 0; i < 4; i++)
        {
            var anillo = Pieza(reactor, PrimitiveType.Cylinder, "Anillo_Energia", Vector3.zero, Vector3.zero, new Vector3(7.4f, 0.08f, 7.4f), matCian);
            anillo.transform.position = new Vector3(0, 1.2f + i * 1.6f, 160);
        }
        LuzSector(reactor, "Luz_Reactor", new Vector3(0, 5f, 160), new Color(0.3f, 0.9f, 1f), 6f, 24f);
        var haz = Pieza(reactor, PrimitiveType.Cylinder, "Haz_Lucernario", Vector3.zero, Vector3.zero, new Vector3(5f, 6f, 5f), MaterialHaz());
        haz.transform.position = new Vector3(0, 9f, 160);
        haz.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach (var p in new[] { new Vector3(-18, 0, 145), new Vector3(18, 0, 145), new Vector3(-18, 0, 176), new Vector3(18, 0, 176), new Vector3(-32, 0, 160), new Vector3(32, 0, 150) })
            PiezaPack(C.Prop("Concrete_Pipe_Vertical_Short"), g, "Pilar_Cobertura", p + Vector3.up * 1.1f, Vector3.zero, Vector3.one, null, true);
        foreach (var p in new[] { new Vector3(-40, 0, 135), new Vector3(40, 0, 135), new Vector3(-40, 0, 185) })
            Maquina(g, "machine_generatorLarge", "Generador_Nucleo", p, 0f, 6f);
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-30, 1f, 137), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(30, 1f, 186), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(0, 1.2f, 187), "", "");

        var consola = Panel(g, "Consola_Reactor", new Vector3(0, 0, 153.5f), 180f, "Apagar el reactor",
            "Reactor apagado: demolición cancelada. ¡La salida norte se puede abrir!", true);
        Set(consola, "objetivoRequerido", "guardian");
        Set(consola, "textoBloqueado", "Consola bloqueada por GUARDIAN-01");
        Set(consola, "objetivoQueCompleta", "reactor");

        foreach (var (pos, tam) in new[] { (new Vector3(0, 1.5f, 138), new Vector3(16f, 3f, 4f)), (new Vector3(39, 1.5f, 165), new Vector3(4f, 3f, 12f)) })
        {
            var zonaGO = new GameObject("Zona_Entrada_Camara");
            zonaGO.transform.SetParent(g, false);
            zonaGO.transform.position = pos;
            var caja = zonaGO.AddComponent<BoxCollider>(); caja.isTrigger = true; caja.size = tam;
            excluirNavMesh.Add(zonaGO);
            entradasCamara.Add(zonaGO.AddComponent<ZonaActivadora>());
        }
        foreach (var p in new[] { new Vector3(-30, 6f, 140), new Vector3(30, 6f, 140), new Vector3(-30, 6f, 180), new Vector3(30, 6f, 180) })
            LuzSector(g, "Luz_Camara", p, new Color(1f, 0.3f, 0.2f), 3f, 18f);
    }

    // =====================================================================
    // H. Zona de escape: portón con secuencia de salida
    // =====================================================================

    static void SectorEscape(Transform g)
    {
        PortonSalida(g, new Vector3(0, 0, 220.5f), null, "reactor");
        foreach (var p in new[] { new Vector3(-10, 0, 198), new Vector3(10, 0, 206) })
            C.Colocar(C.Prop("Cone_Big"), g, 0, p, new Vector3(0.5f, 0, 0.5f));
        LuzSector(g, "Luz_Escape", new Vector3(0, 7f, 205), new Color(0.35f, 1f, 0.5f), 4f, 16f);
    }

    // =====================================================================
    // Enemigos: progresión de roles por sector
    // =====================================================================

    static void NucleoEnemigos(Transform g)
    {
        // C y B: drones de reconocimiento que avisan a los cercanos. D y E: centinelas. F: pesado y élite. G: jefe.
        foreach (var nombre in new[] { "Dron_Almacen", "Dron_Produccion_1", "Dron_Produccion_2" })
        {
            var d = Dron(g, nombre, patrullasNucleo[nombre][0].position, patrullasNucleo[nombre]);
            Set(d.GetComponent<EnemigoPatrulla>(), "radioAlerta", 18f);
        }
        foreach (var nombre in new[] { "Centinela_Electrico", "Centinela_Seguridad" })
            Centinela(g, nombre, patrullasNucleo[nombre][0].position, patrullasNucleo[nombre]);
        CentinelaPesado(g, "Pesado_Ensamblaje", patrullasNucleo["Pesado_Ensamblaje"][0].position, patrullasNucleo["Pesado_Ensamblaje"]);
        CentinelaElite(g, "Elite_Ensamblaje", patrullasNucleo["Elite_Ensamblaje"][0].position, patrullasNucleo["Elite_Ensamblaje"]);
        var jefe = Guardian(g, new Vector3(0, 0, 176));
        foreach (var zona in entradasCamara)
        {
            Set(zona, "activar", new Object[] { jefe });
            Set(zona, "mensaje", "Cámara del núcleo: algo se mueve detrás del reactor...");
        }
    }

    /// <summary>
    /// Enemigo pesado: Enemy_Trilobite a mayor escala con placas ámbar. Lento, aguanta poco el aturdimiento y golpea
    /// muy fuerte, pero su golpe se anuncia 1,1 s: hay que apartarse o cubrirse, el pulso solo lo para un momento.
    /// </summary>
    static GameObject CentinelaPesado(Transform g, string nombre, Vector3 pos, Transform[] puntos)
    {
        var raiz = Centinela(g, nombre, pos, puntos);
        var v = raiz.transform.Find("Visual");
        v.localScale = Vector3.one * 1.3f;
        var cap = raiz.GetComponent<CapsuleCollider>(); cap.radius = 1.05f; cap.height = 2.7f; cap.center = new Vector3(0, 1.35f, 0);
        var agente = raiz.GetComponent<NavMeshAgent>(); agente.radius = 1.05f; agente.height = 2.8f;
        foreach (float sx in new[] { -1f, 1f })
            Pieza(v, PrimitiveType.Sphere, "Luz_Blindaje", new Vector3(0.75f * sx, 1.55f, 0.6f), Vector3.zero, Vector3.one * 0.22f, matAmbar);
        var ia = raiz.GetComponent<EnemigoPatrulla>();
        Set(ia, "velocidadPatrulla", 1.8f);
        Set(ia, "velocidadPersecucion", 3.6f);
        Set(ia, "danio", 3);
        Set(ia, "alcanceAtaque", 3.2f);
        Set(ia, "preparacionAtaque", 1.1f);
        Set(ia, "embestida", 2.6f);
        Set(ia, "pausaTrasAtaque", 2.5f);
        Set(ia, "duracionAturdido", 1.6f);
        Set(ia, "inmunidadTrasAturdido", 8f);
        Set(ia, "radioPersecucion", 14f);
        Set(raiz.GetComponent<ModeloEnemigoAnimado>(), "velocidadCorrer", 3.6f);
        return raiz;
    }

    /// <summary>
    /// Élite: cuadrúpedo Enemy_QuadShell con cañones. Alterna presión cuerpo a cuerpo y disparos anunciados a media
    /// distancia (solo con línea de visión) y avisa a otros enemigos al detectar a R-01.
    /// </summary>
    static GameObject CentinelaElite(Transform g, string nombre, Vector3 pos, Transform[] puntos)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = pos;
        var agente = raiz.AddComponent<NavMeshAgent>();
        agente.radius = 1.2f; agente.height = 1.9f; agente.speed = 2.8f; agente.angularSpeed = 260f; agente.acceleration = 12f;
        var cap = raiz.AddComponent<CapsuleCollider>();
        cap.radius = 1.2f; cap.height = 1.9f; cap.center = new Vector3(0, 0.95f, 0);
        var v = Hijo(raiz.transform, "Visual", Vector3.zero);
        var modelo = InstanciarModelo(RutaQuaternius + "Modelos/Enemy_QuadShell.fbx", v, "Modelo_QuadShell", Vector3.zero, 0f, 1.25f, matQuaternius);
        Bounds bm = AlinearAlSuelo(modelo, "Rig|Idle", pos.y);
        var sensor = Hijo(raiz.transform, "Sensor_Vision", new Vector3(0, bm.size.y * 0.7f, bm.extents.z * 0.6f));
        var foco = Foco(sensor, new Color(1f, 0.6f, 0.2f));
        var chispas = Chispas(v, new Vector3(0, bm.size.y * 0.6f, 0));
        var boca = Hijo(raiz.transform, "Boca", new Vector3(0, bm.size.y * 0.6f, bm.extents.z + 0.3f));
        var nucleo = Pieza(v, PrimitiveType.Sphere, "Nucleo_Elite", new Vector3(0, bm.size.y * 0.75f, 0), Vector3.zero, Vector3.one * 0.45f, matNaranja != null ? matNaranja : matAmbar);

        var vision = raiz.AddComponent<VisionEnemigo>();
        Set(vision, "ojo", sensor);
        Set(vision, "alcance", 15f);
        Set(vision, "anguloVision", 130f);
        var ia = raiz.AddComponent<EnemigoPatrulla>();
        Set(ia, "puntosPatrulla", puntos);
        Set(ia, "velocidadPatrulla", 2.8f);
        Set(ia, "velocidadPersecucion", 5f);
        Set(ia, "tiempoReaccion", 0.4f);
        Set(ia, "danio", 2);
        Set(ia, "alcanceAtaque", 2.4f);
        Set(ia, "preparacionAtaque", 0.6f);
        Set(ia, "embestida", 2f);
        Set(ia, "pausaTrasAtaque", 1.6f);
        Set(ia, "radioPersecucion", 16f);
        Set(ia, "alcanceDisparo", 13f);
        Set(ia, "preparacionDisparo", 0.75f);
        Set(ia, "pausaDisparo", 2.6f);
        Set(ia, "materialProyectil", matProyectil);
        Set(ia, "boca", boca);
        Set(ia, "radioAlerta", 20f);
        Set(ia, "duracionAturdido", 2.2f);
        Set(ia, "inmunidadTrasAturdido", 5f);
        Set(ia, "foco", foco);
        var anim = raiz.AddComponent<ModeloEnemigoAnimado>();
        Set(anim, "animacion", modelo.GetComponent<Animation>());
        var emisivos = new List<Object>(modelo.GetComponentsInChildren<Renderer>()) { nucleo.GetComponent<Renderer>() };
        Set(anim, "emisivos", emisivos.ToArray());
        Set(anim, "chispas", chispas);
        Set(anim, "cuerpo", v);
        Set(anim, "velocidadAndar", 2.8f);
        Set(anim, "velocidadCorrer", 5f);
        return raiz;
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
            ("energia", "Restaura los 3 generadores del sector eléctrico (este) con el pulso (E)", 3, false),
            ("tarjeta", "Consigue la tarjeta de seguridad en el almacén (oeste)", 1, false),
            ("linea", "Arranca la línea de la nave de producción", 1, false),
            ("seguridad", "Desbloquea el acceso al núcleo en el sector de seguridad (tras el almacén)", 1, false),
            ("guardian", "Derrota a GUARDIAN-01: usa el pulso cuando quede expuesto tras su golpe", 1, false),
            ("reactor", "Apaga el reactor desde la consola del núcleo", 1, false),
            ("escapar", "¡Escapa por el portón norte!", 1, false),
            ("grua", "Reactiva la grúa de ensamblaje: atajo directo al núcleo", 2, true),
        });
        gestor.AddComponent<RegistroColeccionables>();
        gestor.AddComponent<GameplayHUD>();

        var salida = C.Raiz(escena, "Exit");
        salida.transform.position = new Vector3(0, 2.5f, 223.5f);
        salida.transform.localScale = new Vector3(7f, 5f, 2f);
        var r = salida.GetComponent<Renderer>();
        if (r != null) r.enabled = false;

        var victoria = Object.FindAnyObjectByType<VictoryScreen>();
        if (victoria != null)
        {
            Set(victoria, "titulo", "¡R-01 ha detenido el reactor y ha escapado!");
            Set(victoria, "instrucciones", "Fin del juego · R para repetir el núcleo");
            Set(victoria, "siguienteEscena", CatalogoNiveles.Siguiente(CatalogoNiveles.EscenaNivel2));
        }
    }

    static void NucleoAmbiente(Scene escena, Transform nivel)
    {
        AplicarCieloYLuz(escena, 1.5f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = ColorBruma;
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 320f;
        var polvo = C.Grupo(nivel, "Polvo");
        PolvoZona(polvo, "Polvo_Almacen", new Vector3(-75, 3.2f, 30), new Vector3(56, 5.5f, 56), 20f);
        PolvoZona(polvo, "Polvo_Produccion", new Vector3(0, 3.2f, 95), new Vector3(86, 5.5f, 66), 26f);
        PolvoZona(polvo, "Polvo_Seguridad", new Vector3(-75, 3.2f, 95), new Vector3(56, 5.5f, 66), 18f);
        PolvoZona(polvo, "Polvo_Ensamblaje", new Vector3(75, 3.2f, 125), new Vector3(56, 5.5f, 126), 26f);
        PolvoZona(polvo, "Polvo_Nucleo", new Vector3(0, 3.2f, 160), new Vector3(86, 5.5f, 56), 22f);

        // Complejo industrial alrededor (decorado lejano, sin colliders) para que el exterior no esté vacío.
        var fuera = C.Grupo(nivel, "Complejo_Exterior");
        Kenney("hangar_largeA", fuera, "Hangar_O", new Vector3(-150, 0, 60), 90f, Vector3.one * 10f);
        Kenney("hangar_largeB", fuera, "Hangar_E", new Vector3(150, 0, 120), -90f, Vector3.one * 10f);
        FabricaModerna(C.Grupo(fuera, "Fabrica_Sur"), new Vector3(0, 0, -45), 180f, 4, 2);
        foreach (var p in new[] { new Vector3(-130, 0, 200), new Vector3(130, 0, 20), new Vector3(60, 0, 240) })
            Kenney("chimney_detailed", fuera, "Chimenea", p, 0f, new Vector3(9f, 15f, 9f));
        foreach (var c in fuera.GetComponentsInChildren<Collider>(true)) c.enabled = false;

        var gestor = C.Raiz(escena, "GestorNivel");
        gestor.AddComponent<MenuPausa>();
        gestor.AddComponent<ReproductorMusica>();
        gestor.AddComponent<FundidoInicial>();
    }
}
