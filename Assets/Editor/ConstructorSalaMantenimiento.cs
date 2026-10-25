using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Construye el nivel "Sala de Mantenimiento" de Escape de la Fábrica con los prefabs del
/// Industrial Zone Modular Pack.
/// Menú: Escape de la Fabrica > Construir Sala de Mantenimiento
///
/// - Parte de una COPIA de SampleScene: SampleScene no se modifica y queda como prototipo.
/// - Reutiliza los objetos de juego que ya existen (Player, Puerta, Interruptor, Exit, ZonaCaida,
///   GestorNivel, Main Camera) con sus referencias; solo los recoloca.
/// - Elimina de la copia la geometría del prototipo (Ground, Muros_Exteriores, Hangar_Linea_Produccion,
///   Nivel_Bloqueos y los obstáculos de cubo).
/// - Cada prefab se coloca a partir de sus bounds medidos al instanciarlo, no de su pivote supuesto.
///
/// Distribución (interior de 30 x 80 m, R-01 avanza hacia +Z):
///   z 0-20  Mantenimiento (techado)   z 20-50 Producción   z 50-70 Acceso eléctrico (techado)
///   z 70-80 Salida. Los tabiques en z = 20, 50 y 70 usan Factory_Old_Door_Frame (hueco de 7 x 12.5 m);
///   el de z = 70 lleva la PulseDoor y tablones encima, de modo que solo se cruza abriendo la puerta.
/// </summary>
public static class ConstructorSalaMantenimiento
{
    public const string EscenaOrigen = "Assets/Scenes/SampleScene.unity";
    public const string EscenaNivel = "Assets/Scenes/Nivel_SalaMantenimiento.unity";
    const string P = "Assets/Industrial_Zone_Modular_Pack/Prefabs/";

    // Medidas del recinto.
    const float XMin = -15f, XMax = 15f;
    const float ZMant = 0f, ZProd = 20f, ZElec = 50f, ZSal = 70f, ZFin = 80f;
    internal const float AltoMuro = 7.5f;          // Factory_Old_Wall mide 10 x 7.5 x 1
    // La PulseDoor llena el hueco de 7 m del marco. Su aspecto es Hangar_Rounded_Facewall_Door_2
    // (10.3 x 8.47 m) a escala uniforme 7 / 10.3, que da una altura de 5.76 m.
    internal const float AnchoHueco = 7f;
    internal const float EscalaPorton = AnchoHueco / 10.3f;
    internal const float AltoPuerta = 8.47f * EscalaPorton;

    static readonly List<string> informe = new List<string>();

