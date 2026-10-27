using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Construye "Nivel_FabricaAmpliada": la Sala de Mantenimiento original más cinco zonas nuevas,
/// enemigos, peligros, objetivos, puntos de control, secretos y la secuencia final de escape.
/// Menú: Escape de la Fabrica > Construir Fábrica Ampliada
///
/// No modifica SampleScene ni Nivel_SalaMantenimiento: parte de una copia de SampleScene,
/// reutiliza ConstructorSalaMantenimiento para las cuatro zonas originales y añade el resto.
///
/// Plano (R-01 avanza hacia +Z; interior del bloque original x -15..15, z 0..80):
///   Almacén          x -56..-16, z 20..60  (puerta en el muro oeste de producción, z 35)
///   Pasillos manten. x -56..-16, z 60..70  (atajo hacia el acceso eléctrico en z 65)
///   Sala de calderas x -56..-16, z 70..110
///   Laboratorio      x  16..56,  z 40..70  (puerta con tarjeta en el muro este del acceso, z 55)
///   Muelle de carga  x -15..45,  z 81..130 (portón exterior en x 20, z 130)
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    public const string Escena = "Assets/Scenes/Nivel_FabricaAmpliada.unity";
    const string CarpetaMateriales = "Assets/Materials/Gameplay";
    const string MatParticulas = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";

    static readonly List<GameObject> excluirNavMesh = new List<GameObject>();
    static Material matCian, matRojo, matAmbar, matVerde, matProyectil, matLaser, matParticulas;
    static Transform raizJuego;

    [MenuItem("Escape de la Fabrica/Construir Fábrica Ampliada")]
    static void DesdeMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorUtility.DisplayDialog("Construir Fábrica Ampliada",
                "Se creará (o se reemplazará) " + Escena + ".\n\nSampleScene y Nivel_SalaMantenimiento no se modifican.",
                "Construir", "Cancelar")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Construir();
    }

    public static void Construir()
    {
        excluirNavMesh.Clear();
        peligrosMuelle.Clear();
        lucesEmergencia.Clear();
        nodos = new NodoEnergia[3];
        ReiniciarExpansion();
        var opciones = new C.OpcionesBase { construirExterior = false };
        opciones.huecosOeste.Add(5f);   // taller <- almacén automatizado (atajo)
        opciones.huecosOeste.Add(35f);  // producción -> almacén
        opciones.huecosOeste.Add(65f);  // acceso eléctrico <- pasillos (atajo)
        opciones.huecosEste.Add(55f);   // acceso eléctrico -> laboratorio
        Scene escena = C.ConstruirBase(Escena, opciones);

        CrearMateriales();
        Transform nivel = GameObject.Find("Nivel_SalaMantenimiento").transform;
        nivel.name = "Nivel_FabricaAmpliada";
        raizJuego = C.Grupo(nivel, "Jugabilidad");

        AdaptarZonasOriginales(escena, nivel);
        ConstruirAlmacen(C.Grupo(nivel, "Almacen"));
        ConstruirPasillos(C.Grupo(nivel, "PasillosMantenimiento"));
        ConstruirCalderas(C.Grupo(nivel, "SalaCalderas"));
        ConstruirLaboratorio(C.Grupo(nivel, "Laboratorio"));
        var muelle = C.Grupo(nivel, "MuelleCarga");
        ConstruirMuelle(muelle);
        ConstruirExpansion(nivel);
        Decorar(nivel);
        ConstruirExteriorAmpliado(C.Grupo(nivel, "Horizonte"));
        ConstruirComplejoIndustrial(C.Grupo(nivel, "Complejo_Industrial"));
        AjustarPostes(nivel);

        HornearNavMesh(escena, nivel);
        CrearEnemigos(C.Grupo(nivel, "Enemigos"));
        ConfigurarSistemas(escena);
        Ambientar(escena, nivel);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        C.AnadirABuildSettings(Escena);
        OrdenarBuildSettings();
        C.Informe.Add("Escena guardada: " + Escena);
        Debug.Log("[ConstructorAmpliado] " + string.Join("\n", C.Informe));
    }

    // =====================================================================
    // Zonas originales: huecos de paso, objetivos y puntos de control
    // =====================================================================

    // Referencias que se conectan al final.
    static NodoEnergia[] nodos = new NodoEnergia[3];
    static TorretaElectrica torretaLab, torretaMuelle;
    static CompuertaDeslizante portonFinal;
    static SecuenciaEscape secuencia;
    static List<PeligroCiclico> peligrosMuelle = new List<PeligroCiclico>();
    static List<Light> lucesEmergencia = new List<Light>();
    static Transform[] patrullaAlmacen, patrullaCalderas, patrullaMuelle;

    static void AdaptarZonasOriginales(Scene escena, Transform nivel)
    {
        // Despejar el atrezo original que bloquearía los tres huecos nuevos.
        // (En producción también cae el pórtico de madera de z = 35: una de sus patas quedaba en mitad del hueco.)
        Despejar(nivel, new Bounds(new Vector3(-13.25f, 2f, 35f), new Vector3(3.5f, 4f, 8f)));
        Despejar(nivel, new Bounds(new Vector3(-12.5f, 2f, 65f), new Vector3(5f, 4f, 9f)));
        Despejar(nivel, new Bounds(new Vector3(12.5f, 2f, 55f), new Vector3(5f, 4f, 8f)));
        // El contenedor azul de producción tapaba el acceso al pasillo lateral: se retira.
        var azul = Buscar(nivel, "Produccion", "Container_01_Blue_Yellow");
        if (azul != null) { Object.DestroyImmediate(azul); C.Informe.Add("Retirado Container_01_Blue_Yellow de producción para abrir el paso al almacén."); }

        // El cuadro eléctrico oeste del acceso se ha despejado: se recoloca junto al interruptor.
        Transform elec = nivel.Find("AccesoElectrico");
        C.Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Small_Room_Electric_Props", elec, 180, new Vector3(-15, 0.3f, 55.5f), new Vector3(0, 0, 0.5f), "Cuadro_Electrico_Oeste");

        Transform prod = nivel.Find("Produccion");
        // Indicadores del paso al almacén.
        C.Colocar(C.Prop("Cone_Big"), prod, 0, new Vector3(-10.5f, 0, 31f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Big"), prod, 0, new Vector3(-10.5f, 0, 39f), new Vector3(0.5f, 0, 0.5f));
        C.Luz(prod, "Luz_Paso_Almacen", new Vector3(-13f, 5.5f, 35f), new Color(1f, 0.65f, 0.3f), 4f, 10f);

        // Puertas nuevas en los huecos del bloque original.
        var lab = Porton(nivel.Find("AccesoElectrico"), "Compuerta_Laboratorio", new Vector3(15.5f, 0, 55f), 90f, -0.25f);
        var pLab = lab.AddComponent<PuertaObjetivo>();
        Set(pLab, "objetivoRequerido", "tarjeta");
        Set(pLab, "textoAbrir", "Abrir laboratorio de energía");
        Set(pLab, "textoBloqueada", "Laboratorio bloqueado: necesitas la tarjeta de acceso");
        C.Luz(lab.transform.parent, "Luz_Compuerta_Laboratorio", new Vector3(13.5f, 6.5f, 55f), new Color(0.3f, 0.9f, 1f), 3f, 8f);

        var atajo = Porton(nivel.Find("AccesoElectrico"), "Atajo_Pasillos", new Vector3(-15.5f, 0, 65f), -90f, 0.25f);
        atajo.AddComponent<PuertaAtajo>();

        // Objetivo de exploración, registros, baterías y puntos de control de la parte original.
        Zona(raizJuego, "Zona_Explorar", new Vector3(0, 2f, 22.5f), new Vector3(7, 4, 2), "explorar", "Nave de producción: busca la tarjeta en el almacén del oeste");
        CrearCheckpoint(raizJuego, "PuntoControl_Taller", new Vector3(0, 0, 6), 0);
        CrearCheckpoint(raizJuego, "PuntoControl_Produccion", new Vector3(-11.5f, 0, 35), -90);
        CrearCheckpoint(raizJuego, "PuntoControl_AccesoElectrico", new Vector3(0, 0, 57), 0);
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(-8.5f, 1.2f, 6.5f), "Registro 01 — Turno de noche",
            "Han vuelto a cortar la energía de la planta. Seguridad dice que los drones de vigilancia siguen activos " +
            "aunque la línea esté parada. Si alguien encuentra la tarjeta de acceso, está en el almacén del oeste, " +
            "donde siempre. Los nodos de emergencia se reactivan con una descarga cercana.");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(6f, 1f, 62f), "", "");
    }

    // =====================================================================
    // A. Almacén
    // =====================================================================

    static void ConstruirAlmacen(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(-56, 0, 19.5f), new Vector3(-16, 0, 19.5f), new[] { -31f });       // sur, hacia el almacén automatizado
        LineaMuros(muros, new Vector3(-56.5f, 0, 20), new Vector3(-56.5f, 0, 110), new[] { 45f });       // oeste (almacén, pasillos, calderas)
        LineaMuros(muros, new Vector3(-56, 0, 60), new Vector3(-16, 0, 60), new[] { -51f });             // norte, hacia los pasillos
        Techo(muros, -56, -16, 20, 60);

        // Estanterías metálicas (se ve a través de ellas) en las columnas exteriores y contenedores macizos
        // en la central: estos sí rompen la línea de visión del dron y dejan un paso estrecho de 1.4 m.
        var estanterias = C.Grupo(g, "Estanterias");
        foreach (float x in new[] { -46f, -26f })
            foreach (float z in new[] { 31f, 45f })
                C.Colocar(C.Prop("Shelf_Big_1"), estanterias, 90, new Vector3(x, 0, z), new Vector3(0.5f, 0, 0.5f));

        var carga = C.Grupo(g, "Mercancia");
        C.Colocar(C.Prop("Container_01_Gray"), carga, 0, new Vector3(-36, 0, 37.3f), new Vector3(0.5f, 0, 1), "Contenedor_Cobertura_Sur");
        C.Colocar(C.Prop("Container_01_Green"), carga, 0, new Vector3(-36, 0, 38.7f), new Vector3(0.5f, 0, 0), "Contenedor_Cobertura_Norte");
        C.Colocar(C.Prop("Container_01_Yellow"), carga, 90, new Vector3(-36, 0, 55), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_Big_Debris"), carga, 0, new Vector3(-48, 0, 22.5f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cable_Spool"), carga, 0, new Vector3(-52, 0, 30), new Vector3(0.5f, 0, 0.5f));
        for (int i = 0; i < 3; i++)
            C.Colocar(C.Prop("Wooden_Plate"), carga, 10 * i, new Vector3(-44, 0.2f * i, 55), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Wooden_Plate"), carga, 0, new Vector3(-21, 0, 46), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_Small_Cylinder"), carga, 0, new Vector3(-18f, 0, 23f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_Small_Cylinder"), carga, 30, new Vector3(-19.3f, 0, 22.2f), new Vector3(0.5f, 0, 0.5f));

        // Tarjeta de acceso sobre los palés del fondo, junto a la salida hacia los pasillos.
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Tarjeta, new Vector3(-44, 1.6f, 55), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-31, 1f, 38), "", "");

        // Secreto 1: sala tapiada tras el muro oeste. Los tablones dejan un hueco de 1.4 m y la luz se ve entre las tablas.
        var secreto = C.Grupo(g, "SalaSecreta_Almacen");
        LineaMuros(secreto, new Vector3(-67, 0, 39.5f), new Vector3(-57, 0, 39.5f));
        LineaMuros(secreto, new Vector3(-67, 0, 50.5f), new Vector3(-57, 0, 50.5f));
        LineaMuros(secreto, new Vector3(-66.5f, 0, 40), new Vector3(-66.5f, 0, 50));
        C.Colocar(C.Old("Factory_Old_Roof_Tile"), secreto, 0, new Vector3(-61.5f, C.AltoMuro, 45), new Vector3(0.5f, 0, 0.5f));
        for (int i = 0; i < 2; i++)
            C.Colocar(C.Old("Factory_Old_Wood_Planks"), secreto, 90, new Vector3(-56.5f, 3.667f * i, 43.2f), new Vector3(0.5f, 0, 0.5f));
        C.Luz(secreto, "Luz_Sala_Secreta", new Vector3(-61.5f, 4f, 45f), new Color(1f, 0.7f, 0.35f), 4f, 8f);
        C.Colocar(C.Prop("Wooden_Plate"), secreto, 0, new Vector3(-62, 0, 45), new Vector3(0.5f, 0, 0.5f));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(-62, 1.2f, 45), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(-63.5f, 1.2f, 48.5f), "Registro 02 — Almacén",
            "Tapiamos esta sala cuando empezaron los fallos de los drones. Uno de ellos siguió a Marta por los pasillos " +
            "hasta que ella se escondió detrás de las estanterías: no ven a través de la mercancía. " +
            "Una descarga cerca los deja aturdidos unos segundos, pero vuelven enseguida.");

        var luces = C.Grupo(g, "Luces");
        C.Luz(luces, "Luz_Almacen_1", new Vector3(-21, 6.5f, 30), new Color(1f, 0.85f, 0.65f), 3f, 14f);
        C.Luz(luces, "Luz_Almacen_2", new Vector3(-41, 6.5f, 30), new Color(1f, 0.85f, 0.65f), 2.5f, 14f);
        C.Luz(luces, "Luz_Almacen_3", new Vector3(-21, 6.5f, 54), new Color(1f, 0.85f, 0.65f), 2.5f, 14f);
        C.Luz(luces, "Luz_Tarjeta", new Vector3(-44, 4f, 55), new Color(0.3f, 0.9f, 1f), 4f, 7f);

        patrullaAlmacen = Puntos(g, "PatrullaDron_Almacen",
            new Vector3(-19.5f, 0, 57.5f), new Vector3(-52, 0, 58), new Vector3(-52, 0, 38), new Vector3(-52, 0, 24.5f), new Vector3(-19.5f, 0, 25.5f));
    }

    // =====================================================================
    // D. Pasillos de mantenimiento
    // =====================================================================

    static void ConstruirPasillos(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(-56, 0, 70), new Vector3(-16, 0, 70), new[] { -21f });
        Techo(muros, -56, -16, 60, 70);

        C.Colocar(C.Old("Factory_Old_Air_Condidion_Pipe_Tile"), g, 0, new Vector3(-46, 0, 69.5f), new Vector3(0.5f, 0, 1));
        C.Colocar(C.Old("Factory_Old_Air_Condidion_Pipe_Tile"), g, 0, new Vector3(-36, 0, 69.5f), new Vector3(0.5f, 0, 1));
        C.Colocar(C.Prop("Cable_Spool"), g, 0, new Vector3(-40, 0, 62), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Wooden_Plate"), g, 0, new Vector3(-31, 0, 61.6f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Wooden_Plate"), g, 20, new Vector3(-31, 0.2f, 61.6f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Road_Blocker_04"), g, 0, new Vector3(-27, 0, 68), new Vector3(0.5f, 0, 0.5f));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(-27, 1.6f, 68), "Registro 03 — Mantenimiento",
            "Las válvulas de la sala de calderas siguen abiertas: el vapor sale a intervalos, se oye silbar antes. " +
            "La válvula de corte está junto a la escalera. El nodo de emergencia está en lo alto de las plataformas: " +
            "hay que saltar desde la de un metro.");
        C.Colocar(C.Prop("Advert_Panel_Pillar_Symmetry"), g, 0, new Vector3(-50, 0, 63), new Vector3(0.5f, 0, 0.5f));

        var luzPasillo = C.Luz(g, "Luz_Pasillo", new Vector3(-36, 6, 65), new Color(1f, 0.8f, 0.55f), 2.5f, 14f);
        C.Luz(g, "Luz_Atajo", new Vector3(-18, 5.5f, 65), new Color(0.3f, 0.9f, 1f), 3f, 8f);
        CrearCheckpoint(raizJuego, "PuntoControl_Pasillos", new Vector3(-24, 0, 63.5f), 90);
    }

    // =====================================================================
    // B. Sala de calderas
    // =====================================================================

    static void ConstruirCalderas(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(-56, 0, 110.5f), new Vector3(-16, 0, 110.5f), new[] { -31f });     // norte, hacia el centro de seguridad
        LineaMuros(muros, new Vector3(-15.5f, 0, 80), new Vector3(-15.5f, 0, 130), new[] { 125f });     // compartido con el muelle; z 125 = centro de seguridad

        // Calderas (depósitos horizontales) y silos.
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), g, 0, new Vector3(-48, 0, 75.5f), new Vector3(0.5f, 0, 0.5f), "Caldera_1");
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), g, 0, new Vector3(-36.5f, 0, 75.5f), new Vector3(0.5f, 0, 0.5f), "Caldera_2");
        foreach (var p in new[] { new Vector3(-20, 0, 106), new Vector3(-26, 0, 106) })
            ColliderDeMalla(C.Colocar(C.Prop("Silo_Small_1"), g, 0, p, new Vector3(0.5f, 0, 0.5f)));
        C.Colocar(C.Prop("Concrete_Pipe_Hirizontal_10m"), g, 90, new Vector3(-52, 0, 88), new Vector3(0.5f, 0, 0.5f));

        // Plataformas: bloque de 1 m con escalera, salto a un bloque de 2 m (nodo) y otro salto al secreto.
        var plat = C.Grupo(g, "Plataformas");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m", plat, 0, new Vector3(-29, 0, 93), new Vector3(0.5f, 0, 0.5f), "Bloque_1m");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m_Stairs", plat, 180, new Vector3(-29, 0, 88), new Vector3(0.5f, 0, 1), "Escalera_1m");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", plat, 0, new Vector3(-40.5f, 0, 93), new Vector3(0.5f, 0, 0.5f), "Bloque_2m_Nodo");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", plat, 0, new Vector3(-40.5f, 0, 104.5f), new Vector3(0.5f, 0, 0.5f), "Bloque_2m_Secreto");

        nodos[0] = Nodo(g, "Nodo_A_Calderas", new Vector3(-42.5f, 2, 93));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(-42, 3.2f, 106), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-38, 3f, 106), "", "");

        // Vapor en lo alto del bloque de 1 m y válvula de corte junto a la escalera.
        var v1 = Ventila(g, "Vapor_Plataforma_1", new Vector3(-30.5f, 1f, 91.5f), 3.2f, 0f);
        var v2 = Ventila(g, "Vapor_Plataforma_2", new Vector3(-31.5f, 1f, 96f), 3.2f, 1.6f);
        var valvula = Panel(g, "Valvula_Vapor", new Vector3(-21.5f, 0, 86f), 90, "Cerrar válvula de vapor", "Válvula cerrada: el vapor de la plataforma se ha detenido", true);
        Set(valvula, "desactivar", new Object[] { v1, v2 });

        // Tuberías a lo largo del muro norte.
        var tub = C.Grupo(g, "Tuberias");
        for (int i = 0; i < 4; i++)
            C.Colocar(C.Prop("Pipe_Tile_Long"), tub, 0, new Vector3(-51 + 10 * i, 5.4f, 110), new Vector3(0.5f, 0, 1));
        foreach (float x in new[] { -46f, -36f, -26f })
            C.Colocar(C.Prop("Metal_Beam_Support"), tub, 0, new Vector3(x, 5.4f, 110), new Vector3(0.5f, 1, 1));

        C.Luz(g, "Luz_Calderas", new Vector3(-42, 5.5f, 80), new Color(1f, 0.55f, 0.25f), 4f, 14f);
        CrearCheckpoint(raizJuego, "PuntoControl_Calderas", new Vector3(-21, 0, 74), 0);

        patrullaCalderas = Puntos(g, "PatrullaDron_Calderas",
            new Vector3(-20, 0, 81), new Vector3(-50, 0, 82), new Vector3(-50, 0, 103), new Vector3(-31, 0, 103.5f), new Vector3(-20, 0, 96));
    }

    // =====================================================================
    // C. Laboratorio de energía
    // =====================================================================

    static void ConstruirLaboratorio(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(16, 0, 39.5f), new Vector3(56, 0, 39.5f));
        LineaMuros(muros, new Vector3(56.5f, 0, 40), new Vector3(56.5f, 0, 70), new[] { 45f });          // hacia la planta de generadores
        LineaMuros(muros, new Vector3(16, 0, 70.5f), new Vector3(56, 0, 70.5f), new[] { 31f });
        LineaMuros(muros, new Vector3(36, 0, 40), new Vector3(36, 0, 70), new[] { 45f }); // tabique sala 1 / sala 2
        Techo(muros, 16, 56, 40, 70);

        // Sala 1: introduce el nodo con el pulso.
        var sala1 = C.Grupo(g, "Sala1_Nodo");
        nodos[1] = Nodo(sala1, "Nodo_B_Laboratorio", new Vector3(26, 0, 62));
        C.Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Small_Room_Electric_Props", sala1, 90, new Vector3(26, 0.3f, 40), new Vector3(0.5f, 0, 0), "Cuadro_Lab_Sur");
        C.Colocar(C.Prop("Cable_Spool"), sala1, 0, new Vector3(19, 0, 67), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Electric_Pillar_Element"), sala1, 0, new Vector3(31, 0, 43), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Electric_Pillar_Element"), sala1, 0, new Vector3(31, 0, 44.2f), new Vector3(0.5f, 0, 0.5f));
        C.Luz(sala1, "Luz_Lab_1", new Vector3(26, 6.5f, 52), new Color(0.6f, 0.85f, 1f), 3f, 14f);

        // Secreto: la pared norte tiene un panel con una grieta de luz cian que se abre con el pulso.
        var secreto = C.Grupo(g, "Alcoba_Secreta");
        LineaMuros(secreto, new Vector3(25.5f, 0, 70), new Vector3(25.5f, 0, 80));
        LineaMuros(secreto, new Vector3(36.5f, 0, 70), new Vector3(36.5f, 0, 80));
        C.Colocar(C.Old("Factory_Old_Roof_Tile"), secreto, 0, new Vector3(31, C.AltoMuro, 75), new Vector3(0.5f, 0, 0.5f));
        var panel = Porton(secreto, "Panel_Secreto", new Vector3(31, 0, 70.5f), 0f, -0.25f);
        panel.AddComponent<PanelSecreto>();
        C.Luz(secreto, "Luz_Grieta", new Vector3(31, 2.5f, 69.3f), new Color(0.3f, 0.9f, 1f), 1.5f, 3.5f);
        C.Luz(secreto, "Luz_Alcoba", new Vector3(31, 4f, 75.5f), new Color(0.3f, 0.9f, 1f), 3f, 8f);
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(29, 1.2f, 76), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(33.5f, 1.2f, 77.5f), "Registro 04 — Laboratorio",
            "Prueba 17: la descarga de los robots de mantenimiento abre los paneles magnéticos. Escondimos aquí las piezas " +
            "de repuesto. Recordatorio: la torreta de la sala 2 se puede desconectar desde el panel de la entrada " +
            "antes de cruzar las placas.");

        // Sala 2: placas electrificadas, torreta y nodo C.
        var sala2 = C.Grupo(g, "Sala2_Placas");
        var panelTorreta = Panel(sala2, "Panel_Torreta", new Vector3(38.5f, 0, 42.5f), 0, "Desconectar torreta", "Torreta desconectada", true);
        var suelo = SueloElectrico(sala2, "Placas_Electrificadas", new Vector3(46, 0, 55), new Vector2(20, 10));
        nodos[2] = Nodo(sala2, "Nodo_C_Laboratorio", new Vector3(46, 0, 66));
        torretaLab = Torreta(sala2, "Torreta_Laboratorio", new Vector3(53.5f, 0, 66.5f), 200f, true);
        Set(panelTorreta, "desactivar", new Object[] { torretaLab });
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(54, 1f, 43), "", "");
        C.Luz(sala2, "Luz_Lab_2", new Vector3(46, 6.5f, 45), new Color(0.6f, 0.85f, 1f), 2.5f, 12f);
    }

    // =====================================================================
    // E. Muelle de carga y exterior: secuencia final
    // =====================================================================

    static void ConstruirMuelle(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(15, 0, 80.5f), new Vector3(45, 0, 80.5f));
        LineaMuros(muros, new Vector3(45.5f, 0, 80), new Vector3(45.5f, 0, 130), new[] { 95f });         // hacia la fundición (atajo)
        LineaMuros(muros, new Vector3(-15, 0, 130.5f), new Vector3(45, 0, 130.5f), new[] { 20f });

        CrearCheckpoint(raizJuego, "PuntoControl_Muelle", new Vector3(0, 0, 84), 0);

        // Ruta elevada al oeste: escalera de 2 m, bloque, rampa hasta lo alto de un contenedor (secreto).
        var elevada = C.Grupo(g, "Ruta_Elevada");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", elevada, 180, new Vector3(-10, 0, 91), new Vector3(0.5f, 0, 1), "Escalera_2m");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", elevada, 0, new Vector3(-10, 0, 96), new Vector3(0.5f, 0, 0.5f), "Bloque_2m_Muelle");
        Rampa(elevada, C.Prop("Ramp_Plane_Tile"), new Vector3(-10, 2f, 101), 15.011f);
        C.Colocar(C.Prop("Container_01_Green"), elevada, 0, new Vector3(-10, 0, 116), new Vector3(0.5f, 0, 0), "Contenedor_Mirador");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(-10, 6.3f, 126), "", "");

        // Plataforma de la palanca de evacuación (este).
        var palancaZona = C.Grupo(g, "Plataforma_Evacuacion");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m", palancaZona, 0, new Vector3(40, 0, 89), new Vector3(0.5f, 0, 0.5f));
        EscaleraOrientada(palancaZona, "Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m_Stairs", new Vector3(32.5f, 0, 89), Vector3.right, "Escalera_Evacuacion");
        var palanca = Panel(palancaZona, "Palanca_Evacuacion", new Vector3(42, 1, 89), -90, "Activar evacuación de emergencia", "", true);
        Set(palanca, "objetivoQueCompleta", "emergencia");

        // Pasillo final entre contenedores con dos prensas y vapor antes del portón.
        var pasillo = C.Grupo(g, "Pasillo_Final");
        foreach (float x in new[] { 14.93f, 25.07f })
        {
            C.Colocar(C.Prop("Container_01_Red"), pasillo, 0, new Vector3(x, 0, 104.8f), new Vector3(0.5f, 0, 0));
            C.Colocar(C.Prop("Container_01_Gray"), pasillo, 0, new Vector3(x, 0, 130f), new Vector3(0.5f, 0, 1));
        }
        peligrosMuelle.Add(CrearPrensa(pasillo, "Prensa_1", new Vector3(20, 0, 110.5f), 0f));
        peligrosMuelle.Add(CrearPrensa(pasillo, "Prensa_2", new Vector3(20, 0, 120f), 1.5f));
        peligrosMuelle.Add(Ventila(pasillo, "Vapor_Porton", new Vector3(20, 0, 126.5f), 5f, 0.7f));
        C.Colocar(C.Prop("Advert_Panel_Pillar_Symmetry"), pasillo, 0, new Vector3(9, 0, 103), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Big"), pasillo, 0, new Vector3(16.5f, 0, 102.5f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Big"), pasillo, 0, new Vector3(23.5f, 0, 102.5f), new Vector3(0.5f, 0, 0.5f));

        portonFinal = Porton(muros, "Porton_Exterior", new Vector3(20, 0, 130.5f), 0f, -0.25f).GetComponent<CompuertaDeslizante>();
        Set(portonFinal, "duracion", 6f);
        torretaMuelle = Torreta(g, "Torreta_Muelle", new Vector3(32, 0, 102), 260f, false);

        // Atrezo del muelle.
        var atrezo = C.Grupo(g, "Atrezo");
        C.Colocar(C.Prop("Container_01_White"), atrezo, 90, new Vector3(35, 0, 120), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Yellow"), atrezo, 90, new Vector3(35, 5.16f, 120), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Support_Bars_Pile"), atrezo, 0, new Vector3(5, 0, 96), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cable_Spool"), atrezo, 0, new Vector3(28, 0, 84), new Vector3(0.5f, 0, 0.5f));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(8, 1f, 92), "", "");

        // Luces de emergencia (apagadas hasta la alarma) y la luz verde del portón.
        var luces = C.Grupo(g, "Luces");
        foreach (var p in new[] { new Vector3(0, 6, 95), new Vector3(20, 6.5f, 100), new Vector3(38, 6, 112), new Vector3(20, 8, 127) })
            lucesEmergencia.Add(C.Luz(luces, "Luz_Emergencia", p, new Color(1f, 0.15f, 0.1f), 4f, 16f));
        C.Luz(luces, "Luz_Porton_Exterior", new Vector3(20, 9, 128.5f), new Color(0.35f, 1f, 0.5f), 4f, 12f);
        C.Luz(luces, "Luz_Palanca", new Vector3(42, 4, 89), new Color(1f, 0.3f, 0.2f), 3f, 7f);

        var sec = new GameObject("Secuencia_Escape");
        sec.transform.SetParent(g, false);
        secuencia = sec.AddComponent<SecuenciaEscape>();
        Set(palanca, "activar", new Object[] { secuencia });

        patrullaMuelle = Puntos(g, "PatrullaCentinela_Muelle",
            new Vector3(4, 0, 89), new Vector3(28, 0, 90), new Vector3(29, 0, 99), new Vector3(4, 0, 100));
    }

    static void ConstruirExteriorAmpliado(Transform g)
    {
        // Suelo: anillo de baldosas de 50 m alrededor de las que ya pone la base (x -75..75, z -10..140).
        var suelo = C.Grupo(g, "Suelo_Exterior");
        string[] variantes = { "Ground_Tile_50x50m_2", "Ground_Tile_50x50m_3", "Ground_Tile_50x50m_1", "Ground_Tile_50x50m_4" };
        int v = 0;
        for (float x = -150; x <= 150; x += 50)
            for (float z = -85; z <= 215; z += 50)
            {
                if (x >= -50 && x <= 50 && z >= 15 && z <= 115) continue; // ya cubierto por la base
                C.Colocar("Industrial_Zone_Tiles_And_Walls/" + variantes[v++ % variantes.Length], suelo, 0, new Vector3(x, 0, z), new Vector3(0.5f, 1f, 0.5f));
            }

        // Norte (más allá de la salida del sector exterior): chimeneas, silos y un edificio a medio construir.
        var norte = C.Grupo(g, "Norte");
        C.Colocar(C.Old("Factory_Old_Smokestack"), norte, 0, new Vector3(20, 0, 230), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Old("Factory_Old_Smokestack"), norte, 0, new Vector3(-55, 0, 205), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Silo_Big_1_Composed"), norte, 0, new Vector3(-95, 0, 140), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Silo_Big_1_Composed"), norte, 0, new Vector3(-100, 0, 185), new Vector3(0.5f, 0, 0.5f));
        Esqueleto(C.Grupo(norte, "Edificio_En_Obra"), new Vector3(70, 0, 160));

        // Este: arcos de celosía roja y pilas de contenedores, como en las referencias del muelle.
        var este = C.Grupo(g, "Este");
        foreach (float x in new[] { 135f, 152f, 169f })
            C.Colocar("Industrial_Zone_Canal/Canal_Support_Arc", este, 0, new Vector3(x, 0, 120), new Vector3(0.5f, 0, 1));
        string[] colores = { "Container_01_Red", "Container_01_Blue_Yellow", "Container_01_Gray", "Container_01_Green", "Container_01_White", "Container_01_Yellow" };
        int c = 0;
        foreach (float z in new[] { 10f, 30f, 50f, 90f, 110f })
            for (int piso = 0; piso < 1 + (int)(z / 10f) % 3; piso++)
                C.Colocar(C.Prop(colores[c++ % colores.Length]), este, 0, new Vector3(120, piso * 5.16f, z), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Electric_Pillar_Set"), este, 90, new Vector3(114, 0, -20), new Vector3(0.5f, 0, 0));

        // Oeste: un hangar redondeado largo y silos pequeños.
        var oeste = C.Grupo(g, "Oeste");
        foreach (float z in new[] { 30f, 55f, 80f })
            C.Colocar("Industrial_Zone_Hangar_Rounded/Hangar_Rounded_Tile", oeste, 0, new Vector3(-115, 0, z), new Vector3(0.5f, 0, 0.5f));
        C.Colocar("Industrial_Zone_Hangar_Rounded/Hangar_Rounded_Facewall", oeste, 0, new Vector3(-115, 0, 17.5f), new Vector3(0.5f, 0, 1));
        C.Colocar("Industrial_Zone_Hangar_Rounded/Hangar_Rounded_Facewall", oeste, 180, new Vector3(-115, 0, 92.5f), new Vector3(0.5f, 0, 0));
        foreach (var p in new[] { new Vector3(-80, 0, 100), new Vector3(-86, 0, 104), new Vector3(-80, 0, 110), new Vector3(-75, 0, -5) })
            C.Colocar(C.Prop("Silo_Small_1"), oeste, 0, p, new Vector3(0.5f, 0, 0.5f));

        // Sur (detrás del inicio): tendido eléctrico y depósitos.
        var sur = C.Grupo(g, "Sur");
        C.Colocar(C.Prop("Electric_Pillar_Set"), sur, 0, new Vector3(-60, 0, -62), new Vector3(0, 0, 0.5f));
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), sur, 0, new Vector3(20, 0, -25), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), sur, 0, new Vector3(20, 0, -32), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Gray"), sur, 90, new Vector3(-30, 0, -55), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Red"), sur, 90, new Vector3(-30, 5.16f, -55), new Vector3(0.5f, 0, 0.5f));

        // La niebla, el cielo y la luz se configuran en Ambientar (ConstructorFabricaAmpliada.Ambientacion.cs).
    }

    /// <summary>Estructura de hormigón a medio construir (pilares, vigas y forjados del Construction Set).</summary>
    static void Esqueleto(Transform g, Vector3 origen)
    {
        const string Cs = "Industrial_Zone_Construction_Set/";
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                Vector3 p = origen + new Vector3(i * 9f, 0, j * 9f);
                C.Colocar(Cs + (j == 2 ? "Construction_Set_Column_With_Armature" : "Construction_Set_Column"), g, 0, p, new Vector3(0.5f, 0, 0.5f));
                if (i < 2 && j < 2) C.Colocar(Cs + "Construction_Set_Slab", g, 0, p + new Vector3(4.5f, 10f, 4.5f), new Vector3(0.5f, 0, 0.5f));
            }
        for (int j = 0; j < 3; j++)
            C.Colocar(Cs + "Construction_Set_Girder", g, 0, origen + new Vector3(9f, 10f, j * 9f), new Vector3(0.5f, 1, 0.5f));
        C.Colocar(Cs + "Construction_Set_Wall", g, 0, origen + new Vector3(9f, 0, -0.5f), new Vector3(0.5f, 0, 1));
    }

    /// <summary>Detalles industriales por zona: cerchas bajo los techos, tuberías, aisladores, palés y bidones.</summary>
    static void Decorar(Transform nivel)
    {
        var deco = C.Grupo(nivel, "Decoracion");

        // Cerchas metálicas bajo los techos (sin colisión, por encima del alcance de R-01).
        var cerchas = C.Grupo(deco, "Cerchas");
        foreach (var tramo in new[] { new Vector4(-15, 15, 0, 20), new Vector4(-56, -16, 20, 70), new Vector4(16, 56, 40, 70), new Vector4(-15, 15, 50, 70),
                                       new Vector4(-56, -16, -40, 20), new Vector4(-56, -16, 110, 150) })
            for (float z = tramo.z + 5; z < tramo.w; z += 10)
                for (float x = tramo.x + 5; x < tramo.y; x += 10)
                    SinColliders(C.Colocar(C.Old("Factory_Old_Roof_Metal_Bar_Support"), cerchas, 0, new Vector3(x, C.AltoMuro - 2.5f, z), new Vector3(0.5f, 0, 0.5f)));

        // Tuberías finas a lo largo de los muros: tramos continuos de Pipe_Tile_Long a escala 0.35
        // (3.5 m de largo y 1.3 m de diámetro), por encima del alcance de R-01.
        var tub = C.Grupo(deco, "Tuberias_Muros");
        void Tuberia(Vector3 desde, Vector3 hasta)
        {
            bool enX = Mathf.Abs(hasta.x - desde.x) > Mathf.Abs(hasta.z - desde.z);
            float largo = enX ? Mathf.Abs(hasta.x - desde.x) : Mathf.Abs(hasta.z - desde.z);
            Vector3 dir = (hasta - desde).normalized;
            for (float s = 1.75f; s <= largo - 1.75f + 0.01f; s += 3.5f)
                SinColliders(C.Colocar(C.Prop("Pipe_Tile_Long"), tub, enX ? 0 : 90, desde + dir * s, new Vector3(0.5f, 0.5f, 0.5f), null, 0.35f));
        }
        Tuberia(new Vector3(-55.2f, 5.8f, 21f), new Vector3(-55.2f, 5.8f, 56f));   // almacén, muro oeste
        Tuberia(new Vector3(-55f, 6.2f, 60.8f), new Vector3(-20f, 6.2f, 60.8f));   // pasillos, muro sur
        Tuberia(new Vector3(55.2f, 5.8f, 50f), new Vector3(55.2f, 5.8f, 69f));     // laboratorio, muro este (sin cruzar el hueco de z 45)
        Tuberia(new Vector3(37f, 6.2f, 40.8f), new Vector3(55f, 6.2f, 40.8f));     // laboratorio, muro sur sala 2
        Tuberia(new Vector3(14.2f, 6f, 1f), new Vector3(14.2f, 6f, 19f));          // taller, muro este

        // Laboratorio: banco de aisladores y bobinas junto a los muros.
        var lab = C.Grupo(deco, "Laboratorio");
        for (int i = 0; i < 4; i++)
            C.Colocar(C.Prop("Electric_Pillar_Element"), lab, 0, new Vector3(17.9f, 0, 45.5f + i * 1f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Small_Room_Electric_Props", lab, 180, new Vector3(36.5f, 0.3f, 60), new Vector3(0, 0, 0.5f));
        C.Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Small_Room_Electric_Props", lab, 0, new Vector3(56, 0.3f, 60), new Vector3(1, 0, 0.5f));
        C.Colocar(C.Prop("Cable_Spool"), lab, 0, new Vector3(39f, 0, 68f), new Vector3(0.5f, 0, 0.5f));

        // Almacén: bidones, barras y conos (fuera de huecos de paso y de los puntos de patrulla).
        var alm = C.Grupo(deco, "Almacen");
        foreach (var p in new[] { new Vector3(-54.5f, 0, 21.5f), new Vector3(-53.4f, 0, 21.8f), new Vector3(-54.3f, 0, 23f), new Vector3(-17.3f, 0, 48f), new Vector3(-17.5f, 0, 49.2f) })
            C.Colocar(C.Prop("Container_Small_Cylinder"), alm, p.x * 7f, p, new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Support_Bars_Pile"), alm, 90, new Vector3(-54.5f, 0, 54.5f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Small"), alm, 0, new Vector3(-55.3f, 0, 58.6f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Small"), alm, 0, new Vector3(-46.7f, 0, 58.6f), new Vector3(0.5f, 0, 0.5f));

        // Calderas: bidones junto a las calderas.
        var cal = C.Grupo(deco, "Calderas");
        foreach (var p in new[] { new Vector3(-30, 0, 72), new Vector3(-31.2f, 0, 72.4f), new Vector3(-54.5f, 0, 72) })
            C.Colocar(C.Prop("Container_Small_Cylinder"), cal, 0, p, new Vector3(0.5f, 0, 0.5f));

        // Muelle: palés, barreras y depósitos junto al muro este.
        var mue = C.Grupo(deco, "Muelle");
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), mue, 90, new Vector3(43, 0, 108), new Vector3(0.5f, 0, 0.5f));
        for (int i = 0; i < 3; i++)
            C.Colocar(C.Prop("Wooden_Plate"), mue, i * 25, new Vector3(2, 0.2f * i, 120), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Road_Blocker_05"), mue, 0, new Vector3(0, 0, 113), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cone_Big"), mue, 0, new Vector3(3, 0, 108), new Vector3(0.5f, 0, 0.5f));
    }

    // =====================================================================
    // NavMesh y enemigos
    // =====================================================================

    static void HornearNavMesh(Scene escena, Transform nivel)
    {
        var go = new GameObject("NavMesh_Nivel");
        go.transform.SetParent(nivel, false);
        var superficie = go.AddComponent<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.All;
        superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

        // Los triggers (zonas, recogibles, checkpoints...) y el jugador no deben convertirse en obstáculos.
        var apagados = new List<GameObject>(excluirNavMesh);
        foreach (string n in new[] { "Player", "ZonaCaida", "Exit" }) { var r = C.Raiz(escena, n); if (r != null) apagados.Add(r); }
        foreach (var o in apagados) o.SetActive(false);
        superficie.BuildNavMesh();
        foreach (var o in apagados) o.SetActive(true);

        string rutaEscena = escena.path; // cada nivel guarda su NavMesh junto a su escena
        string carpeta = Path.Combine(Path.GetDirectoryName(rutaEscena), Path.GetFileNameWithoutExtension(rutaEscena)).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder(Path.GetDirectoryName(rutaEscena).Replace('\\', '/'), Path.GetFileNameWithoutExtension(rutaEscena));
        string ruta = carpeta + "/NavMesh_Nivel.asset";
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(superficie.navMeshData, ruta);
        C.Informe.Add("NavMesh horneado y guardado en " + ruta);
    }

    static void CrearEnemigos(Transform g)
    {
        Dron(g, "Dron_Almacen", new Vector3(-19.5f, 0, 50), patrullaAlmacen);
        Dron(g, "Dron_Calderas", new Vector3(-20, 0, 90), patrullaCalderas);
        Centinela(g, "Centinela_Muelle", new Vector3(16, 0, 95), patrullaMuelle);
        CrearEnemigosExpansion(g);
    }

    // =====================================================================
    // Sistemas: jugador, objetivos, HUD, interruptor y salida
    // =====================================================================

    /// <summary>Componentes de R-01 comunes a los dos niveles: vida, interacción, sonido, animación y estilo.</summary>
    static void ConfigurarJugador(Scene escena)
    {
        var jugador = C.Raiz(escena, "Player");
        jugador.AddComponent<PlayerHealth>();
        jugador.AddComponent<Interactor>();
        jugador.AddComponent<SonidoPulso>();

        // El modelo robotSphere trae el script de demostración del paquete (lee el teclado y fuerza la
        // rotación del modelo). Se desactiva en esta escena y AnimacionRobot conecta el Animator al movimiento.
        foreach (var demo in jugador.GetComponentsInChildren<RobotFreeAnim>(true)) demo.enabled = false;
        var anim = jugador.AddComponent<AnimacionRobot>();
        var animator = jugador.GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            Set(anim, "animator", animator);
            if (animator.GetComponent<IgnorarMovimientoRaiz>() == null) animator.gameObject.AddComponent<IgnorarMovimientoRaiz>();
            C.Informe.Add("Animación del robot conectada a " + animator.name + " (RobotFreeAnim desactivado en la escena).");
            ConfigurarAparienciaRobot(animator.gameObject);
        }
    }

    static void ConfigurarSistemas(Scene escena)
    {
        ConfigurarJugador(escena);
        // Al ganar, la pantalla de victoria ofrece pasar al segundo nivel (el Núcleo).
        var victoria = Object.FindAnyObjectByType<VictoryScreen>();
        if (victoria != null) Set(victoria, "siguienteEscena", CatalogoNiveles.Siguiente(CatalogoNiveles.EscenaNivel1));

        var gestor = C.Raiz(escena, "GestorNivel");
        var objetivos = gestor.AddComponent<ObjectiveManager>();
        DefinirObjetivos(objetivos, new[]
        {
            ("explorar", "Explora el taller y entra en la nave de producción", 1, false),
            ("tarjeta", "Recupera la tarjeta de acceso en el almacén (puerta oeste de producción)", 1, false),
            ("nodos", "Reactiva los nodos eléctricos con el pulso (E): calderas y laboratorio", 3, false),
            ("seguridad", "En el acceso eléctrico, activa el interruptor y abre la puerta de seguridad con el pulso", 1, false),
            ("emergencia", "Activa la palanca de evacuación en el muelle de carga", 1, false),
            ("escapar", "¡Cruza el sector exterior y escapa por la salida norte!", 1, false),
            // Objetivos opcionales de las zonas nuevas: no bloquean la misión principal.
            ("generadores", "Restaura los 3 generadores de la planta con el pulso", 3, true),
            ("vigilancia", "Desconecta la torreta del muelle desde el centro de seguridad", 1, true),
        });
        gestor.AddComponent<RegistroColeccionables>();
        gestor.AddComponent<GameplayHUD>();

        // El interruptor de la puerta de seguridad no tiene energía hasta reactivar los tres nodos.
        var interruptor = C.Raiz(escena, "Interruptor");
        var pulseSwitch = interruptor.GetComponent<PulseSwitch>();
        pulseSwitch.enabled = false;
        var activador = interruptor.AddComponent<ActivadorPorObjetivo>();
        Set(activador, "objetivo", "nodos");
        Set(activador, "habilitar", new Object[] { pulseSwitch });
        Set(activador, "mensaje", "Energía restaurada: el interruptor de seguridad vuelve a funcionar");
        var luzInterruptor = GameObject.Find("Luz_Interruptor");
        if (luzInterruptor != null) Set(activador, "indicador", luzInterruptor.GetComponent<Light>());
        VestirInterruptor(escena);

        var observador = gestor.AddComponent<ObjetivoPuertaAbierta>();
        Set(observador, "puerta", C.Raiz(escena, "Puerta").GetComponent<PulseDoor>());

        // Secuencia final.
        Set(secuencia, "portonFinal", portonFinal);
        Set(secuencia, "lucesEmergencia", lucesEmergencia.ToArray());
        Set(secuencia, "activarDefensas", new Object[] { torretaMuelle });
        Set(secuencia, "acelerar", peligrosMuelle.ToArray());

        // La salida pasa al portón norte del sector exterior.
        var salida = C.Raiz(escena, "Exit");
        salida.transform.position = SalidaExterior;
        salida.transform.localScale = new Vector3(7f, 5f, 2f); // detrás del portón animado (SalidaFinal)

        ConectarExpansion(escena);
    }

    static void DefinirObjetivos(ObjectiveManager m, (string id, string texto, int req, bool opcional)[] lista)
    {
        var so = new SerializedObject(m);
        var p = so.FindProperty("objetivos");
        p.arraySize = lista.Length;
        for (int i = 0; i < lista.Length; i++)
        {
            var e = p.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("id").stringValue = lista[i].id;
            e.FindPropertyRelative("descripcion").stringValue = lista[i].texto;
            e.FindPropertyRelative("requerido").intValue = lista[i].req;
            e.FindPropertyRelative("opcional").boolValue = lista[i].opcional;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // =====================================================================
    // Piezas de juego
    // =====================================================================

    /// <summary>Compuerta tipo persiana (7 x 5.76 m) dentro de un Factory_Old_Door_Frame, con tablones encima.</summary>
    static GameObject Porton(Transform g, string nombre, Vector3 centroSuelo, float rotY, float desplazamiento)
    {
        Quaternion rot = Quaternion.Euler(0, rotY, 0);
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.SetPositionAndRotation(centroSuelo + Vector3.up * (C.AltoPuerta / 2f) + rot * new Vector3(0, 0, desplazamiento), rot);
        var caja = raiz.AddComponent<BoxCollider>();
        caja.size = new Vector3(C.AnchoHueco, C.AltoPuerta, 0.5f);
        var visual = C.Colocar("Industrial_Zone_Hangar_Rounded/Hangar_Rounded_Facewall_Door_2", raiz.transform, rotY, raiz.transform.position, new Vector3(0.5f, 0.5f, 0.5f), "Porton_Visual", C.EscalaPorton);
        foreach (var c in visual.GetComponentsInChildren<Collider>()) c.enabled = false;
        var compuerta = raiz.AddComponent<CompuertaDeslizante>();
        Set(compuerta, "alturaApertura", C.AltoPuerta + 0.3f);

        // Zona de interacción a ambos lados: el collider sólido queda dentro del grosor del marco
        // y el Interactor no lo alcanzaría desde el suelo.
        var zonaUso = new GameObject("Zona_Interaccion");
        zonaUso.transform.SetParent(raiz.transform, false);
        zonaUso.transform.localPosition = new Vector3(0, -C.AltoPuerta / 2f + 1.5f, 0);
        var trigger = zonaUso.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(C.AnchoHueco, 3f, 5f);
        excluirNavMesh.Add(zonaUso);

        // Tablones fijos que cierran el hueco del marco por encima de la compuerta (en la otra mitad del grosor).
        for (int i = 0; i < 2; i++)
            C.Colocar(C.Old("Factory_Old_Wood_Planks"), g, rotY, centroSuelo + Vector3.up * (C.AltoPuerta + 3.667f * i) - rot * new Vector3(0, 0, desplazamiento), new Vector3(0.5f, 0, 0.5f));
        return raiz;
    }

    static NodoEnergia Nodo(Transform g, string nombre, Vector3 base_)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = base_;
        C.Colocar(C.Prop("Concrete_Pipe_Vertical_Short"), raiz.transform, 0, base_, new Vector3(0.5f, 0, 0.5f), "Base");
        C.Colocar(C.Prop("Electric_Pillar_Element"), raiz.transform, 0, base_ + Vector3.up * 2.17f, new Vector3(0.5f, 0, 0.5f), "Aislador");
        var luz = C.Luz(raiz.transform, "Luz_Nodo", base_ + Vector3.up * 3.6f, Color.red, 4f, 8f);
        var nodo = raiz.AddComponent<NodoEnergia>();
        Set(nodo, "luz", luz);
        return nodo;
    }

    static PanelInteractivo Panel(Transform g, string nombre, Vector3 suelo, float rotY, string texto, string mensaje, bool conLuz)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.SetPositionAndRotation(suelo, Quaternion.Euler(0, rotY, 0));
        C.Colocar(C.Prop("Road_Blocker_04"), raiz.transform, rotY, suelo, new Vector3(0.5f, 0, 0.5f), "Consola");
        Caja(raiz.transform, "Pantalla", suelo + Vector3.up * 1.4f, new Vector3(1.2f, 0.5f, 0.12f), rotY, matAmbar);
        var zonaUso = new GameObject("Zona_Interaccion");
        zonaUso.transform.SetParent(raiz.transform, false);
        var trigger = zonaUso.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0, 1, 0);
        trigger.size = new Vector3(2.5f, 2f, 2.5f);
        excluirNavMesh.Add(zonaUso);
        var panel = raiz.AddComponent<PanelInteractivo>();
        Set(panel, "texto", texto);
        Set(panel, "mensaje", mensaje);
        if (conLuz) Set(panel, "indicador", C.Luz(raiz.transform, "Indicador", suelo + Vector3.up * 2.2f, Color.red, 2f, 4f));
        return panel;
    }

    static void CrearCheckpoint(Transform g, string nombre, Vector3 suelo, float rotY)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.SetPositionAndRotation(suelo, Quaternion.Euler(0, rotY, 0));
        var placa = C.Colocar(C.Prop("Ramp_Plane_Top_Half_Tile"), raiz.transform, rotY, suelo, new Vector3(0.5f, 0, 0.5f), "Placa", 0.3f);
        foreach (var c in placa.GetComponentsInChildren<Collider>()) c.enabled = false;
        var t = raiz.AddComponent<BoxCollider>();
        t.isTrigger = true; t.center = new Vector3(0, 1.5f, 0); t.size = new Vector3(4f, 3f, 4f);
        var cp = raiz.AddComponent<global::Checkpoint>();
        Set(cp, "luz", C.Luz(raiz.transform, "Luz", suelo + Vector3.up * 2.5f, Color.yellow, 2f, 4f));
        excluirNavMesh.Add(raiz);
    }

    static void Zona(Transform g, string nombre, Vector3 centro, Vector3 tam, string objetivo, string mensaje)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(g, false);
        go.transform.position = centro;
        var b = go.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = tam;
        var z = go.AddComponent<ZonaObjetivo>();
        Set(z, "objetivo", objetivo);
        Set(z, "mensaje", mensaje);
        excluirNavMesh.Add(go);
    }

    static Recogible CrearRecogible(Transform g, Recogible.TipoRecogible tipo, Vector3 pos, string titulo, string texto)
    {
        var raiz = new GameObject(tipo + "_" + g.childCount);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = pos;
        var s = raiz.AddComponent<SphereCollider>(); s.isTrigger = true; s.radius = 0.9f;

        switch (tipo)
        {
            case global::Recogible.TipoRecogible.Componente:
                SinColliders(C.Colocar(C.Prop("Electric_Pillar_Element"), raiz.transform, 0, pos, new Vector3(0.5f, 0.5f, 0.5f), "Visual", 0.3f));
                Esfera(raiz.transform, "Brillo", Vector3.zero, 0.25f, matAmbar);
                break;
            case global::Recogible.TipoRecogible.Bateria:
                VisualBateria(raiz.transform, pos);
                break;
            case global::Recogible.TipoRecogible.Tarjeta:
                VisualTarjeta(raiz.transform, pos);
                break;
            case global::Recogible.TipoRecogible.Registro:
                Caja(raiz.transform, "Terminal", pos, new Vector3(0.6f, 0.4f, 0.06f), 0, matCian);
                break;
        }
        var r = raiz.AddComponent<global::Recogible>();
        Set(r, "tipo", (int)tipo);
        Set(r, "titulo", titulo);
        Set(r, "contenido", texto);
        Set(r, "girar", tipo != global::Recogible.TipoRecogible.Registro);
        excluirNavMesh.Add(raiz);
        return r;
    }

    static VentilaVapor Ventila(Transform g, string nombre, Vector3 suelo, float ancho, float desfase)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = suelo;
        SinColliders(C.Colocar(C.Prop("Ramp_Plane_Top_Half_Tile"), raiz.transform, 0, suelo, new Vector3(0.5f, 0, 0.5f), "Rejilla", 0.22f));
        var zonaGO = new GameObject("Zona");
        zonaGO.transform.SetParent(raiz.transform, false);
        zonaGO.transform.position = suelo + Vector3.up * 1.5f;
        var zona = zonaGO.AddComponent<BoxCollider>(); zona.isTrigger = true; zona.size = new Vector3(ancho, 3f, 2.4f);
        excluirNavMesh.Add(zonaGO);

        var chorro = Particulas(raiz.transform, "Chorro", suelo, new Color(0.9f, 0.92f, 0.95f, 0.55f), 70f, 7f, 0.55f, 1.1f, new Vector3(ancho * 0.8f, 0.1f, 1.6f));
        var escape = Particulas(raiz.transform, "Escape", suelo, new Color(0.9f, 0.92f, 0.95f, 0.35f), 12f, 2f, 0.6f, 0.5f, new Vector3(ancho * 0.6f, 0.1f, 1f));
        var luz = C.Luz(raiz.transform, "Aviso", suelo + Vector3.up * 0.4f, new Color(1f, 0.6f, 0.1f), 3f, 4f);

        var v = raiz.AddComponent<VentilaVapor>();
        Set(v, "zona", zona);
        Set(v, "chorro", chorro);
        Set(v, "escape", escape);
        Set(v, "luzAviso", luz);
        Set(v, "tiempoInactivo", 3f);
        Set(v, "tiempoAviso", 1f);
        Set(v, "tiempoPeligro", 1.8f);
        Set(v, "desfase", desfase);
        return v;
    }

    static SueloElectrificado SueloElectrico(Transform g, string nombre, Vector3 centro, Vector2 tam)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = centro;
        for (float x = -tam.x / 2 + 5; x < tam.x / 2; x += 10)
            for (float z = -tam.y / 2 + 5; z < tam.y / 2; z += 10)
                C.Colocar(C.Prop("Ramp_Plane_Top_Tile"), raiz.transform, 0, centro + new Vector3(x, 0, z), new Vector3(0.5f, 0, 0.5f), "Placa");
        var zonaGO = new GameObject("Zona");
        zonaGO.transform.SetParent(raiz.transform, false);
        zonaGO.transform.position = centro + Vector3.up * 1f;
        var zona = zonaGO.AddComponent<BoxCollider>(); zona.isTrigger = true; zona.size = new Vector3(tam.x, 2f, tam.y);
        excluirNavMesh.Add(zonaGO);

        var luces = new[]
        {
            C.Luz(raiz.transform, "Luz_Placas_1", centro + new Vector3(-tam.x / 4, 0.8f, 0), Color.cyan, 3f, 9f),
            C.Luz(raiz.transform, "Luz_Placas_2", centro + new Vector3(tam.x / 4, 0.8f, 0), Color.cyan, 3f, 9f),
        };
        var chispas = Particulas(raiz.transform, "Chispas", centro + Vector3.up * 0.1f, new Color(0.4f, 0.9f, 1f, 1f), 80f, 3f, 0.25f, 0.12f, new Vector3(tam.x, 0.1f, tam.y));
        var s = raiz.AddComponent<SueloElectrificado>();
        Set(s, "zona", zona);
        Set(s, "luces", luces);
        Set(s, "chispas", chispas);
        Set(s, "tiempoInactivo", 2.6f);
        Set(s, "tiempoAviso", 1.2f);
        Set(s, "tiempoPeligro", 2f);
        return s;
    }

    static Prensa CrearPrensa(Transform g, string nombre, Vector3 suelo, float desfase)
    {
        const float recorrido = 3.4f;
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = suelo;
        var cabezal = new GameObject("Cabezal").transform;
        cabezal.SetParent(raiz.transform, false);
        cabezal.position = suelo + Vector3.up * recorrido;
        C.Colocar(C.Prop("Road_Blocker_04"), cabezal, 0, cabezal.position, new Vector3(0.5f, 0, 0.5f), "Placa_Prensa", 2f);
        C.Colocar("Industrial_Zone_Construction_Set/Construction_Set_Column", cabezal, 0, cabezal.position + Vector3.up * 2.28f, new Vector3(0.5f, 0, 0.5f), "Vastago");
        C.Colocar("Industrial_Zone_Construction_Set/Construction_Set_Girder", raiz.transform, 0, suelo + Vector3.up * 9.5f, new Vector3(0.5f, 0.5f, 0.5f), "Viga");

        var zonaGO = new GameObject("Zona");
        zonaGO.transform.SetParent(raiz.transform, false);
        zonaGO.transform.position = suelo + Vector3.up * 1.5f;
        var zona = zonaGO.AddComponent<BoxCollider>(); zona.isTrigger = true; zona.size = new Vector3(4f, 3f, 4f);
        excluirNavMesh.Add(zonaGO);
        var luz = C.Luz(raiz.transform, "Aviso", suelo + new Vector3(0, 6.2f, 0), new Color(1f, 0.15f, 0.1f), 5f, 8f);

        var p = raiz.AddComponent<global::Prensa>();
        Set(p, "zona", zona);
        Set(p, "cabezal", cabezal);
        Set(p, "recorrido", recorrido);
        Set(p, "luzAviso", luz);
        Set(p, "tiempoInactivo", 2.2f);
        Set(p, "tiempoAviso", 0.8f);
        Set(p, "tiempoPeligro", 1f);
        Set(p, "danio", 2);
        Set(p, "desfase", desfase);
        return p;
    }

    // =====================================================================
    // Geometría
    // =====================================================================

    /// <summary>Línea de muros Factory_Old_Wall de 10 m entre dos puntos alineados (largo múltiplo de 10).
    /// En los centros indicados se coloca un Factory_Old_Door_Frame (hueco de 7 x 12.5 m).</summary>
    static void LineaMuros(Transform g, Vector3 desde, Vector3 hasta, float[] huecos = null)
    {
        bool enX = Mathf.Abs(hasta.x - desde.x) > Mathf.Abs(hasta.z - desde.z);
        float a = enX ? Mathf.Min(desde.x, hasta.x) : Mathf.Min(desde.z, hasta.z);
        float b = enX ? Mathf.Max(desde.x, hasta.x) : Mathf.Max(desde.z, hasta.z);
        for (float c = a + 5; c < b; c += 10)
        {
            bool hueco = huecos != null && Array.IndexOf(huecos, c) >= 0;
            Vector3 centro = enX ? new Vector3(c, 0, desde.z) : new Vector3(desde.x, 0, c);
            C.Colocar(C.Old(hueco ? "Factory_Old_Door_Frame" : "Factory_Old_Wall"), g, enX ? 0 : 90, centro, new Vector3(0.5f, 0, 0.5f),
                      hueco ? "Hueco_" + (enX ? "x" : "z") + c : null);
        }
    }

    static void Techo(Transform g, float x0, float x1, float z0, float z1)
    {
        for (float x = x0 + 5; x < x1; x += 10)
            for (float z = z0 + 5; z < z1; z += 10)
                C.Colocar(C.Old("Factory_Old_Roof_Tile"), g, 0, new Vector3(x, C.AltoMuro, z), new Vector3(0.5f, 0, 0.5f));
    }

    /// <summary>Coloca una rampa que sube hacia +Z desde "inicio" (borde bajo). Mide su altura con
    /// rayos para elegir la orientación correcta en lugar de suponerla.</summary>
    static void Rampa(Transform g, string ruta, Vector3 inicio, float largo)
    {
        foreach (float rot in new[] { 0f, 180f })
        {
            var r = C.Colocar(ruta, g, rot, inicio, new Vector3(0.5f, 0, 0), "Rampa");
            Physics.SyncTransforms();
            float bajo = AlturaEn(r, inicio + new Vector3(0, 0, 0.5f));
            float alto = AlturaEn(r, inicio + new Vector3(0, 0, largo - 0.5f));
            if (alto > bajo + 1f)
            {
                // Ajusta la altura para que el borde bajo coincida con "inicio".
                r.transform.position += Vector3.up * (inicio.y - bajo);
                C.Informe.Add("Rampa orientada con rotY=" + rot + " (sube de " + bajo.ToString("F2") + " a " + alto.ToString("F2") + ")");
                return;
            }
            Object.DestroyImmediate(r);
        }
        throw new Exception("No se pudo orientar la rampa " + ruta);
    }

    static float AlturaEn(GameObject go, Vector3 p)
    {
        foreach (var c in go.GetComponentsInChildren<Collider>())
            if (c.Raycast(new Ray(new Vector3(p.x, 50, p.z), Vector3.down), out RaycastHit h, 100f)) return h.point.y;
        return float.NegativeInfinity;
    }

    /// <summary>
    /// Sustituye los colliders de un objeto por MeshColliders con su propia malla visible.
    /// Se usa en objetos huecos (silos sobre patas, postes con cartel) donde una caja crearía muros invisibles.
    /// </summary>
    static void ColliderDeMalla(GameObject go)
    {
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
    }

    /// <summary>
    /// Ajusta a su malla los prefabs cuyo collider no coincide con lo visible (detectados con
    /// DiagnosticoColisiones): la caja del poste con cartel es más ancha que el poste y la cápsula de la
    /// bobina sobresale 0.5 m por encima.
    /// </summary>
    static void AjustarPostes(Transform nivel)
    {
        // Se identifica el prefab de origen (no el nombre del objeto, que puede haberse cambiado).
        var ajustar = new HashSet<string> { "Advert_Panel_Pillar_Symmetry", "Cable_Spool", "Electric_Pillar_Set_No_Cables" };
        foreach (var t in nivel.GetComponentsInChildren<Transform>(true))
        {
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
            var origen = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
            if (origen != null && ajustar.Contains(origen.name)) ColliderDeMalla(t.gameObject);
        }
    }

    /// <summary>Elimina el atrezo (no muros ni suelo) cuyos bounds tocan la caja indicada.</summary>
    static void Despejar(Transform nivel, Bounds caja)
    {
        var borrar = new List<GameObject>();
        foreach (Transform zona in nivel)
        {
            if (zona.name == "Estructura" || zona.name == "Suelo" || zona.name == "Iluminacion" || zona.name == "Jugabilidad") continue;
            foreach (var t in zona.GetComponentsInChildren<Transform>())
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) && C.Medir(t.gameObject).Intersects(caja))
                    borrar.Add(t.gameObject);
        }
        foreach (var go in borrar) { C.Informe.Add("Despejado para abrir paso: " + go.name); Object.DestroyImmediate(go); }
    }

    static GameObject Buscar(Transform nivel, string zona, string nombre)
    {
        var z = nivel.Find(zona);
        if (z == null) return null;
        foreach (var t in z.GetComponentsInChildren<Transform>()) if (t.name == nombre) return t.gameObject;
        return null;
    }

    static Transform[] Puntos(Transform g, string nombre, params Vector3[] posiciones)
    {
        var grupo = C.Grupo(g, nombre);
        var res = new Transform[posiciones.Length];
        for (int i = 0; i < posiciones.Length; i++)
        {
            res[i] = new GameObject("Punto_" + i).transform;
            res[i].SetParent(grupo, false);
            res[i].position = posiciones[i];
        }
        return res;
    }

    // =====================================================================
    // Elementos visuales auxiliares (pequeños y sin colisión)
    // =====================================================================

    static void CrearMateriales()
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets/Materials", "Gameplay");
        matCian = Emisivo("Emisivo_Cian", new Color(0.3f, 0.9f, 1f));
        matRojo = Emisivo("Emisivo_Rojo", new Color(1f, 0.2f, 0.12f));
        matAmbar = Emisivo("Emisivo_Ambar", new Color(1f, 0.65f, 0.15f));
        matVerde = Emisivo("Emisivo_Verde", new Color(0.3f, 1f, 0.45f));
        matProyectil = Emisivo("Proyectil_Energia", new Color(1f, 0.55f, 0.15f));
        matParticulas = AssetDatabase.LoadAssetAtPath<Material>(MatParticulas);
        if (matParticulas == null) throw new Exception("No se encontró " + MatParticulas);
        string rutaLaser = CarpetaMateriales + "/Laser_Torreta.mat";
        matLaser = AssetDatabase.LoadAssetAtPath<Material>(rutaLaser);
        if (matLaser == null) { matLaser = new Material(matParticulas); AssetDatabase.CreateAsset(matLaser, rutaLaser); }
        CrearMaterialesEnemigos();
        PrepararModelosEnemigos();
    }

    static Material Emisivo(string nombre, Color color)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color * 0.6f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * 2.5f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Esfera(Transform padre, string nombre, Vector3 local, float diametro, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = nombre;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = local;
        go.transform.localScale = Vector3.one * diametro;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject Caja(Transform padre, string nombre, Vector3 pos, Vector3 tam, float rotY, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY, 0));
        go.transform.localScale = tam;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Light Foco(Transform padre, Color color)
    {
        var go = new GameObject("Foco");
        go.transform.SetParent(padre, false);
        go.transform.localRotation = Quaternion.Euler(25, 0, 0);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot; l.color = color; l.intensity = 3f; l.range = 12f; l.spotAngle = 75f;
        l.shadows = LightShadows.None;
        return l;
    }

    static ParticleSystem Particulas(Transform padre, string nombre, Vector3 pos, Color color, float tasa, float velocidad, float vida, float tamano, Vector3 area)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(-90, 0, 0));
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = true; main.startLifetime = vida; main.startSpeed = velocidad;
        main.startSize = tamano; main.startColor = color; main.maxParticles = 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = tasa;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(area.x, area.z, 0.1f);
        var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) }, new[] { new GradientAlphaKey(color.a, 0), new GradientAlphaKey(0, 1) });
        col.color = grad;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = matParticulas;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    static void SinColliders(GameObject go)
    {
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
    }

    // =====================================================================
    // SerializedObject
    // =====================================================================

    /// <summary>Asigna un campo serializado (también privado) y falla si no existe: así no se inventan propiedades.</summary>
    static void Set(Object o, string campo, object valor)
    {
        var so = new SerializedObject(o);
        var p = so.FindProperty(campo);
        if (p == null) throw new Exception(o.GetType().Name + " no tiene el campo serializado '" + campo + "'");
        switch (valor)
        {
            case float f: p.floatValue = f; break;
            case int i when p.propertyType == SerializedPropertyType.Enum: p.enumValueIndex = i; break;
            case int i: p.intValue = i; break;
            case bool b: p.boolValue = b; break;
            case string s: p.stringValue = s; break;
            case Color col: p.colorValue = col; break;
            case Vector3 v3: p.vector3Value = v3; break;
            case Object[] arr:
                p.arraySize = arr.Length;
                for (int k = 0; k < arr.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = arr[k];
                break;
            case Object ob: p.objectReferenceValue = ob; break;
            case null when p.propertyType == SerializedPropertyType.ObjectReference: p.objectReferenceValue = null; break;
            default: throw new Exception("Tipo no soportado para " + campo);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
