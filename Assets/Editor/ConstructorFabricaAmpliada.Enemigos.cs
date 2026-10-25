using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Diseño visual de los enemigos de Nivel_FabricaAmpliada (parte del constructor).
///
/// Cada enemigo tiene la misma estructura:
///   Raíz      -> lógica (NavMeshAgent / EnemigoPatrulla / TorretaElectrica, VisionEnemigo, collider)
///   Sensor    -> transform fijo que usa VisionEnemigo (no se inclina con la animación)
///   Visual    -> geometría sin colliders, animada por VisualDron / VisualCentinela / VisualTorreta
/// Las piezas combinan mallas del Industrial Zone Pack (tanques, bridas, aisladores, bobinas, tubos,
/// barandillas, bolardos) y primitivas con materiales URP compartidos.
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    const string RutaPrefabs = "Assets/Industrial_Zone_Modular_Pack/Prefabs/";
    static Material matMetalOscuro, matAcero, matAmarillo, matGoma;

    static void CrearMaterialesEnemigos()
    {
        matMetalOscuro = Solido("Enemigo_MetalOscuro", new Color(0.13f, 0.14f, 0.16f), 0.85f, 0.55f);
        matAcero = Solido("Enemigo_Acero", new Color(0.52f, 0.54f, 0.57f), 0.9f, 0.62f);
        matAmarillo = Solido("Enemigo_AmarilloSeguridad", new Color(0.95f, 0.66f, 0.07f), 0.35f, 0.45f);
        matGoma = Solido("Enemigo_Goma", new Color(0.05f, 0.05f, 0.055f), 0f, 0.25f);
    }

    static Material Solido(string nombre, Color color, float metal, float suavidad)
    {
        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", suavidad);
        EditorUtility.SetDirty(m);
        return m;
    }

    // =====================================================================
    // Dron de vigilancia: fuselaje compacto, cuatro rotores con guarda, ojo óptico frontal
    // =====================================================================

    static GameObject Dron(Transform g, string nombre, Vector3 pos, Transform[] puntos)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = pos;
        var agente = raiz.AddComponent<NavMeshAgent>();
        agente.radius = 0.8f; agente.height = 1f; agente.baseOffset = 2.2f; agente.speed = 3f; agente.angularSpeed = 240f; agente.acceleration = 10f;

        // El agente eleva la raíz con baseOffset: el modelo va centrado en el origen local.
        var v = Hijo(raiz.transform, "Visual", Vector3.zero);
        PiezaPack(C.Prop("Liquid_Container_Horizontal_Small"), v, "Fuselaje", Vector3.zero, new Vector3(0, 90, 0), Vector3.one * 0.13f);
        Pieza(v, PrimitiveType.Cube, "Blindaje_Superior", new Vector3(0, 0.25f, 0.05f), Vector3.zero, new Vector3(0.42f, 0.07f, 0.85f), matMetalOscuro);
        Pieza(v, PrimitiveType.Cube, "Franja_Delantera", new Vector3(0, 0.29f, 0.32f), Vector3.zero, new Vector3(0.43f, 0.02f, 0.09f), matAmarillo);
        Pieza(v, PrimitiveType.Cube, "Franja_Trasera", new Vector3(0, 0.29f, -0.22f), Vector3.zero, new Vector3(0.43f, 0.02f, 0.09f), matAmarillo);
        Pieza(v, PrimitiveType.Cube, "Aleta", new Vector3(0, 0.36f, -0.45f), new Vector3(-20, 0, 0), new Vector3(0.04f, 0.2f, 0.28f), matAmarillo);

        // Ojo óptico dentro de una brida, con lente emisora.
        PiezaPack(C.Prop("Pipe_Connector"), v, "Anillo_Sensor", new Vector3(0, 0, 0.68f), new Vector3(0, 90, 0), Vector3.one * 0.11f);
        var ojo = Pieza(v, PrimitiveType.Sphere, "Ojo", new Vector3(0, 0, 0.66f), Vector3.zero, Vector3.one * 0.34f, matCian);
        var lente = Pieza(v, PrimitiveType.Cylinder, "Lente", new Vector3(0, 0, 0.84f), new Vector3(90, 0, 0), new Vector3(0.16f, 0.01f, 0.16f), matCian);
        Pieza(v, PrimitiveType.Cube, "Visera", new Vector3(0, 0.21f, 0.7f), new Vector3(12, 0, 0), new Vector3(0.36f, 0.05f, 0.26f), matMetalOscuro);

        // Cuatro brazos con motor, guarda circular, rotor y propulsor.
        var rotores = new Transform[4];
        var propulsores = new Renderer[4];
        int k = 0;
        foreach (var s in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
        {
            Vector3 extremo = new Vector3(0.78f * s.x, 0.1f, 0.55f * s.y);
            Barra(v, "Brazo", new Vector3(0.12f * s.x, 0.06f, 0.1f * s.y), extremo, 0.06f, matAcero);
            Pieza(v, PrimitiveType.Cylinder, "Motor", extremo, Vector3.zero, new Vector3(0.16f, 0.06f, 0.16f), matMetalOscuro);
            PiezaPack(C.Prop("Silo_Big_1_Railings"), v, "Guarda", extremo + Vector3.up * 0.02f, Vector3.zero, Vector3.one * 0.022f);
            var rotor = Hijo(v, "Rotor", extremo + Vector3.up * 0.07f);
            Pieza(rotor, PrimitiveType.Cube, "Pala_A", Vector3.zero, Vector3.zero, new Vector3(0.52f, 0.01f, 0.05f), matGoma);
            Pieza(rotor, PrimitiveType.Cube, "Pala_B", Vector3.zero, new Vector3(0, 90, 0), new Vector3(0.52f, 0.01f, 0.05f), matGoma);
            rotores[k] = rotor;
            propulsores[k++] = Pieza(v, PrimitiveType.Cylinder, "Propulsor", extremo + Vector3.down * 0.06f, Vector3.zero, new Vector3(0.22f, 0.004f, 0.22f), matCian).GetComponent<Renderer>();
        }

        // Sensor ventral (aislador), pinzas y antena con LED.
        PiezaPack(C.Prop("Electric_Pillar_Element"), v, "Sensor_Ventral", new Vector3(0, -0.3f, 0.05f), new Vector3(0, 90, 0), Vector3.one * 0.11f);
        Pieza(v, PrimitiveType.Cube, "Pinza_I", new Vector3(-0.12f, -0.3f, 0.45f), new Vector3(30, 0, 10), new Vector3(0.04f, 0.22f, 0.04f), matAcero);
        Pieza(v, PrimitiveType.Cube, "Pinza_D", new Vector3(0.12f, -0.3f, 0.45f), new Vector3(30, 0, -10), new Vector3(0.04f, 0.22f, 0.04f), matAcero);
        Pieza(v, PrimitiveType.Cylinder, "Antena", new Vector3(0.12f, 0.42f, -0.4f), Vector3.zero, new Vector3(0.02f, 0.12f, 0.02f), matAcero);
        var leds = new[]
        {
            Pieza(v, PrimitiveType.Sphere, "LED_Antena", new Vector3(0.12f, 0.56f, -0.4f), Vector3.zero, Vector3.one * 0.06f, matRojo).GetComponent<Renderer>(),
            Pieza(v, PrimitiveType.Sphere, "LED_I", new Vector3(-0.24f, 0.05f, 0.3f), Vector3.zero, Vector3.one * 0.06f, matRojo).GetComponent<Renderer>(),
            Pieza(v, PrimitiveType.Sphere, "LED_D", new Vector3(0.24f, 0.05f, 0.3f), Vector3.zero, Vector3.one * 0.06f, matRojo).GetComponent<Renderer>(),
            lente.GetComponent<Renderer>(),
        };
        var foco = Foco(ojo.transform, new Color(0.55f, 0.9f, 1f));
        var chispas = Chispas(v, Vector3.zero);
        var sensor = Hijo(raiz.transform, "Sensor_Vision", new Vector3(0, 0, 0.7f));

        var vision = raiz.AddComponent<VisionEnemigo>();
        Set(vision, "ojo", sensor);
        Set(vision, "alcance", 11f);
        Set(vision, "anguloVision", 100f);
        var ia = raiz.AddComponent<EnemigoPatrulla>();
        Set(ia, "puntosPatrulla", puntos);
        Set(ia, "alturaVuelo", 2.2f);
        Set(ia, "alturaAturdido", 0.9f);
        Set(ia, "foco", foco);
        Set(ia, "ojoVisible", ojo.GetComponent<Renderer>());

        var anim = raiz.AddComponent<VisualDron>();
        Set(anim, "visual", v);
        Set(anim, "rotores", rotores);
        Set(anim, "propulsores", propulsores);
        Set(anim, "indicadores", leds);
        Set(anim, "chispas", chispas);
        return raiz;
    }

    // =====================================================================
    // Robot centinela: chasis con ruedas, torso amarillo blindado, núcleo de energía y cabeza con visor
    // =====================================================================

    static GameObject Centinela(Transform g, string nombre, Vector3 pos, Transform[] puntos)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = pos;
        var agente = raiz.AddComponent<NavMeshAgent>();
        agente.radius = 0.8f; agente.height = 2.4f; agente.speed = 2.2f; agente.angularSpeed = 180f;
        var cap = raiz.AddComponent<CapsuleCollider>();
        cap.radius = 0.8f; cap.height = 2.6f; cap.center = new Vector3(0, 1.3f, 0);

        var v = Hijo(raiz.transform, "Visual", Vector3.zero);
        // Tren de rodaje: dos bogies amarillos con dos ruedas cada uno (bobinas de cable como llantas).
        var ruedas = new Transform[4];
        int k = 0;
        foreach (float sx in new[] { -1f, 1f })
        {
            Pieza(v, PrimitiveType.Cube, "Bogie", new Vector3(0.58f * sx, 0.45f, 0), Vector3.zero, new Vector3(0.14f, 0.24f, 1.5f), matAmarillo);
            foreach (float sz in new[] { -1f, 1f })
            {
                var eje = Hijo(v, "Rueda", new Vector3(0.78f * sx, 0.38f, 0.55f * sz));
                PiezaPack(C.Prop("Cable_Spool"), eje, "Llanta", Vector3.zero, new Vector3(0, 0, 90), new Vector3(0.38f, 0.17f, 0.38f));
                PiezaPack(C.Prop("Pipe_Connector"), eje, "Buje", new Vector3(0.17f * sx, 0, 0), Vector3.zero, Vector3.one * 0.06f);
                ruedas[k++] = eje;
            }
        }
        Pieza(v, PrimitiveType.Cube, "Chasis", new Vector3(0, 0.72f, 0), Vector3.zero, new Vector3(1.1f, 0.3f, 1.45f), matMetalOscuro);
        // Parachoques con franjas de peligro alternas.
        Pieza(v, PrimitiveType.Cube, "Parachoques", new Vector3(0, 0.62f, 0.8f), Vector3.zero, new Vector3(1.05f, 0.24f, 0.16f), matMetalOscuro);
        for (int i = 0; i < 5; i++)
            Pieza(v, PrimitiveType.Cube, "Franja_Peligro", new Vector3(-0.42f + 0.21f * i, 0.62f, 0.885f), new Vector3(0, 0, 35), new Vector3(0.09f, 0.3f, 0.02f), i % 2 == 0 ? matAmarillo : matGoma);

        // Torso y núcleo de energía tras una escotilla redonda.
        PiezaPack(C.Prop("Container_Small_Cylinder"), v, "Torso", new Vector3(0, 1.45f, -0.05f), Vector3.zero, Vector3.one * 0.8f, matAmarillo);
        Pieza(v, PrimitiveType.Cylinder, "Escotilla", new Vector3(0, 1.45f, 0.38f), new Vector3(90, 0, 0), new Vector3(0.62f, 0.05f, 0.62f), matMetalOscuro);
        var nucleo = Pieza(v, PrimitiveType.Sphere, "Nucleo", new Vector3(0, 1.45f, 0.46f), Vector3.zero, Vector3.one * 0.3f, matCian).GetComponent<Renderer>();
        PiezaPack(C.Prop("Pipe_Connector"), v, "Anillo_Nucleo", new Vector3(0, 1.45f, 0.46f), new Vector3(0, 90, 0), Vector3.one * 0.085f);

        // Hombreras con franjas de peligro, brazos-cañón y escapes.
        var indicadores = new System.Collections.Generic.List<Renderer>();
        foreach (float sx in new[] { -1f, 1f })
        {
            Pieza(v, PrimitiveType.Cube, "Hombrera", new Vector3(0.58f * sx, 2.02f, 0), new Vector3(0, 0, -22f * sx), new Vector3(0.38f, 0.12f, 0.66f), matAmarillo);
            Pieza(v, PrimitiveType.Cube, "Hombrera_Base", new Vector3(0.5f * sx, 1.93f, 0), new Vector3(0, 0, -22f * sx), new Vector3(0.3f, 0.08f, 0.56f), matMetalOscuro);
            PiezaPack(C.Prop("Pipe_Tile_Short"), v, "Brazo_Canon", new Vector3(0.68f * sx, 1.45f, 0.18f), new Vector3(0, 90, 0), Vector3.one * 0.1f);
            indicadores.Add(Pieza(v, PrimitiveType.Sphere, "Boca_Brazo", new Vector3(0.68f * sx, 1.45f, 0.45f), Vector3.zero, Vector3.one * 0.15f, matRojo).GetComponent<Renderer>());
            Pieza(v, PrimitiveType.Cylinder, "Escape", new Vector3(0.22f * sx, 2.15f, -0.42f), Vector3.zero, new Vector3(0.12f, 0.2f, 0.12f), matAcero);
        }

        // Cabeza giratoria con visor rojo y antena.
        var cabeza = Hijo(v, "Cabeza", new Vector3(0, 2.25f, 0));
        Pieza(cabeza, PrimitiveType.Sphere, "Craneo", new Vector3(0, 0.08f, 0), Vector3.zero, new Vector3(0.7f, 0.45f, 0.62f), matMetalOscuro);
        var visor = Pieza(cabeza, PrimitiveType.Cube, "Visor", new Vector3(0, 0.08f, 0.29f), Vector3.zero, new Vector3(0.48f, 0.1f, 0.06f), matRojo);
        Pieza(cabeza, PrimitiveType.Cube, "Placa_Frontal", new Vector3(0, -0.07f, 0.25f), new Vector3(15, 0, 0), new Vector3(0.5f, 0.08f, 0.12f), matAmarillo);
        PiezaPack(C.Prop("Electric_Pillar_Element"), cabeza, "Antena", new Vector3(0.22f, 0.38f, -0.1f), new Vector3(0, 0, 90), Vector3.one * 0.07f);

        var sensor = Hijo(raiz.transform, "Sensor_Vision", new Vector3(0, 2.33f, 0.35f));
        var foco = Foco(sensor, new Color(0.55f, 0.9f, 1f));
        var chispas = Chispas(v, new Vector3(0, 1.6f, 0));

        var vision = raiz.AddComponent<VisionEnemigo>();
        Set(vision, "ojo", sensor);
        Set(vision, "alcance", 12f);
        Set(vision, "anguloVision", 110f);
        var ia = raiz.AddComponent<EnemigoPatrulla>();
        Set(ia, "puntosPatrulla", puntos);
        Set(ia, "velocidadPatrulla", 2.2f);
        Set(ia, "velocidadPersecucion", 4.2f);
        Set(ia, "danio", 2);
        Set(ia, "alcanceAtaque", 2.2f);
        Set(ia, "duracionAturdido", 2.5f);
        Set(ia, "inmunidadTrasAturdido", 6f);
        Set(ia, "foco", foco);
        Set(ia, "ojoVisible", visor.GetComponent<Renderer>());

        var anim = raiz.AddComponent<VisualCentinela>();
        Set(anim, "visual", v);
        Set(anim, "cabeza", cabeza);
        Set(anim, "ruedas", ruedas);
        Set(anim, "nucleo", new Object[] { nucleo });
        Set(anim, "indicadores", indicadores.ToArray());
        Set(anim, "chispas", chispas);
        return raiz;
    }

    // =====================================================================
    // Torreta eléctrica: base de hormigón anclada, pedestal, cabeza giratoria con emisor de bobina
    // =====================================================================

    static TorretaElectrica Torreta(Transform g, string nombre, Vector3 suelo, float rotY, bool encendida)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = suelo;

        // Base pesada (su collider es el único de la torreta), marca de suelo y pernos.
        PiezaPack(C.Prop("Concrete_Pipe_Vertical_Short"), raiz.transform, "Base", new Vector3(0, 0.6f, 0), Vector3.zero, Vector3.one * 0.55f, null, true);
        Pieza(raiz.transform, PrimitiveType.Cylinder, "Marca_Suelo", new Vector3(0, 0.01f, 0), Vector3.zero, new Vector3(2.3f, 0.005f, 2.3f), matAmarillo);
        foreach (var s in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
            Pieza(raiz.transform, PrimitiveType.Cylinder, "Perno", new Vector3(0.95f * s.x, 0.05f, 0.95f * s.y), Vector3.zero, new Vector3(0.14f, 0.05f, 0.14f), matAcero);
        Pieza(raiz.transform, PrimitiveType.Cylinder, "Pedestal", new Vector3(0, 1.55f, 0), Vector3.zero, new Vector3(0.45f, 0.45f, 0.45f), matMetalOscuro);

        var cabeza = new GameObject("Cabeza").transform;
        cabeza.SetParent(raiz.transform, false);
        cabeza.SetPositionAndRotation(suelo + Vector3.up * 2.1f, Quaternion.Euler(0, rotY, 0));
        var inc = Hijo(cabeza, "Inclinacion", Vector3.zero);
        PiezaPack(C.Prop("Pipe_Connector"), inc, "Anillo_Giro", new Vector3(0, -0.18f, 0), new Vector3(0, 0, 90), Vector3.one * 0.11f);
        PiezaPack(C.Prop("Liquid_Container_Horizontal_Small"), inc, "Cuerpo", new Vector3(0, 0, -0.05f), new Vector3(0, 90, 0), Vector3.one * 0.085f);
        Pieza(inc, PrimitiveType.Cube, "Blindaje_I", new Vector3(-0.27f, 0, 0.05f), Vector3.zero, new Vector3(0.06f, 0.38f, 0.7f), matAmarillo);
        Pieza(inc, PrimitiveType.Cube, "Blindaje_D", new Vector3(0.27f, 0, 0.05f), Vector3.zero, new Vector3(0.06f, 0.38f, 0.7f), matAmarillo);
        PiezaPack(C.Prop("Pipe_Tile_Short"), inc, "Canon", new Vector3(0, 0.05f, 0.55f), new Vector3(0, 90, 0), Vector3.one * 0.08f);
        var bobina = Hijo(inc, "Bobina", new Vector3(0, 0.05f, 0.8f));
        PiezaPack(C.Prop("Electric_Pillar_Element"), bobina, "Emisor", Vector3.zero, new Vector3(0, 90, 0), Vector3.one * 0.13f);
        PiezaPack(C.Prop("Pipe_Connector"), inc, "Boquilla", new Vector3(0, 0.05f, 1.0f), new Vector3(0, 90, 0), Vector3.one * 0.06f);
        var orbe = Pieza(inc, PrimitiveType.Sphere, "Orbe_Carga", new Vector3(0, 0.05f, 1.06f), Vector3.zero, Vector3.one * 0.001f, matAmbar);
        var nucleo = Pieza(inc, PrimitiveType.Sphere, "Nucleo", new Vector3(0, 0.27f, -0.3f), Vector3.zero, Vector3.one * 0.24f, matCian).GetComponent<Renderer>();
        var indicadores = new System.Collections.Generic.List<Renderer>
        {
            Pieza(inc, PrimitiveType.Sphere, "Sensor", new Vector3(0.2f, 0.16f, 0.38f), Vector3.zero, Vector3.one * 0.1f, matRojo).GetComponent<Renderer>(),
        };
        for (int i = 0; i < 3; i++)
        {
            indicadores.Add(Pieza(inc, PrimitiveType.Cube, "LED_" + i, new Vector3(0.305f, 0.12f - 0.08f * i, -0.1f), Vector3.zero, new Vector3(0.02f, 0.04f, 0.06f), matRojo).GetComponent<Renderer>());
            indicadores.Add(Pieza(inc, PrimitiveType.Cube, "LED_" + i, new Vector3(-0.305f, 0.12f - 0.08f * i, -0.1f), Vector3.zero, new Vector3(0.02f, 0.04f, 0.06f), matRojo).GetComponent<Renderer>());
        }

        // La cabeza se escala para guardar proporción con la base; la boca (fuera de la inclinación) se ajusta igual.
        const float escalaCabeza = 1.35f;
        inc.localScale = Vector3.one * escalaCabeza;
        var boca = Hijo(cabeza, "Boca", new Vector3(0, 0.05f, 1.1f) * escalaCabeza);
        var luz = C.Luz(cabeza, "Luz", cabeza.position + Vector3.up * 0.6f, Color.red, 4f, 6f);
        var chispas = Chispas(cabeza, new Vector3(0, 0.1f, 0.3f));

        var laserGO = new GameObject("Laser");
        laserGO.transform.SetParent(cabeza, false);
        var laser = laserGO.AddComponent<LineRenderer>();
        laser.positionCount = 2; laser.useWorldSpace = true; laser.widthMultiplier = 0.04f;
        laser.sharedMaterial = matLaser;
        laser.startColor = laser.endColor = new Color(1f, 0.6f, 0.1f, 0.9f);
        laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        laser.enabled = false;

        var vision = raiz.AddComponent<VisionEnemigo>();
        Set(vision, "ojo", cabeza);
        Set(vision, "alcance", 15f);
        Set(vision, "anguloVision", 140f);
        var t = raiz.AddComponent<TorretaElectrica>();
        Set(t, "cabeza", cabeza);
        Set(t, "boca", boca);
        Set(t, "luz", luz);
        Set(t, "laser", laser);
        Set(t, "materialProyectil", matProyectil);
        Set(t, "encendidaAlEmpezar", encendida);

        var anim = raiz.AddComponent<VisualTorreta>();
        Set(anim, "inclinacion", inc);
        Set(anim, "bobina", bobina);
        Set(anim, "orbe", orbe.transform);
        Set(anim, "boca", boca);
        Set(anim, "nucleo", new Object[] { nucleo });
        Set(anim, "indicadores", indicadores.ToArray());
        Set(anim, "chispas", chispas);
        return t;
    }

    // =====================================================================
    // Utilidades de modelado
    // =====================================================================

    static Transform Hijo(Transform padre, string nombre, Vector3 local)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        t.localPosition = local;
        return t;
    }

    /// <summary>Primitiva sin collider, en coordenadas locales del padre.</summary>
    static GameObject Pieza(Transform padre, PrimitiveType tipo, string nombre, Vector3 local, Vector3 euler, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>Cilindro entre dos puntos locales (brazos, puntales).</summary>
    static GameObject Barra(Transform padre, string nombre, Vector3 desde, Vector3 hasta, float grosor, Material mat)
    {
        Vector3 d = hasta - desde;
        var go = Pieza(padre, PrimitiveType.Cylinder, nombre, (desde + hasta) * 0.5f, Vector3.zero, new Vector3(grosor, d.magnitude * 0.5f, grosor), mat);
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
        return go;
    }

    /// <summary>
    /// Pieza del Industrial Zone Pack como hijo: se gira y escala en local y se desplaza para que el centro
    /// de sus bounds quede en "centroLocal" (los pivotes del pack no están centrados). Sin colliders salvo
    /// que se indique.
    /// </summary>
    static GameObject PiezaPack(string ruta, Transform padre, string nombre, Vector3 centroLocal, Vector3 euler, Vector3 escala, Material mat = null, bool conCollider = false)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabs + ruta + ".prefab");
        if (prefab == null) throw new System.Exception("Prefab no encontrado: " + ruta);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        go.name = nombre;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = escala;
        Bounds b = C.Medir(go);
        go.transform.position += padre.TransformPoint(centroLocal) - b.center;
        if (!conCollider) SinColliders(go);
        if (mat != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        return go;
    }

    /// <summary>Ráfaga de chispas reutilizable (se dispara con Play al recibir el pulso).</summary>
    static ParticleSystem Chispas(Transform padre, Vector3 local)
    {
        var go = new GameObject("Chispas");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = local;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 0.6f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 0.95f, 1f), new Color(1f, 1f, 1f));
        main.gravityModifier = 1.2f;
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 30), new ParticleSystem.Burst(0.25f, 15) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = matParticulas;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }
}