    [MenuItem("Escape de la Fabrica/Construir Sala de Mantenimiento")]
    static void DesdeMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorUtility.DisplayDialog("Construir Sala de Mantenimiento",
                "Se creará (o se reemplazará) " + EscenaNivel + " a partir de una copia de SampleScene.\n\n" +
                "SampleScene no se modifica.", "Construir", "Cancelar")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Construir();
    }

    /// <summary>
    /// Opciones para reutilizar la base del nivel desde otros constructores (el nivel ampliado).
    /// Por defecto se construye exactamente la Sala de Mantenimiento original.
    /// </summary>
    public class OpcionesBase
    {
        /// <summary>Centros (z) de los módulos de los muros laterales que se sustituyen por un marco de puerta.</summary>
        public HashSet<float> huecosOeste = new HashSet<float>();
        public HashSet<float> huecosEste = new HashSet<float>();
        public bool construirExterior = true;
    }

    /// <summary>Punto de entrada (también para -executeMethod en modo batch).</summary>
    public static void Construir()
    {
        Scene escena = ConstruirBase(EscenaNivel, new OpcionesBase());
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AnadirABuildSettings(EscenaNivel);
        informe.Add("Escena guardada: " + EscenaNivel);
        Debug.Log("[Constructor] " + string.Join("\n", informe));
    }

    /// <summary>
    /// Crea una copia de SampleScene en "destino" y construye en ella las cuatro zonas originales.
    /// Devuelve la escena abierta sin guardar los últimos cambios.
    /// </summary>
    internal static Scene ConstruirBase(string destino, OpcionesBase opciones)
    {
        informe.Clear();
        opcionesActuales = opciones;
        Scene escena = EditorSceneManager.OpenScene(EscenaOrigen, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(escena, destino, false))
            throw new System.Exception("No se pudo guardar " + destino);
        escena = SceneManager.GetActiveScene();

        // ---------- 1. Quitar la geometría del prototipo (solo en la copia) ----------
        foreach (string nombre in new[] { "Ground", "Muros_Exteriores", "Hangar_Linea_Produccion", "Nivel_Bloqueos",
                                          "Obstacle_01", "Obstacle_02", "Obstacle_03" })
        {
            GameObject go = Raiz(escena, nombre);
            if (go != null) { Object.DestroyImmediate(go); informe.Add("Eliminado de la copia: " + nombre); }
            else informe.Add("No encontrado (se omite): " + nombre);
        }

        // ---------- 2. Jerarquía por zonas ----------
        Transform nivel = new GameObject("Nivel_SalaMantenimiento").transform;
        Transform suelo = Grupo(nivel, "Suelo");
        Transform estructura = Grupo(nivel, "Estructura");
        Transform mant = Grupo(nivel, "Mantenimiento");
        Transform prod = Grupo(nivel, "Produccion");
        Transform elec = Grupo(nivel, "AccesoElectrico");
        Transform sal = Grupo(nivel, "Salida");
        Transform ext = Grupo(nivel, "Exterior");
        Transform luces = Grupo(nivel, "Iluminacion");

        ConstruirSuelo(suelo);
        ConstruirMuros(estructura);
        ConstruirMantenimiento(mant);
        ConstruirProduccion(prod);
        ConstruirAccesoElectrico(elec);
        ConstruirSalida(sal);
        if (opciones.construirExterior) ConstruirExterior(ext);
        ConstruirIluminacion(luces);
        ColocarMecanicas(escena);
        return escena;
    }

    static OpcionesBase opcionesActuales = new OpcionesBase();
    internal static List<string> Informe => informe;

    // =====================================================================
    // Zonas
    // =====================================================================

    static void ConstruirSuelo(Transform g)
    {
        // Ground_Tile_50x50m_*: plano de 50 x 50 con MeshCollider y la cara superior en y = 0.
        string[] variantes = { "Ground_Tile_50x50m_2", "Ground_Tile_50x50m_1", "Ground_Tile_50x50m_3" };
        int i = 0;
        foreach (float x in new[] { -50f, 0f, 50f })
            foreach (float z in new[] { 15f, 65f, 115f })
                Colocar("Industrial_Zone_Tiles_And_Walls/" + variantes[i++ % variantes.Length], g, 0, new Vector3(x, 0, z), new Vector3(0.5f, 1f, 0.5f));
    }

    static void ConstruirMuros(Transform g)
    {
        Transform perimetro = Grupo(g, "Perimetro");
        Transform tabiques = Grupo(g, "Tabiques");

        // Muro sur (detrás de la aparición): ocupa z en [-1, 0].
        for (int i = 0; i < 3; i++)
            Colocar(Old(i == 1 ? "Factory_Old_Wall_Windowed" : "Factory_Old_Wall"), perimetro, 0, new Vector3(-10 + 10 * i, 0, ZMant), new Vector3(0.5f, 0, 1));

        // Muros laterales: 8 módulos de 10 m por lado, entre z = 0 y z = 80. En producción llevan ventanas.
        for (int i = 0; i < 8; i++)
        {
            float zc = ZMant + 5 + 10 * i;
            bool ventanas = zc > ZProd && zc < ZElec;
            string ruta = Old(ventanas ? "Factory_Old_Wall_Windowed" : "Factory_Old_Wall");
            // Un hueco sustituye el módulo por un marco de puerta (hueco libre de 7 x 12.5 m).
            Colocar(opcionesActuales.huecosEste.Contains(zc) ? Old("Factory_Old_Door_Frame") : ruta, perimetro, 90, new Vector3(XMax, 0, zc), new Vector3(0, 0, 0.5f),
                    opcionesActuales.huecosEste.Contains(zc) ? "Hueco_Este_z" + zc : null);
            Colocar(opcionesActuales.huecosOeste.Contains(zc) ? Old("Factory_Old_Door_Frame") : ruta, perimetro, -90, new Vector3(XMin, 0, zc), new Vector3(1, 0, 0.5f),
                    opcionesActuales.huecosOeste.Contains(zc) ? "Hueco_Oeste_z" + zc : null);
        }

        // Columnas en las esquinas exteriores y pilastras interiores en las juntas de los muros laterales.
        foreach (var esquina in new[] { new Vector3(XMin, 0, ZMant), new Vector3(XMax, 0, ZMant), new Vector3(XMin, 0, ZFin), new Vector3(XMax, 0, ZFin) })
            Colocar(Old("Factory_Old_Fence_Column"), perimetro, 0, new Vector3(esquina.x + Mathf.Sign(esquina.x) * 0.5f, 0, esquina.z + (esquina.z > 1 ? 0.5f : -0.5f)), new Vector3(0.5f, 0, 0.5f));
        foreach (float z in new[] { 10f, 30f, 40f, 60f })
        {
            Colocar(Old("Factory_Old_Wall_Column_1_Half"), perimetro, -90, new Vector3(XMax, 0, z), new Vector3(1, 0, 0.5f));
            Colocar(Old("Factory_Old_Wall_Column_1_Half"), perimetro, 90, new Vector3(XMin, 0, z), new Vector3(0, 0, 0.5f));
        }

        // Tabiques entre zonas: muro + marco de puerta + muro (z en [zt - 0.5, zt + 0.5]).
        foreach (float zt in new[] { ZProd, ZElec, ZSal })
        {
            Transform t = Grupo(tabiques, "Tabique_z" + zt);
            Colocar(Old("Factory_Old_Wall"), t, 0, new Vector3(-10, 0, zt), new Vector3(0.5f, 0, 0.5f));
            Colocar(Old("Factory_Old_Door_Frame"), t, 0, new Vector3(0, 0, zt), new Vector3(0.5f, 0, 0.5f));
            Colocar(Old("Factory_Old_Wall"), t, 0, new Vector3(10, 0, zt), new Vector3(0.5f, 0, 0.5f));
        }

        // Muro final con el portón de salida (z en [80, 81]).
        Transform fin = Grupo(tabiques, "Muro_Salida_z" + ZFin);
        Colocar(Old("Factory_Old_Wall"), fin, 0, new Vector3(-10, 0, ZFin), new Vector3(0.5f, 0, 0));
        Colocar(Old("Factory_Old_Door_Frame"), fin, 0, new Vector3(0, 0, ZFin), new Vector3(0.5f, 0, 0), "Porton_Salida");
        Colocar(Old("Factory_Old_Wall"), fin, 0, new Vector3(10, 0, ZFin), new Vector3(0.5f, 0, 0));

        // Tejados de las zonas cerradas (Factory_Old_Roof_Tile: 10 x 1 x 10) apoyados sobre los muros.
        Transform techos = Grupo(g, "Techos");
        foreach (var tramo in new[] { new Vector2(ZMant, ZProd), new Vector2(ZElec, ZSal) })
            for (float x = XMin + 5; x < XMax; x += 10)
                for (float z = tramo.x + 5; z < tramo.y; z += 10)
                    Colocar(Old("Factory_Old_Roof_Tile"), techos, 0, new Vector3(x, AltoMuro, z), new Vector3(0.5f, 0, 0.5f));
    }

    static void ConstruirMantenimiento(Transform g)
    {
        // Estantería doble pegada al muro oeste.
        Colocar(Prop("Shelf_Big_1"), g, 90, new Vector3(XMin + 0.5f, 0, 13), new Vector3(0, 0, 0.5f));
        // Palés apilados y bobina de cable junto a la estantería.
        Colocar(Prop("Wooden_Plate"), g, 0, new Vector3(-7.5f, 0, 16.5f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Wooden_Plate"), g, 15, new Vector3(-7.5f, 0.2f, 16.5f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Support_Bars_Pile"), g, 90, new Vector3(-7.5f, 0.4f, 16.5f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Cable_Spool"), g, 0, new Vector3(-6.5f, 0, 4), new Vector3(0.5f, 0, 0.5f));
        // Bidones en la esquina sureste.
        Colocar(Prop("Container_Small_Cylinder"), g, 0, new Vector3(13.4f, 0, 1.6f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Container_Small_Cylinder"), g, 40, new Vector3(12.2f, 0, 1.9f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Container_Small_Cylinder"), g, 80, new Vector3(13.2f, 0, 2.9f), new Vector3(0.5f, 0, 0.5f));
        // Conductos de aire bajando por el muro este y cuadro eléctrico.
        Colocar(Old("Factory_Old_Air_Condidion_Pipe_Tile"), g, 90, new Vector3(XMax, 0, 7), new Vector3(1, 0, 0.5f));
        Colocar(Old("Factory_Old_Air_Condidion_Pipe_Outlet_Tile"), g, 90, new Vector3(XMax, 5, 7), new Vector3(1, 0, 0.5f));
        Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Small_Room_Electric_Props", g, 0, new Vector3(XMax, 0.3f, 14), new Vector3(1, 0, 0.5f));
        // Barreras bajas que marcan la salida hacia producción.
        Colocar(Prop("Road_Blocker_01"), g, 0, new Vector3(-6.5f, 0, 18.5f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Road_Blocker_01"), g, 0, new Vector3(6.5f, 0, 18.5f), new Vector3(0.5f, 0, 0.5f));
    }

    static void ConstruirProduccion(Transform g)
    {
        // Pórticos de madera que cruzan la nave (30.35 m de luz; las patas apoyan junto a los muros).
        foreach (float z in new[] { 27.5f, 35f, 42.5f })
            Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Support", g, 0, new Vector3(0, 0, z), new Vector3(0.5f, 0, 0.5f));

        // Lado oeste: dos contenedores forman un pasillo lateral explorable con un hueco de paso entre ellos.
        Colocar(Prop("Container_01_Red"), g, 0, new Vector3(-8.5f, 0, ZProd + 2), new Vector3(0.5f, 0, 0));
        Colocar(Prop("Container_01_Blue_Yellow"), g, 0, new Vector3(-8.5f, 0, ZElec - 1.5f), new Vector3(0.5f, 0, 1));
        Transform pasillo = Grupo(g, "Pasillo_Lateral");
        Colocar(Prop("Cable_Spool"), pasillo, 0, new Vector3(-13, 0, 25), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Concrete_Pipe_Vertical_Short"), pasillo, 0, new Vector3(-13, 0, 41), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Cone_Small"), pasillo, 0, new Vector3(-12.3f, 0, 35.2f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Cone_Small"), pasillo, 0, new Vector3(-13.6f, 0, 36.1f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Wooden_Plate"), pasillo, 0, new Vector3(-13, 0, 46.5f), new Vector3(0.5f, 0, 0.5f));

        // Carril central: dos barreras bajas saltables (collider de 0.48 m).
        Colocar(Prop("Road_Blocker_05"), g, 0, new Vector3(0, 0, 30), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Road_Blocker_05"), g, 0, new Vector3(0, 0, 44), new Vector3(0.5f, 0, 0.5f));

        // Lado este: plataforma de 1 m con escalera (peldaños de 0.17 m) y un depósito encima.
        Transform plataforma = Grupo(g, "Plataforma_Control");
        Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m", plataforma, 0, new Vector3(10, 0, 37), new Vector3(0.5f, 0, 0.5f));
        // La escalera sube hacia -Z en su orientación original: girada 180° sube hacia +Z y acaba en la plataforma.
        Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m_Stairs", plataforma, 180, new Vector3(10, 0, 32), new Vector3(0.5f, 0, 1));
        Colocar(Prop("Liquid_Container_Horizontal_Small_Setup"), plataforma, 90, new Vector3(XMax - 0.3f, 1, 37), new Vector3(1, 0, 0.5f));
        for (int i = 0; i < 3; i++)
            Colocar(Prop("Railing_1"), plataforma, 90, new Vector3(5.2f, 1, 34.2f + 2.8f * i), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Cable_Spool"), plataforma, 0, new Vector3(7, 1, 40.5f), new Vector3(0.5f, 0, 0.5f));

        // Tuberías a lo largo del muro este, por encima del depósito y fuera del alcance de R-01.
        Transform tuberias = Grupo(g, "Tuberias");
        for (int i = 0; i < 3; i++)
            Colocar(Prop("Pipe_Tile_Long"), tuberias, 90, new Vector3(XMax - 0.2f, 5.4f, ZProd + 5 + 10 * i), new Vector3(1, 0, 0.5f));
        for (int i = 1; i < 3; i++)
            Colocar(Prop("Pipe_Connector"), tuberias, 90, new Vector3(XMax - 0.2f, 5.0f, ZProd + 10 * i), new Vector3(1, 0, 0.5f));
        // Ménsulas metálicas empotradas en el muro que sostienen las tuberías.
        foreach (float z in new[] { 23f, 31f, 39f, 47f })
            Colocar(Prop("Metal_Beam_Support"), tuberias, 90, new Vector3(XMax, 5.4f, z), new Vector3(1, 1, 0.5f));

        // Tubo de hormigón tumbado y segundo depósito al fondo este.
        Colocar(Prop("Concrete_Pipe_Hirizontal_10m"), g, 0, new Vector3(10, 0, 23.5f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Liquid_Container_Horizontal_Small_Setup"), g, 0, new Vector3(10, 0, 46.5f), new Vector3(0.5f, 0, 0.5f));
    }

    static void ConstruirAccesoElectrico(Transform g)
    {
        // Cuadros eléctricos en ambos muros; el interruptor queda delante del cuadro oeste.
        Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Small_Room_Electric_Props", g, 180, new Vector3(XMin, 0.3f, 58), new Vector3(0, 0, 0.5f), "Cuadro_Electrico_Oeste");
        Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Small_Room_Electric_Props", g, 0, new Vector3(XMax, 0.3f, 62), new Vector3(1, 0, 0.5f), "Cuadro_Electrico_Este");
        // Material eléctrico: bobinas, aisladores y un transformador (tubo de hormigón corto).
        Colocar(Prop("Cable_Spool"), g, 0, new Vector3(11, 0, 54), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Cable_Spool"), g, 0, new Vector3(12.8f, 0, 55.6f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Concrete_Pipe_Vertical_Short"), g, 0, new Vector3(11.5f, 0, 66), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Electric_Pillar_Element"), g, 0, new Vector3(11.5f, 2.17f, 66), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Support_Bars_Pile"), g, 0, new Vector3(-10, 0, 52.5f), new Vector3(0.5f, 0, 0.5f));
        // Aisladores apoyados en el suelo junto al interruptor.
        Colocar(Prop("Electric_Pillar_Element"), g, 90, new Vector3(XMin + 0.9f, 0, 55.5f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Electric_Pillar_Element"), g, 90, new Vector3(XMin + 0.9f, 0, 60.5f), new Vector3(0.5f, 0, 0.5f));
        // Bolardos junto al portón bloqueado.
        Colocar(Prop("Road_Blocker_06"), g, 0, new Vector3(-4.6f, 0, ZSal - 1.6f), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Road_Blocker_06"), g, 0, new Vector3(4.6f, 0, ZSal - 1.6f), new Vector3(0.5f, 0, 0.5f));
        // Tablones que tapan el hueco del marco por encima de la PulseDoor (lado de la salida).
        Transform tablones = Grupo(g, "Tablones_Porton");
        for (int i = 0; i < 2; i++)
            Colocar(Old("Factory_Old_Wood_Planks"), tablones, 0, new Vector3(0, AltoPuerta + 3.667f * i, ZSal + 0.25f), new Vector3(0.5f, 0, 0.5f));
    }

    static void ConstruirSalida(Transform g)
    {
        // Poste con flechas que señala el portón y conos que marcan el recorrido.
        Colocar(Prop("Advert_Panel_Pillar_Symmetry"), g, 0, new Vector3(-9, 0, 76.5f), new Vector3(0.5f, 0, 0.5f));
        foreach (float x in new[] { -4.5f, 4.5f })
            foreach (float z in new[] { 73f, 77f })
                Colocar(Prop("Cone_Big"), g, 0, new Vector3(x, 0, z), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Road_Blocker_03"), g, 90, new Vector3(12.5f, 0, 75), new Vector3(0.5f, 0, 0.5f));
    }

    static void ConstruirExterior(Transform g)
    {
        // Referencias visuales que asoman por encima de los muros: chimenea al fondo (objetivo),
        // silos y postes eléctricos a los lados. Están fuera del recinto: R-01 no puede alcanzarlos.
        Colocar(Old("Factory_Old_Smokestack"), g, 0, new Vector3(0, 0, 125), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Silo_Big_1_Composed"), g, 0, new Vector3(-45, 0, 45), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Silo_Small_1"), g, 0, new Vector3(-24, 0, 92), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Silo_Small_1"), g, 0, new Vector3(-30, 0, 96), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Electric_Pillar_Set_No_Cables"), g, 0, new Vector3(25, 0, 30), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Electric_Pillar_Set_No_Cables"), g, 0, new Vector3(25, 0, 62), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Container_01_Yellow"), g, 90, new Vector3(9, 0, 97), new Vector3(0.5f, 0, 0.5f));
        Colocar(Prop("Container_01_Green"), g, 90, new Vector3(9, 5.16f, 97), new Vector3(0.5f, 0, 0.5f));
    }

    static void ConstruirIluminacion(Transform g)
    {
        // Pocas luces puntuales, sin sombras, para guiar: naranja al inicio, cian en el interruptor,
        // roja de aviso en el portón bloqueado y verde en la salida.
        Luz(g, "Luz_Inicio", new Vector3(0, 6.5f, 7), new Color(1f, 0.62f, 0.3f), 4f, 16f);
        Luz(g, "Luz_Taller", new Vector3(-9, 6.5f, 14), new Color(1f, 0.85f, 0.65f), 3f, 12f);
        Luz(g, "Luz_Pasillo_Lateral", new Vector3(-13, 4, 36), new Color(0.6f, 0.75f, 1f), 2.5f, 9f);
        Luz(g, "Luz_Plataforma", new Vector3(8, 5, 38), new Color(1f, 0.85f, 0.6f), 2.5f, 10f);
        Luz(g, "Luz_Interruptor", new Vector3(-12.5f, 2.5f, 58), new Color(0.3f, 0.9f, 1f), 10f, 9f);
        Luz(g, "Luz_Electrico", new Vector3(5, 6.5f, 57), new Color(0.75f, 0.85f, 1f), 2.5f, 14f);
        Luz(g, "Luz_Porton_Bloqueado", new Vector3(0, 6.2f, ZSal - 2), new Color(1f, 0.25f, 0.15f), 4f, 9f);
        Luz(g, "Luz_Salida", new Vector3(0, 7, ZFin - 2), new Color(0.35f, 1f, 0.5f), 5f, 14f);
    }

    // =====================================================================
    // Mecánicas existentes
    // =====================================================================

    static void ColocarMecanicas(Scene escena)
    {
        // R-01 empieza en el centro del taller mirando hacia producción. Base de la cápsula = y - 1.
        Mover(escena, "Player", new Vector3(0, 1.1f, 6), Quaternion.identity);
        Mover(escena, "Main Camera", new Vector3(0, 2.95f, 0), Quaternion.Euler(15, 0, 0));

        // Interruptor delante del cuadro eléctrico oeste.
        Mover(escena, "Interruptor", new Vector3(XMin + 2f, 0.5f, 58), Quaternion.identity);

        // La PulseDoor rellena el hueco del marco (7 m de ancho) y ocupa la mitad del grosor del lado eléctrico.
        // Su cubo se oculta y el aspecto lo da un portón real del pack (persiana metálica) como hijo visual.
        GameObject puerta = Mover(escena, "Puerta", new Vector3(0, AltoPuerta / 2f, ZSal - 0.25f), Quaternion.identity);
        if (puerta != null)
        {
            puerta.transform.localScale = Vector3.one;
            var caja = puerta.GetComponent<BoxCollider>();
            if (caja != null) { caja.size = new Vector3(AnchoHueco, AltoPuerta, 0.5f); caja.center = Vector3.zero; }
            var rend = puerta.GetComponent<Renderer>();
            if (rend != null) rend.enabled = false;

            var visual = Colocar("Industrial_Zone_Hangar_Rounded/Hangar_Rounded_Facewall_Door_2", puerta.transform, 0,
                                 puerta.transform.position, new Vector3(0.5f, 0.5f, 0.5f), "Porton_Visual", EscalaPorton);
            // El collider propio del portón se desactiva: el que bloquea y mide el alcance es el de Puerta.
            foreach (var c in visual.GetComponentsInChildren<Collider>()) c.enabled = false;

            var door = puerta.GetComponent("PulseDoor");
            if (door != null)
            {
                var so = new SerializedObject(door);
                var alt = so.FindProperty("alturaApertura");
                if (alt != null) { alt.floatValue = AltoPuerta + 0.3f; so.ApplyModifiedPropertiesWithoutUndo(); }
                informe.Add("Puerta: " + AnchoHueco + " x " + AltoPuerta.ToString("F2") + " m, alturaApertura = " + (AltoPuerta + 0.3f).ToString("F2"));
            }
        }

        // La salida es un trigger que llena el hueco del portón final; su caja visible se oculta.
        GameObject salida = Mover(escena, "Exit", new Vector3(0, 2.5f, ZFin + 0.5f), Quaternion.identity);
        if (salida != null)
        {
            salida.transform.localScale = new Vector3(7f, 5f, 1.5f);
            var r = salida.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
        }
    }

    // =====================================================================
    // Utilidades
    // =====================================================================

    internal static string Old(string n) => "Industrial_Zone_Factory_Old_Set/" + n;
    internal static string Prop(string n) => "Industrial_Zone_Props/" + n;

    /// <summary>
    /// Instancia el prefab (manteniendo el enlace), lo gira en Y y lo traslada para que el punto
    /// de sus bounds indicado por "ancla" (0 = mínimo, 0.5 = centro, 1 = máximo en cada eje)
    /// coincida con "objetivo".
    /// </summary>
    internal static GameObject Colocar(string ruta, Transform padre, float rotY, Vector3 objetivo, Vector3 ancla, string nombre = null, float escala = 1f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + ruta + ".prefab");
        if (prefab == null) throw new System.Exception("Prefab no encontrado: " + P + ruta);

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, rotY, 0));
        if (escala != 1f) go.transform.localScale = Vector3.one * escala;
        Bounds b = Medir(go);
        go.transform.position = objetivo - (b.min + Vector3.Scale(b.size, ancla));
        if (nombre != null) go.name = nombre;
        return go;
    }

    internal static Bounds Medir(GameObject go)
    {
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        bool hay = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    internal static Light Luz(Transform padre, string nombre, Vector3 pos, Color color, float intensidad, float alcance)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensidad;
        l.range = alcance;
        l.shadows = LightShadows.None;
        return l;
    }

    internal static Transform Grupo(Transform padre, string nombre)
    {
        var t = new GameObject(nombre).transform;
        if (padre != null) t.SetParent(padre, false);
        return t;
    }

    internal static GameObject Raiz(Scene escena, string nombre)
    {
        foreach (var go in escena.GetRootGameObjects()) if (go.name == nombre) return go;
        return null;
    }

    internal static GameObject Mover(Scene escena, string nombre, Vector3 pos, Quaternion rot)
    {
        GameObject go = Raiz(escena, nombre);
        if (go == null) { informe.Add("AVISO: no se encontró '" + nombre + "' en la escena."); return null; }
        go.transform.SetPositionAndRotation(pos, rot);
        return go;
    }

    internal static void AnadirABuildSettings(string ruta)
    {
        var lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        lista.RemoveAll(s => s.path == ruta);
        lista.Insert(0, new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = lista.ToArray();
        informe.Add("Build Settings: " + ruta + " añadida como escena 0 (SampleScene se conserva).");
    }
}
