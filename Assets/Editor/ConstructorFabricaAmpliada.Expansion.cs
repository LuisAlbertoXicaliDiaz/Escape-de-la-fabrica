using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Expansión del mapa de Nivel_FabricaAmpliada (parte del constructor). Cinco zonas nuevas alrededor de la fábrica:
///
///   Almacén automatizado  x -56..-16, z -40..19   (desde el almacén; atajo al taller que se abre desde dentro)
///   Planta de generadores x  57..106, z  30..80   (desde la sala 2 del laboratorio; objetivo opcional)
///   Fundición             x  46..106, z  81..130  (desde la planta; atajo al muelle que se abre desde el muelle)
///   Centro de seguridad   x -56..-16, z 111..150  (desde calderas; acceso al muelle solo tras la puerta de seguridad)
///   Sector exterior       x -15..65,  z 131..190  (tras el portón del muelle: tramo final hasta la salida norte)
///
/// Ninguna zona nueva permite saltarse un objetivo principal: las conexiones con el muelle están condicionadas
/// y el exterior solo se alcanza por el portón que abre la palanca de evacuación.
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    static readonly Vector3 SalidaExterior = new Vector3(40, 2.5f, 193f);

    static Material matNaranja;
    static NodoEnergia[] generadores;
    static SueloElectrificado escoriaFundicion;
    static CompuertaDeslizante rejaPasarela;
    static PanelInteractivo panelVigilancia;
    static TorretaElectrica torretaFundicion, torretaSeguridad;
    static Transform[] patrullaAutomatizado, patrullaGeneradores, patrullaExterior;

    static void ReiniciarExpansion()
    {
        generadores = new NodoEnergia[3];
        escoriaFundicion = null; rejaPasarela = null; panelVigilancia = null;
        torretaFundicion = null; torretaSeguridad = null;
    }

    static void ConstruirExpansion(Transform nivel)
    {
        matNaranja = Emisivo("Emisivo_Naranja", new Color(1f, 0.42f, 0.08f));
        ConstruirAlmacenAutomatizado(C.Grupo(nivel, "Expansion_AlmacenAutomatizado"));
        ConstruirGeneradores(C.Grupo(nivel, "Expansion_PlantaGeneradores"));
        ConstruirFundicion(C.Grupo(nivel, "Expansion_Fundicion"));
        ConstruirCentroSeguridad(C.Grupo(nivel, "Expansion_CentroSeguridad"));
        ConstruirSectorExterior(C.Grupo(nivel, "Expansion_SectorExterior"));
        EtapaFinal(C.Grupo(nivel, "Expansion_EtapaFinal"));
    }

    // =====================================================================
    // 2. Almacén automatizado: columnas de contenedores, plataformas de carga, dron en pasillo abierto
    // =====================================================================

    static void ConstruirAlmacenAutomatizado(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(-56.5f, 0, -40), new Vector3(-56.5f, 0, 20));
        LineaMuros(muros, new Vector3(-56, 0, -40.5f), new Vector3(-16, 0, -40.5f));
        LineaMuros(muros, new Vector3(-15.5f, 0, -40), new Vector3(-15.5f, 0, 0));
        Techo(muros, -56, -16, -40, 20);

        // Atajo al taller (muro oeste del taller, z = 5): solo se desbloquea desde el almacén automatizado.
        var atajo = Porton(muros, "Atajo_Taller", new Vector3(-15.5f, 0, 5f), -90f, 0.25f);
        atajo.AddComponent<PuertaAtajo>();
        C.Luz(muros, "Luz_Atajo_Taller", new Vector3(-19, 5.5f, 5), new Color(0.3f, 0.9f, 1f), 3f, 8f);

        // Tres columnas de contenedores: pasillos de 6.4 y 5.8 m con cruces de 3.4 m para esconderse del dron.
        var carga = C.Grupo(g, "Contenedores");
        string[] colores = { "Container_01_Gray", "Container_01_Blue_Yellow", "Container_01_Red", "Container_01_Green", "Container_01_White", "Container_01_Yellow" };
        int c = 0;
        foreach (float x in new[] { -47f, -36f, -25f })
            foreach (float z in new[] { -38f, -22f })
            {
                C.Colocar(C.Prop(colores[c++ % colores.Length]), carga, 0, new Vector3(x, 0, z), new Vector3(0.5f, 0, 0), "Contenedor_Fila");
                if (x == -36f) C.Colocar(C.Prop(colores[c++ % colores.Length]), carga, 0, new Vector3(x, 5.16f, z), new Vector3(0.5f, 0, 0), "Contenedor_Apilado");
            }

        // Plataformas de carga: bloque de 1 m con escalera y, a 1.5 m de salto, otro de 2 m con la recompensa.
        var plat = C.Grupo(g, "Plataformas_Carga");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m", plat, 0, new Vector3(-25, 0, 10), new Vector3(0.5f, 0, 0.5f), "Plataforma_1m");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m_Stairs", plat, 180, new Vector3(-25, 0, 5), new Vector3(0.5f, 0, 1), "Escalera_Carga");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", plat, 0, new Vector3(-36.5f, 0, 10), new Vector3(0.5f, 0, 0.5f), "Plataforma_2m");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(-39f, 3.2f, 13f), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(-36.5f, 3.2f, 7f), "Registro 05 — Almacén automatizado",
            "Los brazos de carga dejaron de responder la misma noche que los drones. Desde entonces uno patrulla los pasillos " +
            "sin descanso. Si te ve, rompe la línea de visión entre los contenedores: investiga donde te vio por última vez " +
            "y luego vuelve a su ruta. Desde aquí se puede abrir la compuerta del taller.");
        C.Colocar(C.Prop("Shelf_Big_1"), plat, 0, new Vector3(-49, 0, 16.4f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), plat, 90, new Vector3(-53.5f, 0, 8), new Vector3(0.5f, 0, 0.5f));
        for (int i = 0; i < 3; i++)
            C.Colocar(C.Prop("Wooden_Plate"), plat, i * 30, new Vector3(-19, 0.2f * i, -12), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Support_Bars_Pile"), plat, 90, new Vector3(-30.5f, 0, -12), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_Big_Debris"), plat, 90, new Vector3(-41.5f, 0, -12), new Vector3(0.5f, 0, 0.5f));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-52.8f, 1f, -24f), "", "");

        foreach (var p in new[] { new Vector3(-24, 6.5f, -30), new Vector3(-48, 6.5f, -30), new Vector3(-24, 6.5f, 0), new Vector3(-46, 6.5f, 5) })
            C.Luz(g, "Luz_Automatizado", p, new Color(1f, 0.85f, 0.65f), 2.5f, 15f);
        CrearCheckpoint(raizJuego, "PuntoControl_AlmacenAutomatizado", new Vector3(-21, 0, -4), 0);

        patrullaAutomatizado = Puntos(g, "PatrullaDron_Automatizado",
            new Vector3(-52.8f, 0, -36), new Vector3(-52.8f, 0, -5), new Vector3(-19.2f, 0, -5), new Vector3(-19.2f, 0, -36), new Vector3(-36f, 0, -23.7f));
    }

    // =====================================================================
    // 3. Planta de generadores: plataformas a dos alturas con pasarela, placas que se pueden cortar, centinela
    // =====================================================================

    static void ConstruirGeneradores(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(56.5f, 0, 30), new Vector3(56.5f, 0, 40));
        LineaMuros(muros, new Vector3(56.5f, 0, 70), new Vector3(56.5f, 0, 80));
        LineaMuros(muros, new Vector3(56, 0, 29.5f), new Vector3(106, 0, 29.5f));
        LineaMuros(muros, new Vector3(106.5f, 0, 30), new Vector3(106.5f, 0, 80));
        LineaMuros(muros, new Vector3(46, 0, 80.5f), new Vector3(106, 0, 80.5f), new[] { 81f }); // compartido con la fundición

        CrearCheckpoint(raizJuego, "PuntoControl_Generadores", new Vector3(61, 0, 45), -90);
        ZonaDescubrir("Zona_Generadores", new Vector3(61, 2, 45), new Vector3(4, 4, 7), "generadores",
                      "Planta de generadores: restaura la energía para abrir la pasarela de la fundición");

        // Placas electrificadas entre la entrada y la escalera; un panel junto a la entrada las corta.
        var placas = SueloElectrico(g, "Placas_Generadores", new Vector3(73, 0, 50), new Vector2(10, 20));
        var panelPlacas = Panel(g, "Panel_Placas_Generadores", new Vector3(60, 0, 54), -90, "Cortar corriente de las placas", "Placas sin corriente", true);
        Set(panelPlacas, "desactivar", new Object[] { placas });

        // Plataformas de 2 m unidas por una pasarela de rejilla.
        var plat = C.Grupo(g, "Plataformas");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", plat, 0, new Vector3(89, 0, 45), new Vector3(0.5f, 0, 0.5f), "Plataforma_Generador_2");
        EscaleraOrientada(plat, "Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", new Vector3(79, 0, 45), Vector3.right, "Escalera_Generador_2");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", plat, 0, new Vector3(91, 0, 65), new Vector3(0.5f, 0, 0.5f), "Plataforma_Generador_3");
        Pasarela(plat, "Pasarela_Generadores", new Vector3(91, 2f, 50), new Vector3(91, 2f, 60), true, true);

        generadores[0] = Generador(g, "Generador_1", new Vector3(62, 0, 74));
        generadores[1] = Generador(g, "Generador_2", new Vector3(88, 2, 47));
        generadores[2] = Generador(g, "Generador_3", new Vector3(91, 2, 67));
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(94.5f, 3.2f, 68.5f), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(92, 3f, 42), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(59.5f, 1.2f, 36f), "Registro 06 — Planta de generadores",
            "La planta alimenta la fundición. Sin los tres generadores, la pasarela de inspección sigue bloqueada y la escoria " +
            "del suelo nunca se enfría. El centinela de esta sala es lento pero resistente: escóndete detrás de los depósitos.");

        // Depósitos como cobertura frente al centinela, transformadores y un poste eléctrico como referencia.
        var equipo = C.Grupo(g, "Equipos");
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), equipo, 0, new Vector3(70, 0, 68), new Vector3(0.5f, 0, 0.5f), "Deposito_Cobertura_1");
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), equipo, 0, new Vector3(78, 0, 62.5f), new Vector3(0.5f, 0, 0.5f), "Deposito_Cobertura_2");
        foreach (float z in new[] { 40f, 50f })
        {
            C.Colocar(C.Prop("Concrete_Pipe_Vertical_Short"), equipo, 0, new Vector3(101, 0, z), new Vector3(0.5f, 0, 0.5f), "Transformador");
            C.Colocar(C.Prop("Electric_Pillar_Element"), equipo, 90, new Vector3(101, 2.17f, z), new Vector3(0.5f, 0, 0.5f));
        }
        C.Colocar(C.Prop("Electric_Pillar_Set_No_Cables"), equipo, 0, new Vector3(101, 0, 33.5f), new Vector3(0.5f, 0, 0.5f), "Poste_Referencia");
        C.Colocar("Industrial_Zone_Hangar_Wooden/Hangar_Wooden_Small_Room_Electric_Props", equipo, 0, new Vector3(106, 0.3f, 72), new Vector3(1, 0, 0.5f));
        C.Colocar(C.Prop("Cable_Spool"), equipo, 0, new Vector3(66, 0, 34), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cable_Spool"), equipo, 0, new Vector3(98, 0, 77), new Vector3(0.5f, 0, 0.5f));

        foreach (var p in new[] { new Vector3(66, 6, 45), new Vector3(89, 6, 56), new Vector3(70, 6, 74) })
            C.Luz(g, "Luz_Generadores", p, new Color(0.45f, 0.85f, 1f), 3f, 14f);

        patrullaGeneradores = Puntos(g, "PatrullaCentinela_Generadores",
            new Vector3(62, 0, 62), new Vector3(83, 0, 57), new Vector3(83, 0, 76), new Vector3(66, 0, 77));
    }

    // =====================================================================
    // 1. Fundición: hornos, escoria caliente, pasarela elevada opcional con torreta
    // =====================================================================

    static void ConstruirFundicion(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(106.5f, 0, 80), new Vector3(106.5f, 0, 130));
        LineaMuros(muros, new Vector3(46, 0, 130.5f), new Vector3(106, 0, 130.5f));

        // Atajo hacia el muelle (z = 95 del muro este del muelle): solo se abre desde el muelle.
        var atajo = Porton(C.Grupo(g, "Atajo_Muelle"), "Atajo_Fundicion", new Vector3(45.5f, 0, 95f), -90f, 0.25f);
        atajo.AddComponent<PuertaAtajo>();
        CrearCheckpoint(raizJuego, "PuntoControl_Fundicion", new Vector3(81, 0, 84.5f), 0);

        // Hornos (silos) con crisol incandescente delante, luz naranja y vapor caliente.
        var hornos = C.Grupo(g, "Hornos");
        foreach (float x in new[] { 62f, 77f, 92f })
        {
            ColliderDeMalla(C.Colocar(C.Prop("Silo_Small_1"), hornos, 0, new Vector3(x, 0, 124), new Vector3(0.5f, 0, 0.5f), "Horno"));
            C.Colocar(C.Prop("Concrete_Pipe_Vertical_Short"), hornos, 0, new Vector3(x, 0, 117.5f), new Vector3(0.5f, 0, 0.5f), "Crisol", 0.8f);
            Pieza(hornos, PrimitiveType.Cylinder, "Metal_Incandescente", new Vector3(x, 1.55f, 117.5f), Vector3.zero, new Vector3(1.9f, 0.02f, 1.9f), matNaranja);
            C.Luz(hornos, "Luz_Horno", new Vector3(x, 3.2f, 117.5f), new Color(1f, 0.45f, 0.12f), 5f, 10f);
        }
        Ventila(hornos, "Vapor_Horno_1", new Vector3(69.5f, 0, 112), 3f, 0.4f);
        Ventila(hornos, "Vapor_Horno_2", new Vector3(84.5f, 0, 112), 3f, 1.9f);

        // Escoria caliente: placas que avisan y queman a intervalos; se apagan al restaurar los generadores.
        escoriaFundicion = SueloElectrico(g, "Escoria_Caliente", new Vector3(70, 0, 100), new Vector2(20, 10));
        Set(escoriaFundicion, "colorAviso", new Color(1f, 0.55f, 0.1f));
        Set(escoriaFundicion, "colorDescarga", new Color(1f, 0.3f, 0.05f));
        foreach (var p in new[] { new Vector3(59, 0, 94), new Vector3(81, 0, 94), new Vector3(59, 0, 106), new Vector3(81, 0, 106) })
            C.Colocar(C.Prop("Cone_Big"), g, 0, p, new Vector3(0.5f, 0, 0.5f));

        // Pasarela elevada (2 m) por el lado este: escalera, rellano, reja que abren los generadores,
        // un hueco que hay que saltar y una torreta que lo cubre. Al final, recompensa y vista de la sala.
        var pas = C.Grupo(g, "Pasarela_Elevada");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", pas, 180, new Vector3(101, 0, 88), new Vector3(0.5f, 0, 1), "Escalera_Pasarela");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", pas, 0, new Vector3(101, 0, 93), new Vector3(0.5f, 0, 0.5f), "Rellano_Pasarela");
        var reja = C.Colocar(C.Old("Factory_Old_Fence_Tile_With_Fence"), pas, 0, new Vector3(101, 2, 97.6f), new Vector3(0.5f, 0, 0.5f), "Reja_Pasarela");
        rejaPasarela = reja.AddComponent<CompuertaDeslizante>();
        Set(rejaPasarela, "alturaApertura", 6.2f);
        Set(rejaPasarela, "duracion", 2.5f);
        Pasarela(pas, "Tramo_1", new Vector3(101.5f, 2, 98), new Vector3(101.5f, 2, 108), true, false);
        Pasarela(pas, "Tramo_2", new Vector3(101.5f, 2, 110), new Vector3(101.5f, 2, 120), true, false);
        Pasarela(pas, "Tramo_3", new Vector3(101.5f, 2, 120), new Vector3(101.5f, 2, 130), true, false);
        torretaFundicion = Torreta(pas, "Torreta_Fundicion", new Vector3(101.5f, 2, 123), 180f, true);
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(102.5f, 3.2f, 128.5f), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(100.3f, 3.2f, 128.5f), "Registro 07 — Fundición",
            "Último turno de la fundición. Cerramos la pasarela de inspección cuando cayeron los generadores: desde aquí arriba " +
            "se ve toda la nave. La torreta de la pasarela no distingue operarios de intrusos; una descarga cercana la deja " +
            "ciega unos segundos.");

        // Tuberías de gran tamaño y atrezo.
        var tub = C.Grupo(g, "Tuberias");
        for (int i = 0; i < 5; i++)
            SinColliders(C.Colocar(C.Prop("Pipe_Tile_Long"), tub, 0, new Vector3(52 + 10 * i, 6.5f, 129.6f), new Vector3(0.5f, 0.5f, 1)));
        C.Colocar(C.Old("Factory_Old_Wall_Column"), g, 0, new Vector3(58, 0, 88), new Vector3(0.5f, 0, 0.5f), "Pilar_Fundicion");
        C.Colocar(C.Old("Factory_Old_Wall_Column"), g, 0, new Vector3(88, 0, 88), new Vector3(0.5f, 0, 0.5f), "Pilar_Fundicion");
        C.Colocar(C.Prop("Container_Big_Debris"), g, 0, new Vector3(53, 0, 112), new Vector3(0.5f, 0, 0.5f), "Vagoneta_Escoria");
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), g, 90, new Vector3(50, 0, 120), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Support_Bars_Pile"), g, 0, new Vector3(70, 0, 86), new Vector3(0.5f, 0, 0.5f));
        C.Luz(g, "Luz_Fundicion", new Vector3(70, 6.5f, 96), new Color(1f, 0.7f, 0.4f), 3f, 18f);
    }

    // =====================================================================
    // 4. Centro de seguridad: puesto de control, sala de vigilancia con pantallas, torreta que protege un panel
    // =====================================================================

    static void ConstruirCentroSeguridad(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(-56.5f, 0, 110), new Vector3(-56.5f, 0, 150), new[] { 145f });
        LineaMuros(muros, new Vector3(-56, 0, 150.5f), new Vector3(-16, 0, 150.5f));
        Techo(muros, -56, -16, 110, 150);

        // Acceso al muelle (z = 125): bloqueado hasta abrir la puerta de seguridad, para no saltarse ese objetivo.
        var acceso = Porton(muros, "Compuerta_Seguridad_Muelle", new Vector3(-15.5f, 0, 125f), 90f, -0.25f);
        var pAcceso = acceso.AddComponent<PuertaObjetivo>();
        Set(pAcceso, "objetivoRequerido", "seguridad");
        Set(pAcceso, "textoAbrir", "Abrir acceso al muelle de carga");
        Set(pAcceso, "textoBloqueada", "Bloqueo de seguridad activo: abre primero la puerta de seguridad");

        CrearCheckpoint(raizJuego, "PuntoControl_Seguridad", new Vector3(-31, 0, 114), 0);
        ZonaDescubrir("Zona_Seguridad", new Vector3(-31, 2, 121), new Vector3(7, 4, 3), "vigilancia",
                      "Centro de seguridad: desde aquí se controlan las defensas del muelle");

        // Puesto de control: barreras con una barrera basculante levantada.
        var puesto = C.Grupo(g, "Puesto_Control");
        C.Colocar(C.Prop("Road_Blocker_01"), puesto, 0, new Vector3(-38, 0, 118), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Road_Blocker_01"), puesto, 0, new Vector3(-24, 0, 118), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Road_Blocker_06"), puesto, 0, new Vector3(-35, 0, 118), new Vector3(0.5f, 0, 0.5f));
        Pieza(puesto, PrimitiveType.Cube, "Barrera_Basculante", new Vector3(-33.2f, 2.6f, 118), new Vector3(0, 0, 55), new Vector3(4.4f, 0.12f, 0.12f), matAmarillo);
        C.Colocar(C.Prop("Shelf_Big_1"), puesto, 90, new Vector3(-55.5f, 0, 120), new Vector3(0, 0, 0.5f), "Taquillas");

        // Sala de vigilancia: muro de pantallas, consolas y estrado con el panel de defensas.
        var sala = C.Grupo(g, "Sala_Vigilancia");
        int i = 0;
        foreach (float x in new[] { -46f, -36f, -26f })
        {
            C.Colocar(C.Prop("Advert_Panel_Square_1"), sala, 0, new Vector3(x, 1.4f, 150f), new Vector3(0.5f, 0, 1), "Monitor", 0.35f);
            Pieza(sala, PrimitiveType.Cube, "Pantalla", new Vector3(x, 3.1f, 149.45f), Vector3.zero, new Vector3(3.2f, 2.4f, 0.04f), i++ % 2 == 0 ? matCian : matAmbar);
        }
        foreach (float x in new[] { -48f, -24f })
        {
            C.Colocar(C.Prop("Road_Blocker_04"), sala, 0, new Vector3(x, 0, 140), new Vector3(0.5f, 0, 0.5f), "Consola");
            Pieza(sala, PrimitiveType.Cube, "Pantalla_Consola", new Vector3(x, 1.45f, 140), new Vector3(-20, 0, 0), new Vector3(1.4f, 0.6f, 0.05f), matCian);
        }
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m", sala, 0, new Vector3(-36, 0, 141), new Vector3(0.5f, 0, 0.5f), "Estrado");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_1m_Stairs", sala, 180, new Vector3(-36, 0, 136), new Vector3(0.5f, 0, 1), "Escalera_Estrado");
        panelVigilancia = Panel(sala, "Panel_Defensas_Muelle", new Vector3(-36, 1, 141.5f), 0, "Desconectar la torreta del muelle", "Torreta del muelle desconectada", true);
        Set(panelVigilancia, "objetivoQueCompleta", "vigilancia");
        torretaSeguridad = Torreta(sala, "Torreta_Seguridad", new Vector3(-36, 1, 145.2f), 180f, true);
        C.Luz(sala, "Luz_Vigilancia_1", new Vector3(-46, 6.5f, 138), new Color(0.75f, 0.85f, 1f), 2.5f, 14f);
        C.Luz(sala, "Luz_Vigilancia_2", new Vector3(-26, 6.5f, 125), new Color(0.75f, 0.85f, 1f), 2.5f, 14f);
        C.Luz(sala, "Luz_Alerta_Estrado", new Vector3(-36, 5.5f, 141), new Color(1f, 0.2f, 0.15f), 3f, 9f);

        // Secreto: armario detrás del muro oeste, tras un panel que se abre con el pulso.
        var arm = C.Grupo(g, "Armario_Secreto");
        LineaMuros(arm, new Vector3(-67, 0, 139.5f), new Vector3(-57, 0, 139.5f));
        LineaMuros(arm, new Vector3(-67, 0, 150.5f), new Vector3(-57, 0, 150.5f));
        LineaMuros(arm, new Vector3(-66.5f, 0, 140), new Vector3(-66.5f, 0, 150));
        C.Colocar(C.Old("Factory_Old_Roof_Tile"), arm, 0, new Vector3(-61.5f, C.AltoMuro, 145), new Vector3(0.5f, 0, 0.5f));
        var panel = Porton(arm, "Panel_Secreto_Seguridad", new Vector3(-56.5f, 0, 145f), 90f, 0.25f);
        panel.AddComponent<PanelSecreto>();
        C.Luz(arm, "Luz_Grieta_Seguridad", new Vector3(-55.3f, 2.5f, 145f), new Color(0.3f, 0.9f, 1f), 1.5f, 3.5f);
        C.Luz(arm, "Luz_Armario", new Vector3(-61.5f, 4f, 145f), new Color(0.3f, 0.9f, 1f), 3f, 8f);
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(-62, 1.2f, 146), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-62, 1f, 142.5f), "", "");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(-64.5f, 1.2f, 148.5f), "Registro 08 — Seguridad",
            "Orden de evacuación: si se activa la palanca del muelle, la torreta exterior se enciende sola. Se puede " +
            "desconectar desde el estrado de esta sala, pero la torreta de la sala lo protege. Escondimos aquí los repuestos.");
    }

    // =====================================================================
    // 5. Sector exterior: tramo final desde el portón del muelle hasta la salida norte
    // =====================================================================

    static void ConstruirSectorExterior(Transform g)
    {
        var muros = C.Grupo(g, "Muros");
        LineaMuros(muros, new Vector3(-15.5f, 0, 130), new Vector3(-15.5f, 0, 190));   // también cierra el centro de seguridad
        LineaMuros(muros, new Vector3(65.5f, 0, 130), new Vector3(65.5f, 0, 190));
        LineaMuros(muros, new Vector3(-15, 0, 190.5f), new Vector3(65, 0, 190.5f), new[] { 40f });
        C.Colocar(C.Old("Factory_Old_Fence_Column"), muros, 0, new Vector3(45.5f, 0, 130.5f), new Vector3(0.5f, 0, 0.5f), "Columna_Esquina");

        CrearCheckpoint(raizJuego, "PuntoControl_Exterior", new Vector3(20, 0, 134), 0);

        // Camino central entre contenedores (el centinela lo vigila) y patios laterales más largos pero cubiertos.
        var carga = C.Grupo(g, "Contenedores");
        C.Colocar(C.Prop("Container_01_Red"), carga, 0, new Vector3(12.4f, 0, 140), new Vector3(0.5f, 0, 0));
        C.Colocar(C.Prop("Container_01_Gray"), carga, 0, new Vector3(12.4f, 0, 156), new Vector3(0.5f, 0, 0));
        C.Colocar(C.Prop("Container_01_Blue_Yellow"), carga, 0, new Vector3(27.6f, 0, 140), new Vector3(0.5f, 0, 0));
        C.Colocar(C.Prop("Container_01_White"), carga, 0, new Vector3(27.6f, 0, 156), new Vector3(0.5f, 0, 0));
        C.Colocar(C.Prop("Container_01_Green"), carga, 90, new Vector3(-7, 0, 176), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Yellow"), carga, 90, new Vector3(8.3f, 0, 176), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Yellow"), carga, 0, new Vector3(-9, 0, 141), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Container_01_Green"), carga, 0, new Vector3(-9, 5.16f, 141), new Vector3(0.5f, 0, 0.5f));

        // Plataforma de carga con recompensa en el patio este.
        var plat = C.Grupo(g, "Plataforma_Carga");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m", plat, 0, new Vector3(52, 0, 152), new Vector3(0.5f, 0, 0.5f), "Plataforma_Exterior");
        C.Colocar("Industrial_Zone_Tiles_And_Walls/Ground_Block_Tile_Height_2m_Stairs", plat, 180, new Vector3(52, 0, 147), new Vector3(0.5f, 0, 1), "Escalera_Exterior");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Componente, new Vector3(55, 3.2f, 155), "", "");
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), plat, 90, new Vector3(60, 0, 172), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small_Setup"), plat, 0, new Vector3(41, 0, 166), new Vector3(0.5f, 0, 0.5f));

        // Señalización de la salida y focos.
        C.Colocar(C.Prop("Advert_Panel_Pillar_Symmetry"), g, 0, new Vector3(22, 0, 180), new Vector3(0.5f, 0, 0.5f), "Senal_Salida");
        foreach (var p in new[] { new Vector3(-12, 0, 160), new Vector3(62, 0, 186) })
            C.Colocar(C.Prop("Electric_Pillar_Set_No_Cables"), g, 0, p, new Vector3(0.5f, 0, 0.5f), "Poste_Foco");
        C.Luz(g, "Luz_Salida_Norte", new Vector3(40, 8, 187.5f), new Color(0.35f, 1f, 0.5f), 5f, 16f);
        foreach (var p in new[] { new Vector3(36.5f, 0, 130.2f), new Vector3(3.5f, 0, 130.2f) })
            C.Colocar(C.Prop("Cone_Big"), g, 0, p + Vector3.forward * 2f, new Vector3(0.5f, 0, 0.5f));

        // Vapor junto a la salida: con la alarma acelera su ciclo.
        peligrosMuelle.Add(Ventila(g, "Vapor_Exterior_1", new Vector3(30, 0, 182), 4f, 0f));
        peligrosMuelle.Add(Ventila(g, "Vapor_Exterior_2", new Vector3(36, 0, 186.5f), 4f, 1.2f));

        patrullaExterior = Puntos(g, "PatrullaCentinela_Exterior",
            new Vector3(20, 0, 146), new Vector3(20, 0, 170), new Vector3(30, 0, 183.5f), new Vector3(6, 0, 184));
    }

    // =====================================================================
    // Enemigos y conexiones de la expansión
    // =====================================================================

    static void CrearEnemigosExpansion(Transform g)
    {
        Dron(g, "Dron_Automatizado", new Vector3(-19.2f, 0, -20), patrullaAutomatizado);
        Centinela(g, "Centinela_Generadores", new Vector3(64, 0, 62), patrullaGeneradores);
        Centinela(g, "Centinela_Exterior", new Vector3(20, 0, 160), patrullaExterior);
        Dron(g, "Dron_Exterior", new Vector3(50, 0, 150), patrullaDronExterior);
    }

    static void ConectarExpansion(Scene escena)
    {
        var gestor = C.Raiz(escena, "GestorNivel");
        // Recompensa de los generadores: se apaga la escoria y se abre la pasarela de la fundición.
        var recompensa = gestor.AddComponent<ActivadorPorObjetivo>();
        Set(recompensa, "objetivo", "generadores");
        Set(recompensa, "activar", new Object[] { rejaPasarela });
        Set(recompensa, "desactivar", new Object[] { escoriaFundicion });
        Set(recompensa, "mensaje", "Energía restaurada: la escoria se enfría y la pasarela de la fundición se abre");

        // El panel del centro de seguridad desconecta para siempre la torreta del muelle (y la de la sala).
        Set(panelVigilancia, "desactivar", new Object[] { torretaMuelle, torretaSeguridad });

        foreach (var n in generadores) { Set(n, "objetivo", "generadores"); Set(n, "etiqueta", "Generador"); }
    }

    // =====================================================================
    // Piezas de la expansión
    // =====================================================================

    static NodoEnergia Generador(Transform g, string nombre, Vector3 suelo)
    {
        var n = Nodo(g, nombre, suelo);
        // Carcasa del generador alrededor de la base del nodo.
        C.Colocar(C.Prop("Liquid_Container_Horizontal_Small"), n.transform, 90, suelo + new Vector3(-2.6f, 0, 0), new Vector3(0.5f, 0, 0.5f), "Carcasa_Generador", 0.45f);
        return n;
    }

    /// <summary>Pasarela de rejilla metálica (planchas de 5 x 10 m) entre dos puntos alineados en Z, con pilares y barandilla.</summary>
    static void Pasarela(Transform g, string nombre, Vector3 desde, Vector3 hasta, bool barandillaOeste, bool barandillaEste)
    {
        var raiz = C.Grupo(g, nombre);
        float largo = hasta.z - desde.z;
        for (float s = 5f; s <= largo - 4.99f; s += 10f)
        {
            Vector3 c = new Vector3(desde.x, desde.y, desde.z + s);
            C.Colocar(C.Prop("Ramp_Plane_Top_Half_Tile"), raiz, 90, c, new Vector3(0.5f, 1, 0.5f), "Plancha");
            foreach (float dx in new[] { -2.2f, 2.2f })
                foreach (float dz in new[] { -4.6f, 4.6f })
                    C.Colocar("Industrial_Zone_Construction_Set/Construction_Set_Column", raiz, 0, new Vector3(c.x + dx, 0, c.z + dz), new Vector3(0.5f, 0, 0.5f), "Pilar", desde.y / 10f);
        }
        for (float z = desde.z + 1.3f; z < hasta.z - 1f; z += 2.6f)
        {
            if (barandillaOeste) C.Colocar(C.Prop("Railing_1"), raiz, 90, new Vector3(desde.x - 2.4f, desde.y, z), new Vector3(0.5f, 0, 0.5f), "Barandilla");
            if (barandillaEste) C.Colocar(C.Prop("Railing_1"), raiz, 90, new Vector3(desde.x + 2.4f, desde.y, z), new Vector3(0.5f, 0, 0.5f), "Barandilla");
        }
    }

    /// <summary>
    /// Coloca una escalera del pack que sube en la dirección indicada desde "pieBajo" (centro del borde bajo, a ras de suelo).
    /// Prueba las cuatro rotaciones y mide con rayos cuál deja el lado alto en esa dirección, en vez de suponerla.
    /// </summary>
    static GameObject EscaleraOrientada(Transform g, string ruta, Vector3 pieBajo, Vector3 dirSubida, string nombre)
    {
        Vector3 ancla = dirSubida.x > 0.5f ? new Vector3(0, 0, 0.5f) : dirSubida.x < -0.5f ? new Vector3(1, 0, 0.5f)
                      : dirSubida.z > 0.5f ? new Vector3(0.5f, 0, 0) : new Vector3(0.5f, 0, 1);
        foreach (float rot in new[] { 0f, 90f, 180f, 270f })
        {
            var e = C.Colocar(ruta, g, rot, pieBajo, ancla, nombre);
            Physics.SyncTransforms();
            Bounds b = C.Medir(e);
            float fondo = Mathf.Abs(Vector3.Dot(b.size, dirSubida));
            float bajo = AlturaEn(e, pieBajo + dirSubida * 0.4f);
            float alto = AlturaEn(e, pieBajo + dirSubida * (fondo - 0.4f));
            if (alto > bajo + 0.5f) { C.Informe.Add(nombre + ": escalera orientada con rotY=" + rot); return e; }
            Object.DestroyImmediate(e);
        }
        throw new System.Exception("No se pudo orientar la escalera " + nombre);
    }

    static void ZonaDescubrir(string nombre, Vector3 centro, Vector3 tam, string objetivo, string mensaje)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(raizJuego, false);
        go.transform.position = centro;
        var b = go.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = tam;
        var z = go.AddComponent<ZonaObjetivo>();
        Set(z, "objetivo", objetivo);
        Set(z, "mensaje", mensaje);
        Set(z, "soloDescubrir", true);
        excluirNavMesh.Add(go);
    }
}
