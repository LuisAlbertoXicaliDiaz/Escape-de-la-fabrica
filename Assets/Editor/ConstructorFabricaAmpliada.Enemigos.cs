using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Diseño visual de los enemigos de Nivel_FabricaAmpliada (parte del constructor).
/// Desde la Beta los cuerpos son modelos de terceros con licencia CC0 (ver ConstructorFabricaAmpliada.ModelosEnemigos
/// y Documentacion/Assets_Enemigos.md); las piezas del Industrial Zone Pack y las primitivas solo se usan para la base
/// de la torreta y las señales luminosas.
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
    // Dron de vigilancia: modelo Enemy_EyeDrone (Quaternius, CC0) con su rig y animaciones.
    // Rol: rápido y frágil; presiona al jugador y castiga quedarse quieto.
    // =====================================================================

    static GameObject Dron(Transform g, string nombre, Vector3 pos, Transform[] puntos)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = pos;
        var agente = raiz.AddComponent<NavMeshAgent>();
        agente.radius = 0.8f; agente.height = 1f; agente.baseOffset = 2.2f; agente.speed = 3.2f; agente.angularSpeed = 300f; agente.acceleration = 14f;

        // El agente eleva la raíz con baseOffset: el modelo va centrado en el origen local.
        var v = Hijo(raiz.transform, "Visual", Vector3.zero);
        var modelo = InstanciarModelo(ModeloDron, v, "Modelo_EyeDrone", Vector3.zero, 0f, 1.15f, matQuaternius);
        var ojo = Hijo(v, "Ojo", new Vector3(0, 0, 0.55f));
        var foco = Foco(ojo, new Color(0.55f, 0.9f, 1f));
        // Lente luminosa dentro del ojo del modelo: el color del estado se lee desde lejos.
        var lente = Pieza(v, PrimitiveType.Sphere, "Lente", new Vector3(0, 0, 0.36f), Vector3.zero, new Vector3(0.3f, 0.3f, 0.06f), matCian);
        var chispas = Chispas(v, Vector3.zero);
        var sensor = Hijo(raiz.transform, "Sensor_Vision", new Vector3(0, 0, 0.7f));

        var vision = raiz.AddComponent<VisionEnemigo>();
        Set(vision, "ojo", sensor);
        Set(vision, "alcance", 13f);
        Set(vision, "anguloVision", 110f);
        var ia = raiz.AddComponent<EnemigoPatrulla>();
        Set(ia, "puntosPatrulla", puntos);
        Set(ia, "velocidadPatrulla", 3.2f);
        Set(ia, "velocidadPersecucion", 5.2f);
        Set(ia, "tiempoReaccion", 0.45f);
        Set(ia, "danio", 1);
        Set(ia, "alcanceAtaque", 1.9f);
        Set(ia, "pausaTrasAtaque", 1.3f);
        Set(ia, "preparacionAtaque", 0.45f);
        Set(ia, "embestida", 1.6f);
        Set(ia, "radioPersecucion", 16f); // medido desde R-01 a la zona de patrulla
        Set(ia, "duracionAturdido", 3.5f);
        Set(ia, "inmunidadTrasAturdido", 4f);
        Set(ia, "alturaVuelo", 2.2f);
        Set(ia, "alturaAturdido", 0.9f);
        Set(ia, "foco", foco);

        // VisualDron conserva el vaivén y la inclinación; el modelo anima sus pistones y párpados.
        var vaiven = raiz.AddComponent<VisualDron>();
        Set(vaiven, "visual", v);
        Set(vaiven, "rotores", new Object[0]);
        Set(vaiven, "propulsores", new Object[0]);
        Set(vaiven, "indicadores", new Object[0]);
        var anim = raiz.AddComponent<ModeloEnemigoAnimado>();
        Set(anim, "animacion", modelo.GetComponent<Animation>());
        Set(anim, "emisivos", new Object[] { modelo.GetComponentInChildren<Renderer>(), lente.GetComponent<Renderer>() });
        Set(anim, "chispas", chispas);
        Set(anim, "andar", "");
        Set(anim, "correr", "");
        Set(anim, "cargar", "Rig|Charging");
        Set(anim, "apagado", "");
        return raiz;
    }

    // =====================================================================
    // Robot centinela: modelo Enemy_Trilobite (Quaternius, CC0), bípedo blindado con cañones.
    // Rol: lento pero resistente; golpe fuerte a corta distancia, muy anunciado.
    // =====================================================================

    static GameObject Centinela(Transform g, string nombre, Vector3 pos, Transform[] puntos)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = pos;
        var agente = raiz.AddComponent<NavMeshAgent>();
        agente.radius = 0.8f; agente.height = 2.2f; agente.speed = 2.2f; agente.angularSpeed = 200f; agente.acceleration = 10f;
        var cap = raiz.AddComponent<CapsuleCollider>();
        cap.radius = 0.8f; cap.height = 2.1f; cap.center = new Vector3(0, 1.05f, 0);

        var v = Hijo(raiz.transform, "Visual", Vector3.zero);
        var modelo = InstanciarModelo(ModeloCentinela, v, "Modelo_Trilobite", Vector3.zero, 0f, 0.8f, matQuaterniusGrande);
        Bounds bm = AlinearAlSuelo(modelo, "Rig|Idle", raiz.transform.position.y);

        var sensor = Hijo(raiz.transform, "Sensor_Vision", new Vector3(0, 1.55f, 0.6f));
        var foco = Foco(sensor, new Color(0.55f, 0.9f, 1f));
        var chispas = Chispas(v, new Vector3(0, 1.5f, 0));
        // Visor frontal bajo el borde del caparazón (el modelo no tiene ojos): delata hacia dónde mira y su estado.
        // El caparazón es un disco: su borde delantero está a un radio (media anchura) del centro.
        var visor = Pieza(v, PrimitiveType.Cube, "Visor",
                          new Vector3(0, bm.max.y - raiz.transform.position.y - 0.36f, bm.center.z - raiz.transform.position.z + bm.extents.x * 0.93f),
                          Vector3.zero, new Vector3(0.7f, 0.08f, 0.08f), matRojo);

        var vision = raiz.AddComponent<VisionEnemigo>();
        Set(vision, "ojo", sensor);
        Set(vision, "alcance", 14f);
        Set(vision, "anguloVision", 110f);
        var ia = raiz.AddComponent<EnemigoPatrulla>();
        Set(ia, "puntosPatrulla", puntos);
        Set(ia, "velocidadPatrulla", 2.2f);
        Set(ia, "velocidadPersecucion", 4.6f);
        Set(ia, "danio", 2);
        Set(ia, "alcanceAtaque", 2.6f);
        Set(ia, "pausaTrasAtaque", 2f);
        Set(ia, "preparacionAtaque", 0.8f);
        Set(ia, "embestida", 2.2f);
        Set(ia, "radioPersecucion", 12f); // medido desde R-01 a la zona de patrulla
        Set(ia, "duracionAturdido", 2.5f);
        Set(ia, "inmunidadTrasAturdido", 6f);
        Set(ia, "foco", foco);

        var anim = raiz.AddComponent<ModeloEnemigoAnimado>();
        Set(anim, "animacion", modelo.GetComponent<Animation>());
        var emisivos = new System.Collections.Generic.List<Object>(modelo.GetComponentsInChildren<Renderer>()) { visor.GetComponent<Renderer>() };
        Set(anim, "emisivos", emisivos.ToArray());
        Set(anim, "chispas", chispas);
        Set(anim, "cuerpo", v);
        Set(anim, "velocidadAndar", 2.2f);
        Set(anim, "velocidadCorrer", 4.6f);
        return raiz;
    }

    /// <summary>
    /// Coloca el modelo con los pies en el suelo usando la primera pose del clip indicado.
    /// Devuelve sus límites reales en el mundo (los de los renderers llevan margen para las animaciones).
    /// </summary>
    static Bounds AlinearAlSuelo(GameObject modelo, string clip, float sueloY)
    {
        var anim = modelo.GetComponent<Animation>();
        var c = anim != null ? anim.GetClip(clip) : null;
        if (c != null) c.SampleAnimation(modelo, 0f);
        bool hay = false;
        var b = new Bounds();
        foreach (var smr in modelo.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var m = new Mesh();
            smr.BakeMesh(m, true);
            foreach (var p in m.vertices)
            {
                Vector3 w = smr.transform.TransformPoint(p); // los huesos del rig llevan escala 100
                if (!hay) { b = new Bounds(w, Vector3.zero); hay = true; } else b.Encapsulate(w);
            }
            Object.DestroyImmediate(m);
        }
        Vector3 subir = Vector3.up * (hay ? sueloY - b.min.y : 0f);
        C.Informe.Add(modelo.name + ": " + b.size.ToString("F2") + " m, se sube " + subir.y.ToString("F2") + " m para apoyar en el suelo.");
        modelo.transform.position += subir;
        b.center += subir;
        AjustarLimites(modelo);
        return b;
    }

    // =====================================================================
    // Torreta eléctrica: base de hormigón anclada y torreta doble del Space Kit (Kenney, CC0)
    // con materiales industriales del proyecto, sensor, núcleo y LED de estado.
    // =====================================================================

    static TorretaElectrica Torreta(Transform g, string nombre, Vector3 suelo, float rotY, bool encendida)
    {
        var raiz = new GameObject(nombre);
        raiz.transform.SetParent(g, false);
        raiz.transform.position = suelo;

        // Base pesada (su collider es el único de la torreta), marca de suelo y pernos.
        var basePesada = PiezaPack(C.Prop("Concrete_Pipe_Vertical_Short"), raiz.transform, "Base", new Vector3(0, 0.6f, 0), Vector3.zero, Vector3.one * 0.55f, null, true);
        float alturaBase = C.Medir(basePesada).max.y;
        Pieza(raiz.transform, PrimitiveType.Cylinder, "Marca_Suelo", new Vector3(0, 0.01f, 0), Vector3.zero, new Vector3(2.3f, 0.005f, 2.3f), matAmarillo);
        foreach (var s in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
            Pieza(raiz.transform, PrimitiveType.Cylinder, "Perno", new Vector3(0.95f * s.x, 0.05f, 0.95f * s.y), Vector3.zero, new Vector3(0.14f, 0.05f, 0.14f), matAcero);

        // Modelo: la malla raíz es el pedestal y el hijo "turret" la cabeza giratoria.
        const float escala = 2.6f;
        var modelo = InstanciarModelo(ModeloTorreta, raiz.transform, "Modelo_Torreta", Vector3.zero, 0f, escala, null);
        foreach (var r in modelo.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mats[i] == null ? matMetalOscuro
                        : mats[i].name == "metalRed" ? matAmarillo
                        : mats[i].name == "metal" ? matAcero
                        : mats[i].name == "dark" ? matGoma : matMetalOscuro;
            r.sharedMaterials = mats;
        }
        var cabezaModelo = modelo.transform.Find("turret");
        Bounds bp = C.Medir(modelo);
        modelo.transform.position += new Vector3(suelo.x - bp.center.x, alturaBase - bp.min.y, suelo.z - bp.center.z);

        Bounds bc = C.Medir(cabezaModelo.gameObject);
        var cabeza = new GameObject("Cabeza").transform;
        cabeza.SetParent(raiz.transform, false);
        cabeza.position = new Vector3(suelo.x, bc.center.y, suelo.z);
        var inc = Hijo(cabeza, "Inclinacion", Vector3.zero);
        cabezaModelo.SetParent(inc, true);
        cabezaModelo.position += new Vector3(suelo.x - bc.center.x, 0f, suelo.z - bc.center.z);
        float frente = bc.extents.z;

        // Señales: sensor de adquisición, núcleo trasero, LED laterales y orbe de carga en la boca.
        var indicadores = new System.Collections.Generic.List<Renderer>
        {
            Pieza(inc, PrimitiveType.Sphere, "Sensor", new Vector3(0, bc.extents.y + 0.05f, frente * 0.55f), Vector3.zero, Vector3.one * 0.16f, matRojo).GetComponent<Renderer>(),
        };
        foreach (float sx in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
                indicadores.Add(Pieza(inc, PrimitiveType.Cube, "LED_" + i, new Vector3((bc.extents.x + 0.01f) * sx, 0.12f - 0.1f * i, -frente * 0.4f), Vector3.zero, new Vector3(0.03f, 0.05f, 0.08f), matRojo).GetComponent<Renderer>());
        var nucleo = Pieza(inc, PrimitiveType.Sphere, "Nucleo", new Vector3(0, 0.05f, -frente - 0.05f), Vector3.zero, Vector3.one * 0.26f, matCian).GetComponent<Renderer>();
        // Dos cañones que sobresalen de las cápsulas laterales, con bocas que se encienden al cargar.
        float xCanon = bc.extents.x * 0.78f;
        foreach (float sx in new[] { -1f, 1f })
        {
            Barra(inc, "Canon", new Vector3(xCanon * sx, -0.05f, frente - 0.2f), new Vector3(xCanon * sx, -0.05f, frente + 0.55f), 0.17f, matMetalOscuro);
            indicadores.Add(Pieza(inc, PrimitiveType.Cylinder, "Boca_Canon", new Vector3(xCanon * sx, -0.05f, frente + 0.56f), new Vector3(90, 0, 0), new Vector3(0.12f, 0.01f, 0.12f), matRojo).GetComponent<Renderer>());
        }
        var orbe = Pieza(inc, PrimitiveType.Sphere, "Orbe_Carga", new Vector3(0, 0f, frente + 0.3f), Vector3.zero, Vector3.one * 0.001f, matAmbar);

        var boca = Hijo(cabeza, "Boca", new Vector3(0, 0f, frente + 0.4f));
        var luz = C.Luz(cabeza, "Luz", cabeza.position + Vector3.up * 0.9f, Color.red, 4f, 6f);
        var chispas = Chispas(cabeza, new Vector3(0, 0.1f, 0.3f));
        cabeza.rotation = Quaternion.Euler(0, rotY, 0);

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
        Set(vision, "alcance", 17f);
        Set(vision, "anguloVision", 140f);
        var t = raiz.AddComponent<TorretaElectrica>();
        Set(t, "cabeza", cabeza);
        Set(t, "boca", boca);
        Set(t, "luz", luz);
        Set(t, "laser", laser);
        Set(t, "materialProyectil", matProyectil);
        Set(t, "encendidaAlEmpezar", encendida);
        Set(t, "tiempoCarga", 0.95f);
        Set(t, "tiempoRecarga", 1.3f);
        Set(t, "velocidadProyectil", 13f);
        Set(t, "duracionAturdida", 3.5f);

        var anim = raiz.AddComponent<VisualTorreta>();
        Set(anim, "inclinacion", inc);
        Set(anim, "orbe", orbe.transform);
        Set(anim, "boca", boca);
        Set(anim, "nucleo", new Object[] { nucleo });
        Set(anim, "indicadores", indicadores.ToArray());
        Set(anim, "chispas", chispas);
        Set(anim, "tiempoCarga", 0.95f);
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
