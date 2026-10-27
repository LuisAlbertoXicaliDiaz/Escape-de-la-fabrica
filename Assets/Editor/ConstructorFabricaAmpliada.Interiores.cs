using UnityEditor;
using UnityEngine;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Mobiliario e instalaciones de los interiores del nivel 2 (parte del constructor): estructura del techo,
/// tuberías, lámparas, estanterías, taquillas, cajas, bidones, puestos de control y chasis en montaje.
/// Modelos: Industrial Zone Modular Pack (proyecto), Quaternius Sci-Fi Essentials Kit y Kenney Space Kit (CC0).
/// Todo va pegado a los muros, lejos de los huecos de paso, de las rutas de patrulla y de la arena del jefe;
/// las piezas grandes llevan collider (se hornean en el NavMesh como obstáculos).
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    static Material matCajasQ, matTrim1Q, matTrim2Q;

    static void NucleoInteriores(Transform g)
    {
        matCajasQ = MaterialQuaternius("T_Props_Crates", "Objeto_Quaternius_Cajas");
        matTrim1Q = MaterialQuaternius("T_Trim_01", "Objeto_Quaternius_Estructura");
        matTrim2Q = MaterialQuaternius("T_Trim_02", "Objeto_Quaternius_Taquilla");
        int antes = g.GetComponentsInChildren<Transform>(true).Length;

        // ---- Estructura del techo de las naves: vigas transversales, tuberías y lámparas colgantes.
        var techo = C.Grupo(g, "Techo_Instalaciones");
        Vigas(techo, -105, -45, 0, 60);     // C
        Vigas(techo, -105, -45, 60, 130);   // E
        Vigas(techo, -45, 45, 60, 130);     // B
        Vigas(techo, 45, 105, 60, 190);     // F
        Vigas(techo, -45, 45, 130, 190);    // G
        Tuberia(techo, new Vector3(-44, 6.3f, 64), new Vector3(44, 6.3f, 64), 0.55f);
        Tuberia(techo, new Vector3(-44, 6.6f, 126), new Vector3(44, 6.6f, 126), 0.45f);
        Tuberia(techo, new Vector3(-104, 6.3f, 64), new Vector3(-104, 6.3f, 128), 0.5f);
        Tuberia(techo, new Vector3(104, 6.3f, 62), new Vector3(104, 6.3f, 188), 0.55f);
        Tuberia(techo, new Vector3(47, 6.6f, 62), new Vector3(47, 6.6f, 188), 0.4f);
        Tuberia(techo, new Vector3(-104, 6.3f, 2), new Vector3(-104, 6.3f, 58), 0.45f);
        // Conductos del reactor hacia los muros (por encima de la arena).
        Tuberia(techo, new Vector3(-3, 6.2f, 160), new Vector3(-44, 6.2f, 160), 0.7f);
        Tuberia(techo, new Vector3(3, 6.2f, 158), new Vector3(44, 6.2f, 150), 0.7f);
        Tuberia(techo, new Vector3(0, 6.4f, 163), new Vector3(0, 6.4f, 189), 0.6f);

        // ---- A. Patio: zona de carga junto a los anexos.
        var a = C.Grupo(g, "A_Patio_Carga");
        Bidones(a, new Vector3(-26, 0, 6), 5);
        Bidones(a, new Vector3(26, 0, 46), 4);
        Cajas(a, new Vector3(-28, 0, 44), 0f, true);
        Cajas(a, new Vector3(20, 0, 6), 90f, false);
        Quat(a, "Prop_Chest", "Cofre_Herramientas", new Vector3(-20, 0, 50), 90f, 0.9f, matPropsQ2);
        Ken(a, "machine_wireless", "Repetidor", new Vector3(-40, 0, 55), 30f, 3.2f);
        C.Colocar(C.Prop("Road_Blocker_01"), a, 0, new Vector3(-8, 0, 56), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Road_Blocker_01"), a, 0, new Vector3(8, 0, 56), new Vector3(0.5f, 0, 0.5f));

        // ---- C. Almacén: estanterías con mercancía, palés, cajas y bidones.
        var c = C.Grupo(g, "C_Almacen_Mobiliario");
        foreach (float x in new[] { -51f, -56f, -61f })
            Estanteria(c, new Vector3(x, 0, 58.6f), 180f);
        foreach (float z in new[] { 6f, 11f })
            Estanteria(c, new Vector3(-47.4f, 0, z), -90f);
        Cajas(c, new Vector3(-76, 0, 2), 0f, true);
        Cajas(c, new Vector3(-81, 0, 2), 0f, false);
        Cajas(c, new Vector3(-48, 0, 44), 90f, true);
        Cajas(c, new Vector3(-69, 0, 20), 30f, false);
        Bidones(c, new Vector3(-93, 0, 44), 4);
        Ken(c, "structure_closed", "Jaula_Almacen", new Vector3(-102, 0, 15), 0f, 3.2f);

        // ---- D. Instalación eléctrica (exterior): bobinas, bidones de aceite, repetidor y tendido.
        var d = C.Grupo(g, "D_Electrico_Equipos");
        C.Colocar(C.Prop("Cable_Spool"), d, 0, new Vector3(56, 0, 6), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Cable_Spool"), d, 40, new Vector3(88, 0, 6), new Vector3(0.5f, 0, 0.5f));
        Ken(d, "barrels_rail", "Bidones_Aceite", new Vector3(103, 0, 40), 90f, 1.4f);
        Ken(d, "machine_wireless", "Repetidor_Electrico", new Vector3(50, 0, 56), 0f, 3.2f);
        Ken(d, "machine_barrelLarge", "Deposito_Refrigerante", new Vector3(103, 0, 31), 0f, 2.6f);
        Bidones(d, new Vector3(74, 0, 58), 3);

        // ---- B. Producción: taquillas, puesto de control de la línea, cajas de piezas y depósitos.
        var b = C.Grupo(g, "B_Produccion_Mobiliario");
        for (int i = 0; i < 5; i++) Quat(b, "Prop_Locker", "Taquilla", new Vector3(8 + i * 1.2f, 0, 61.4f), 0f, 2.1f, matTrim2Q);
        PuestoControl(b, new Vector3(9, 0, 100), 180f);
        Cajas(b, new Vector3(42, 0, 80), 90f, true);
        Cajas(b, new Vector3(42, 0, 110), 90f, false);
        Bidones(b, new Vector3(-24, 0, 127.5f), 4);
        Bidones(b, new Vector3(24, 0, 62.5f), 3);
        foreach (var p in new[] { new Vector3(-42, 0, 63), new Vector3(42, 0, 127) })
            Ken(b, "machine_barrelLarge", "Deposito_Produccion", p, 0f, 2.4f);

        // ---- E. Seguridad: armería (taquillas), oficina con puestos y cajas de material.
        var e = C.Grupo(g, "E_Seguridad_Mobiliario");
        for (int i = 0; i < 6; i++) Quat(e, "Prop_Locker", "Taquilla_Armeria", new Vector3(-104.4f, 0, 106 + i * 1.2f), 90f, 2.1f, matTrim2Q);
        for (int i = 0; i < 5; i++) Quat(e, "Prop_Locker", "Taquilla_Armeria", new Vector3(-88 + i * 1.2f, 0, 129.4f), 180f, 2.1f, matTrim2Q);
        PuestoControl(e, new Vector3(-50, 0, 66), -90f);
        PuestoControl(e, new Vector3(-50, 0, 72), -90f);
        Cajas(e, new Vector3(-98, 0, 62), 0f, true);
        Cajas(e, new Vector3(-88, 0, 62), 0f, false);
        Bidones(e, new Vector3(-48, 0, 124), 3);
        C.Colocar("Industrial_Zone_Factory_Set/Factory_Small_El_Props", e, 180, new Vector3(-80, 0, 129.3f), new Vector3(0.5f, 0, 0.5f), "Cuadro_Electrico");

        // ---- F. Ensamblaje: chasis en montaje sobre bancadas, cajas, depósitos y puesto de supervisión.
        var f = C.Grupo(g, "F_Ensamblaje_Mobiliario");
        foreach (var (p, modelo) in new[] { (new Vector3(101, 0, 64), ModeloCentinela), (new Vector3(101, 0, 76), RutaQuaternius + "Modelos/Enemy_QuadShell.fbx"),
                                             (new Vector3(101, 0, 106), ModeloCentinela) })
            ChasisEnMontaje(f, p, modelo);
        Cajas(f, new Vector3(52, 0, 62), 0f, true);
        Cajas(f, new Vector3(86, 0, 62), 0f, false);
        Bidones(f, new Vector3(101, 0, 187), 4);
        for (int i = 0; i < 4; i++) Quat(f, "Prop_Locker", "Taquilla_Ensamblaje", new Vector3(47.6f, 0, 112 + i * 1.2f), -90f, 2.1f, matTrim2Q);
        PuestoControl(f, new Vector3(101, 0, 150), 90f);
        Ken(f, "machine_barrelLarge", "Deposito_Ensamblaje", new Vector3(101, 0, 128), 0f, 2.6f);

        // ---- G. Núcleo: bastidores de control junto al muro norte y depósitos laterales.
        var gn = C.Grupo(g, "G_Nucleo_Equipos");
        foreach (float x in new[] { -32f, -26f, -20f, 16f, 22f })
            Ken(gn, "structure_closed", "Bastidor_Control", new Vector3(x, 0, 188.6f), 0f, 3.4f);
        foreach (var p in new[] { new Vector3(-43, 0, 144), new Vector3(-43, 0, 172), new Vector3(43, 0, 142), new Vector3(43, 0, 180) })
            Ken(gn, "machine_barrelLarge", "Deposito_Nucleo", p, 0f, 2.6f);
        PuestoControl(gn, new Vector3(-41, 0, 156), 90f);

        // ---- H. Escape: material de evacuación abandonado.
        var h = C.Grupo(g, "H_Escape_Material");
        Cajas(h, new Vector3(-12.5f, 0, 200), 90f, true);
        Bidones(h, new Vector3(12.5f, 0, 206), 3);

        // ---- Centro de las naves: columnas de estructura e "islas" de material (solo donde no estorban).
        PrepararReservas(g.root);
        var centro = C.Grupo(g, "Naves_Centro");
        int columnas = 0, islas = 0;
        foreach (var (x0, x1, z0, z1) in new[] { (-105f, -45f, 0f, 60f), (-105f, -45f, 60f, 130f), (-45f, 45f, 60f, 130f), (45f, 105f, 60f, 190f), (-45f, 45f, 130f, 190f) })
        {
            for (float x = x0 + 15f; x < x1 - 5f; x += 15f)
                for (float z = z0 + 20f; z < z1 - 5f; z += 20f)
                    if (Libre(new Vector3(x, 0, z), 0.6f)) { Columna(centro, new Vector3(x, 0, z)); columnas++; }
            int tipo = 0;
            for (float x = x0 + 7.5f; x < x1 - 4f; x += 15f)
                for (float z = z0 + 10f; z < z1 - 4f; z += 20f)
                    if (Libre(new Vector3(x, 0, z), 3.2f)) { Isla(centro, new Vector3(x, 0, z), tipo++); islas++; }
        }
        C.Informe.Add("Interiores del nivel 2: " + columnas + " columnas, " + islas + " islas de material, "
                      + (g.GetComponentsInChildren<Transform>(true).Length - antes) + " objetos en total.");
    }

    // ------------------------------------------------------------------ reservas (dónde no se puede colocar)

    static readonly System.Collections.Generic.List<Vector3> puntosReservados = new System.Collections.Generic.List<Vector3>();
    static readonly System.Collections.Generic.List<(Vector3, Vector3)> tramosReservados = new System.Collections.Generic.List<(Vector3, Vector3)>();
    static readonly System.Collections.Generic.List<Rect> zonasReservadas = new System.Collections.Generic.List<Rect>();

    /// <summary>
    /// Reúne lo que debe quedar despejado: rutas de patrulla (puntos y tramos), objetos interactivos, recogibles,
    /// puntos de control, compuertas, puntos que usan las pruebas, pasarelas y plataformas y la arena del jefe.
    /// </summary>
    static void PrepararReservas(Transform nivel)
    {
        puntosReservados.Clear(); tramosReservados.Clear(); zonasReservadas.Clear();
        Physics.SyncTransforms();
        foreach (var ruta in patrullasNucleo.Values)
            for (int i = 0; i < ruta.Length; i++)
            {
                puntosReservados.Add(ruta[i].position);
                tramosReservados.Add((ruta[i].position, ruta[(i + 1) % ruta.Length].position));
            }
        foreach (var mb in nivel.GetComponentsInChildren<MonoBehaviour>(true))
            if (mb is Interactable || mb is NodoEnergia || mb is Recogible || mb is Checkpoint || mb is CompuertaDeslizante || mb is ZonaActivadora || mb is TorretaElectrica)
                puntosReservados.Add(mb.transform.position);
        foreach (var p in new[] { new Vector3(0, 0, 57), new Vector3(-70, 0, 57), new Vector3(-42, 0, 25), new Vector3(42, 0, 25), new Vector3(0, 0, 98),
                                  new Vector3(42, 0, 95), new Vector3(0, 0, 127), new Vector3(-42, 0, 95), new Vector3(-49, 0, 95), new Vector3(-98, 0, 126),
                                  new Vector3(49, 0, 165), new Vector3(62, 0, 147), new Vector3(-4, 0, 104), new Vector3(-6, 0, 100), new Vector3(6, 0, 110),
                                  new Vector3(56, 0, 149), new Vector3(56, 0, 140), new Vector3(40, 0, 145), new Vector3(0, 0, 133.5f), new Vector3(0, 0, 151.5f) })
            puntosReservados.Add(p);
        zonasReservadas.Add(Rect.MinMaxRect(-31f, 133f, 31f, 189f));    // arena de GUARDIAN-01
        zonasReservadas.Add(Rect.MinMaxRect(-42f, 64f, -37f, 124f));    // pasarela de producción
        zonasReservadas.Add(Rect.MinMaxRect(79f, 128f, 101f, 185f));    // pasarela y plataformas de ensamblaje
        zonasReservadas.Add(Rect.MinMaxRect(-96f, 46f, -74f, 58f));     // plataforma y escalera de la tarjeta
        foreach (var (x, z) in new[] { (0f, 60.5f), (-70f, 60.5f), (-45.5f, 95f), (45.5f, 95f), (45.5f, 165f), (0f, 130.5f), (-45.5f, 25f), (45.5f, 25f) })
            zonasReservadas.Add(Rect.MinMaxRect(x - 7f, z - 7f, x + 7f, z + 7f)); // delante y detrás de cada paso
    }

    static bool Libre(Vector3 p, float radio)
    {
        var p2 = new Vector2(p.x, p.z);
        foreach (var r in zonasReservadas)
            if (p2.x > r.xMin - radio && p2.x < r.xMax + radio && p2.y > r.yMin - radio && p2.y < r.yMax + radio) return false;
        foreach (var q in puntosReservados)
            if (new Vector2(q.x - p.x, q.z - p.z).magnitude < radio + 2.5f) return false;
        foreach (var (a, b) in tramosReservados)
        {
            Vector2 a2 = new Vector2(a.x, a.z), ab = new Vector2(b.x, b.z) - a2;
            float t = Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / Mathf.Max(ab.sqrMagnitude, 0.001f));
            if ((a2 + ab * t - p2).magnitude < radio + 1.4f) return false;
        }
        // Ni encima de otras piezas sólidas ya colocadas (máquinas, prensas, garitas, contenedores...).
        return !Physics.CheckBox(p + Vector3.up * 1.5f, new Vector3(radio, 1.2f, radio), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Pilar de acero bajo las vigas, con placa de anclaje y franja de seguridad.</summary>
    static void Columna(Transform g, Vector3 suelo)
    {
        float alto = C.AltoMuro - 0.7f;
        var pilar = Caja(g, "Columna", suelo + Vector3.up * alto / 2f, new Vector3(0.55f, alto, 0.55f), 0f, matAcero);
        pilar.AddComponent<BoxCollider>();
        Caja(g, "Columna_Placa", suelo + Vector3.up * 0.06f, new Vector3(1.1f, 0.12f, 1.1f), 0f, matMetalOscuro);
        Caja(g, "Columna_Franja", suelo + Vector3.up * 0.9f, new Vector3(0.6f, 0.6f, 0.6f), 0f, matAmarillo);
    }

    /// <summary>Grupo de material en medio de una nave; el tipo va rotando para que no se repitan.</summary>
    static void Isla(Transform g, Vector3 p, int tipo)
    {
        switch (tipo % 6)
        {
            case 0:
                C.Colocar(C.Prop("Container_01_Gray"), g, 90, p, new Vector3(0.5f, 0, 0.5f), "Contenedor_Nave");
                break;
            case 1:
                C.Colocar(C.Prop("Wooden_Plate"), g, 0, p + new Vector3(-1.2f, 0, 0), new Vector3(0.5f, 0, 0.5f), "Pale");
                Cajas(g, p, 0f, true);
                Bidones(g, p + new Vector3(2.4f, 0, 1.2f), 3);
                break;
            case 2:
                Ken(g, "machine_barrelLarge", "Deposito_Nave", p, 0f, 2.8f);
                Bidones(g, p + new Vector3(-2.2f, 0, -1f), 2);
                break;
            case 3:
                C.Colocar(C.Prop("Support_Bars_Pile"), g, 30, p, new Vector3(0.5f, 0, 0.5f), "Perfiles");
                Cajas(g, p + new Vector3(0, 0, 2.6f), 90f, false);
                break;
            case 4:
                Ken(g, "structure_closed", "Jaula_Nave", p, 0f, 3.2f);
                break;
            default:
                Ken(g, "machine_generator", "Generador_Portatil", p, 45f, 1.8f);
                C.Colocar(C.Prop("Cable_Spool"), g, 0, p + new Vector3(2.2f, 0, 0), new Vector3(0.5f, 0, 0.5f), "Bobina");
                break;
        }
    }

    // ------------------------------------------------------------------ piezas

    /// <summary>Modelo de Quaternius escalado a una altura, apoyado en el suelo y con collider de caja.</summary>
    static GameObject Quat(Transform g, string modelo, string nombre, Vector3 suelo, float rotY, float alto, Material mat, bool solido = true)
    {
        var go = InstanciarModelo(RutaQuaternius + "Modelos/" + modelo + ".fbx", g, nombre, Vector3.zero, 0f, 1f, mat);
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);
        Apoyar(go, suelo, alto);
        if (solido) ColliderCaja(go);
        return go;
    }

    /// <summary>Modelo de Kenney escalado a una altura, apoyado en el suelo y con collider de caja.</summary>
    static GameObject Ken(Transform g, string modelo, string nombre, Vector3 suelo, float rotY, float alto)
    {
        var go = Kenney(modelo, g, nombre, suelo, rotY, Vector3.one);
        Apoyar(go, suelo, alto);
        ColliderCaja(go);
        return go;
    }

    static void Apoyar(GameObject go, Vector3 suelo, float alto)
    {
        Bounds b = C.Medir(go);
        if (b.size.y > 0.001f) go.transform.localScale *= alto / b.size.y;
        b = C.Medir(go);
        go.transform.position += new Vector3(suelo.x - b.center.x, suelo.y - b.min.y, suelo.z - b.center.z);
    }

    /// <summary>Vigas transversales bajo el techo cada 10 m (en X), apoyadas en ménsulas sobre los muros.</summary>
    static void Vigas(Transform g, float x0, float x1, float z0, float z1)
    {
        for (float z = z0 + 10f; z < z1 - 1f; z += 10f)
        {
            Caja(g, "Viga", new Vector3((x0 + x1) / 2f, C.AltoMuro - 0.45f, z), new Vector3(x1 - x0 - 0.6f, 0.5f, 0.35f), 0f, matAcero);
            Caja(g, "Viga_Ala", new Vector3((x0 + x1) / 2f, C.AltoMuro - 0.72f, z), new Vector3(x1 - x0 - 0.6f, 0.08f, 0.6f), 0f, matMetalOscuro);
        }
    }

    static void Tuberia(Transform g, Vector3 desde, Vector3 hasta, float grosor)
    {
        Barra(g, "Tuberia", desde, hasta, grosor, matAcero);
        // Abrazaderas cada 8 m.
        Vector3 d = hasta - desde;
        for (float t = 4f; t < d.magnitude; t += 8f)
        {
            Vector3 p = desde + d.normalized * t;
            Barra(g, "Abrazadera", p, new Vector3(p.x, C.AltoMuro - 0.2f, p.z), 0.08f, matMetalOscuro);
        }
    }

    /// <summary>Pila de cajas: dos grandes (una con lona) y una pequeña encima.</summary>
    static void Cajas(Transform g, Vector3 suelo, float rotY, bool conLona)
    {
        var giro = Quaternion.Euler(0, rotY, 0);
        Quat(g, conLona ? "Prop_Crate_Tarp_Large" : "Prop_Crate_Large", "Caja_Grande", suelo + giro * new Vector3(-0.9f, 0, 0), rotY, 1.4f, matCajasQ);
        Quat(g, "Prop_Crate_Large", "Caja_Grande", suelo + giro * new Vector3(0.9f, 0, 0.1f), rotY + 8f, 1.4f, matCajasQ);
        Quat(g, conLona ? "Prop_Crate" : "Prop_Crate_Tarp", "Caja", suelo + giro * new Vector3(-0.6f, 1.4f, 0), rotY - 12f, 0.8f, matCajasQ, false);
    }

    /// <summary>Grupo de bidones (cerrados, abiertos y bajos) en racimo.</summary>
    static void Bidones(Transform g, Vector3 centro, int n)
    {
        string[] modelos = { "Prop_Barrel2_Closed", "Prop_Barrel1", "Prop_Barrel2_Open" };
        for (int i = 0; i < n; i++)
        {
            float ang = i * 137.5f * Mathf.Deg2Rad;
            var p = centro + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * (i == 0 ? 0f : 0.95f);
            Quat(g, modelos[i % modelos.Length], "Bidon", p, i * 47f, i % 3 == 1 ? 0.9f : 1.25f, matPropsQ1);
        }
    }

    /// <summary>Estantería alta con cajas en las baldas.</summary>
    static void Estanteria(Transform g, Vector3 suelo, float rotY)
    {
        Quat(g, "Prop_Shelves_WideTall", "Estanteria", suelo, rotY, 3.2f, matTrim1Q);
        Quat(g, "Prop_Crate", "Caja_Balda", suelo + Vector3.up * 1.15f, rotY + 10f, 0.55f, matCajasQ, false);
        Quat(g, "Prop_Crate_Tarp", "Caja_Balda", suelo + Vector3.up * 2.2f, rotY - 6f, 0.55f, matCajasQ, false);
    }

    /// <summary>Puesto de control: consola con pantalla, silla y una luz de pantalla.</summary>
    static void PuestoControl(Transform g, Vector3 suelo, float rotY)
    {
        var giro = Quaternion.Euler(0, rotY, 0);
        Ken(g, "desk_computerCorner", "Puesto_Consola", suelo, rotY, 1.1f);
        var silla = Kenney("desk_chair", g, "Puesto_Silla", suelo + giro * new Vector3(0, 0, 1.3f), rotY + 180f, Vector3.one);
        Apoyar(silla, suelo + giro * new Vector3(0, 0, 1.3f), 1f);
        var pantalla = Caja(g, "Pantalla", suelo + giro * new Vector3(0, 1.25f, -0.15f) , new Vector3(0.9f, 0.5f, 0.04f), rotY, matCian);
        pantalla.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Chasis de enemigo sin activar sobre una bancada con franjas, sujeto por una pinza: decorado de la planta.</summary>
    static void ChasisEnMontaje(Transform g, Vector3 suelo, string modelo)
    {
        var grupo = C.Grupo(g, "Chasis_En_Montaje");
        var bancada = Caja(grupo, "Bancada", suelo + Vector3.up * 0.25f, new Vector3(3.4f, 0.5f, 3.4f), 0f, matMetalOscuro);
        bancada.AddComponent<BoxCollider>();
        Caja(grupo, "Franja", suelo + Vector3.up * 0.51f, new Vector3(3.5f, 0.03f, 0.25f), 0f, matAmarillo);
        var chasis = InstanciarModelo(modelo, grupo, "Chasis", Vector3.zero, 0f, 1f, modelo == ModeloCentinela ? matQuaterniusGrande : matQuaternius);
        foreach (var anim in chasis.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(anim);
        chasis.transform.rotation = Quaternion.Euler(0, -90f, 0);
        Apoyar(chasis, suelo + Vector3.up * 0.5f, 1.6f);
        Barra(grupo, "Pinza", suelo + new Vector3(0, 2.4f, 0), suelo + new Vector3(0, C.AltoMuro - 0.7f, 0), 0.18f, matAcero);
        Caja(grupo, "Pinza_Cabezal", suelo + Vector3.up * 2.35f, new Vector3(0.8f, 0.2f, 0.8f), 0f, matAmarillo);
    }
}
