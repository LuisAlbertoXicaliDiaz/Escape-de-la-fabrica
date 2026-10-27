using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using C = ConstructorSalaMantenimiento;

/// <summary>
/// Objetos de misión legibles, módulo de energía del interruptor, etapa final ampliada con portón animado y
/// complejo industrial alrededor del mapa (parte del constructor).
/// Modelos de terceros CC0: Quaternius (tarjeta, batería) y Kenney Space Kit (módulo de energía, edificios,
/// monorraíl, tuberías, chimeneas). Ver Documentacion/Assets_Enemigos.md (sección de escenario).
/// </summary>
public static partial class ConstructorFabricaAmpliada
{
    static Transform[] patrullaDronExterior;

    // =====================================================================
    // Modelos del Kenney Space Kit con los materiales del proyecto
    // =====================================================================

    /// <summary>
    /// Coloca un modelo del Space Kit con el centro de su base en "suelo" y sustituye sus colores planos por los
    /// materiales industriales del proyecto (acero, metal oscuro, goma y amarillo de seguridad).
    /// </summary>
    static GameObject Kenney(string modelo, Transform padre, string nombre, Vector3 suelo, float rotY, Vector3 escala)
    {
        var go = InstanciarModelo(RutaKenney + "Modelos/" + modelo + ".fbx", padre, nombre, Vector3.zero, 0f, 1f, null);
        go.transform.localScale = escala;
        go.transform.rotation = Quaternion.Euler(0, rotY, 0);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name : "";
                mats[i] = n == "metalRed" ? matAmarillo : n == "metal" ? matAcero : n == "dark" ? matGoma : matMetalOscuro;
            }
            r.sharedMaterials = mats;
        }
        Bounds b = C.Medir(go);
        go.transform.position += new Vector3(suelo.x - b.center.x, suelo.y - b.min.y, suelo.z - b.center.z);
        return go;
    }

    // =====================================================================
    // Objetos de misión
    // =====================================================================

    /// <summary>
    /// Tarjeta de acceso: credencial con cordón (Quaternius) ligeramente inclinada, marco holográfico cian,
    /// proyector en el suelo, haz de luz vertical visible desde lejos y una luz suave.
    /// </summary>
    static void VisualTarjeta(Transform raiz, Vector3 pos)
    {
        var giro = Hijo(raiz, "Credencial", Vector3.zero);
        giro.localRotation = Quaternion.Euler(0, 0, 18);
        var tarjeta = InstanciarModelo(RutaQuaternius + "Modelos/Prop_KeyCard.fbx", giro, "Tarjeta_Modelo", Vector3.zero, 0f, 1.8f, matPropsQ1);
        Bounds b = C.Medir(tarjeta);
        tarjeta.transform.position += pos - b.center;
        // Marco luminoso detrás de la credencial: la silueta se lee aunque esté de canto.
        Pieza(giro, PrimitiveType.Cube, "Marco_Holo_Sup", new Vector3(0, 0.46f, -0.06f), Vector3.zero, new Vector3(0.42f, 0.03f, 0.02f), matCian);
        Pieza(giro, PrimitiveType.Cube, "Marco_Holo_Inf", new Vector3(0, -0.36f, -0.06f), Vector3.zero, new Vector3(0.42f, 0.03f, 0.02f), matCian);
        Pieza(giro, PrimitiveType.Cube, "Marco_Holo_I", new Vector3(-0.2f, 0.05f, -0.06f), Vector3.zero, new Vector3(0.03f, 0.82f, 0.02f), matCian);
        Pieza(giro, PrimitiveType.Cube, "Marco_Holo_D", new Vector3(0.2f, 0.05f, -0.06f), Vector3.zero, new Vector3(0.03f, 0.82f, 0.02f), matCian);
        // Proyector, haz y luz (el haz es lo que se ve a distancia entre estanterías).
        float suelo = SueloBajo(pos);
        var proyector = Pieza(raiz, PrimitiveType.Cylinder, "Proyector", Vector3.zero, Vector3.zero, new Vector3(0.9f, 0.02f, 0.9f), matCian);
        proyector.transform.position = new Vector3(pos.x, suelo + 0.03f, pos.z);
        var haz = Pieza(raiz, PrimitiveType.Cylinder, "Haz", Vector3.zero, Vector3.zero, new Vector3(0.35f, 2.5f, 0.35f), MaterialHaz());
        haz.transform.position = new Vector3(pos.x, suelo + 2.5f, pos.z);
        haz.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var luz = C.Luz(raiz, "Luz_Tarjeta", pos + Vector3.up * 0.6f, new Color(0.4f, 0.9f, 1f), 2.5f, 6f);
        luz.transform.SetParent(raiz, true);
    }

    /// <summary>Altura del suelo bajo un punto (para apoyar el proyector de la tarjeta).</summary>
    static float SueloBajo(Vector3 p)
    {
        Physics.SyncTransforms();
        return Physics.Raycast(p + Vector3.up * 0.2f, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
    }

    /// <summary>Material translúcido para el haz de la tarjeta (partículas sin iluminación, cian suave).</summary>
    static Material MaterialHaz()
    {
        string ruta = CarpetaMateriales + "/Haz_Tarjeta.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null) { m = new Material(matParticulas); AssetDatabase.CreateAsset(m, ruta); }
        m.SetColor("_BaseColor", new Color(0.3f, 0.9f, 1f, 0.16f));
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Batería: célula de energía (Quaternius) en vertical con aro verde y luz verde tenue.</summary>
    static void VisualBateria(Transform raiz, Vector3 pos)
    {
        var celda = InstanciarModelo(RutaQuaternius + "Modelos/Prop_HealthPack_Tube.fbx", raiz, "Bateria_Modelo", Vector3.zero, 0f, 2.4f, matPropsQ2);
        Bounds b = C.Medir(celda);
        celda.transform.position += pos - b.center;
        Pieza(raiz, PrimitiveType.Cylinder, "Aro_Carga", Vector3.zero, Vector3.zero, new Vector3(0.55f, 0.015f, 0.55f), matVerde)
            .transform.position = pos + Vector3.down * (b.extents.y + 0.05f);
        C.Luz(raiz, "Luz_Bateria", pos, new Color(0.3f, 1f, 0.45f), 1.5f, 3.5f).transform.SetParent(raiz, true);
    }

    // =====================================================================
    // Interruptor de SampleScene (cubo) -> módulo de energía
    // =====================================================================

    /// <summary>
    /// El "Interruptor" heredado de SampleScene era un cubo. Se conserva tal cual (posición, BoxCollider,
    /// PulseSwitch, ActivadorPorObjetivo); solo se oculta su malla y se le añade como hijo un módulo de energía
    /// con luces de estado que siguen a PulseSwitch (rojo sin energía, ámbar listo, cian activado).
    /// </summary>
    static void VestirInterruptor(Scene escena)
    {
        var interruptor = C.Raiz(escena, "Interruptor");
        if (interruptor == null) { C.Informe.Add("AVISO: no hay Interruptor que vestir."); return; }
        var malla = interruptor.GetComponent<MeshRenderer>();
        if (malla != null) malla.enabled = false; // PulseSwitch sigue teniendo su Renderer (no se elimina)
        Vector3 suelo = interruptor.transform.position + Vector3.down * 0.5f;

        var visual = new GameObject("Modulo_Energia").transform;
        visual.SetParent(interruptor.transform, true);
        visual.position = suelo;
        visual.localScale = Vector3.one;
        Caja(visual, "Zocalo", suelo + Vector3.up * 0.09f, new Vector3(1.1f, 0.18f, 1.1f), 0, matMetalOscuro);
        var modulo = Kenney("machine_generator", visual, "Generador", suelo + Vector3.up * 0.18f, 90f, Vector3.one * 1.9f);
        foreach (var r in modulo.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) if (mats[i] == matAmarillo) mats[i] = matAcero; // cuerpo gris: el color lo dan las luces
            r.sharedMaterials = mats;
        }
        SinColliders(modulo);
        var luces = new System.Collections.Generic.List<Renderer>();
        Bounds b = C.Medir(modulo);
        // Barra de estado en la cara frontal (hacia el pasillo, +X) y piloto superior.
        var barra = Pieza(visual, PrimitiveType.Cube, "Barra_Estado", Vector3.zero, Vector3.zero, new Vector3(0.05f, 0.12f, 0.75f), matAmbar);
        barra.transform.position = new Vector3(b.max.x + 0.02f, b.center.y, b.center.z);
        luces.Add(barra.GetComponent<Renderer>());
        var piloto = Pieza(visual, PrimitiveType.Sphere, "Piloto", Vector3.zero, Vector3.zero, Vector3.one * 0.16f, matAmbar);
        piloto.transform.position = new Vector3(b.center.x, b.max.y + 0.06f, b.center.z);
        luces.Add(piloto.GetComponent<Renderer>());
        // Rejilla de suelo amarilla que marca el punto de interacción.
        Pieza(visual, PrimitiveType.Cylinder, "Marca_Suelo", Vector3.zero, Vector3.zero, new Vector3(2f, 0.004f, 2f), matAmarillo)
            .transform.position = suelo + Vector3.up * 0.01f;
        Pieza(visual, PrimitiveType.Cylinder, "Marca_Suelo_Interior", Vector3.zero, Vector3.zero, new Vector3(1.75f, 0.004f, 1.75f), matMetalOscuro)
            .transform.position = suelo + Vector3.up * 0.016f;

        var ind = interruptor.AddComponent<IndicadorInterruptor>();
        Set(ind, "interruptor", interruptor.GetComponent<PulseSwitch>());
        Set(ind, "luces", luces.ToArray());
        C.Informe.Add("Interruptor: cubo sustituido visualmente por un módulo de energía (collider y lógica intactos).");
    }

    // =====================================================================
    // Etapa final: preparación, enfrentamiento y portón de salida
    // =====================================================================

    static void EtapaFinal(Transform g)
    {
        // --- Preparación (z 131-145): registro que explica la salida, batería y cobertura.
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Registro, new Vector3(33, 1.2f, 135.5f), "Registro 07 — Salida norte",
            "Protocolo de evacuación: el portón norte solo se abre con la evacuación activada. Al acercarse una unidad " +
            "autorizada, las balizas pasan a verde y el portón sube. La torreta de la plataforma y el dron del patio este " +
            "siguen activos: usad los contenedores y las tuberías como cobertura.");
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(4, 1f, 137), "", "");
        var cobertura = C.Grupo(g, "Cobertura");
        C.Colocar(C.Prop("Concrete_Pipe_Hirizontal_10m"), cobertura, 0, new Vector3(38, 0, 147), new Vector3(0.5f, 0, 0.5f), "Tuberia_Cobertura");
        C.Colocar(C.Prop("Road_Blocker_03"), cobertura, 0, new Vector3(28.5f, 0, 176), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Road_Blocker_03"), cobertura, 20, new Vector3(47, 0, 177.5f), new Vector3(0.5f, 0, 0.5f));
        C.Colocar(C.Prop("Road_Blocker_05"), cobertura, 90, new Vector3(4, 0, 158), new Vector3(0.5f, 0, 0.5f));

        // --- Enfrentamiento (z 145-178): torreta en la plataforma de 2 m del patio este y dron patrullando el patio.
        // Punto de control a mitad de camino, a cubierto en el patio oeste, y otra batería.
        CrearCheckpoint(raizJuego, "PuntoControl_Exterior_Medio", new Vector3(-3, 0, 166), 0);
        CrearRecogible(raizJuego, Recogible.TipoRecogible.Bateria, new Vector3(-6, 1f, 161), "", "");
        Torreta(g, "Torreta_Exterior", new Vector3(52, 2, 152), 250f, true);
        patrullaDronExterior = Puntos(g, "PatrullaDron_Exterior",
            new Vector3(50, 0, 138), new Vector3(58, 0, 160), new Vector3(54, 0, 182), new Vector3(40, 0, 176));

        // Maquinaria y andamios: alturas y siluetas distintas, también sirven de cobertura.
        var equipos = C.Grupo(g, "Equipos");
        foreach (var p in new[] { new Vector3(60, 0, 140), new Vector3(60, 0, 146) })
            Kenney("machine_generatorLarge", equipos, "Generador_Exterior", p, 90f, Vector3.one * 3f);
        for (int i = 0; i < 2; i++)
            Kenney("structure_detailed", equipos, "Andamio", new Vector3(-10, 4f * i, 186), 0f, Vector3.one * 4f);
        Kenney("satelliteDish_large", equipos, "Antena_Exterior", new Vector3(-10, 8f, 186), 200f, Vector3.one * 4f);
        foreach (var e in equipos.GetComponentsInChildren<Collider>(true)) e.enabled = false;
        // Colliders simples para la maquinaria (cobertura real sin colliders de malla complejos).
        foreach (Transform t in equipos)
        {
            Bounds b = C.Medir(t.gameObject);
            var caja = t.gameObject.AddComponent<BoxCollider>();
            caja.center = t.InverseTransformPoint(b.center);
            Vector3 s = t.lossyScale;
            caja.size = new Vector3(b.size.x / Mathf.Abs(s.x), b.size.y / Mathf.Abs(s.y), b.size.z / Mathf.Abs(s.z));
        }

        // Guía visual: luces cálidas a lo largo del camino central y luces verdes junto a la salida.
        var guia = C.Grupo(g, "Luces_Guia");
        foreach (var p in new[] { new Vector3(20, 5, 145), new Vector3(20, 5, 165), new Vector3(30, 5, 178) })
            C.Luz(guia, "Luz_Camino", p, new Color(1f, 0.75f, 0.45f), 2.5f, 12f);

        PortonSalidaNorte(C.Grupo(g, "Porton_Salida_Norte"));
    }

    /// <summary>Portón grande en el marco de la salida norte, balizas, pantallas, cartel y zona de acceso.</summary>
    static void PortonSalidaNorte(Transform g) => PortonSalida(g, new Vector3(40, 0, 190.5f), secuencia, "");

    /// <summary>
    /// Portón de salida en un marco de muro orientado en X (centro del hueco en "c"): balizas, pantallas,
    /// franjas, cartel de neón "SALIDA", efectos y zona de acceso con SalidaFinal. Se abre con la evacuación
    /// activa (nivel 1) o con un objetivo completado (nivel 2).
    /// </summary>
    static void PortonSalida(Transform g, Vector3 c, SecuenciaEscape sec, string objetivoRequerido)
    {
        var porton = Porton(g, "Porton_Salida", c, 0f, -0.25f);
        var compuerta = porton.GetComponent<CompuertaDeslizante>();
        Set(compuerta, "duracion", 3.5f);
        float zf = c.z - 0.9f; // cara del muro del lado del jugador

        var balizas = new System.Collections.Generic.List<Object>();
        var pantallas = new System.Collections.Generic.List<Object>();
        foreach (float dx in new[] { -5.4f, 5.4f })
        {
            float x = c.x + dx;
            Caja(g, "Carcasa_Baliza", new Vector3(x, 6.2f, zf), new Vector3(0.5f, 0.35f, 0.5f), 0, matMetalOscuro);
            var cupula = Esfera(g, "Cupula_Baliza", Vector3.zero, 0.4f, matRojo);
            cupula.transform.position = new Vector3(x, 6.55f, zf);
            pantallas.Add(cupula.GetComponent<Renderer>());
            var foco = new GameObject("Baliza").AddComponent<Light>();
            foco.transform.SetParent(g, false);
            foco.transform.position = new Vector3(x, 6.6f, zf - 0.2f);
            foco.type = LightType.Spot; foco.spotAngle = 50f; foco.range = 14f; foco.intensity = 3f; foco.color = Color.red;
            foco.shadows = LightShadows.None;
            balizas.Add(foco);
            Caja(g, "Marco_Pantalla", new Vector3(x, 2.6f, zf + 0.3f), new Vector3(1.3f, 0.9f, 0.12f), 0, matMetalOscuro);
            pantallas.Add(Caja(g, "Pantalla_Acceso", new Vector3(x, 2.6f, zf + 0.22f), new Vector3(1.05f, 0.62f, 0.05f), 0, matRojo).GetComponent<Renderer>());
            FranjaPeligro(g, new Vector3(x, 0.75f, zf + 0.28f), 1.6f, 1.2f);
        }
        Caja(g, "Fondo_Cartel", new Vector3(c.x, 7.4f, zf + 0.06f), new Vector3(5.4f, 1.5f, 0.1f), 0, matMetalOscuro);
        CartelNeon(g, "SALIDA", new Vector3(c.x, 7.4f, zf - 0.04f), 0.22f, matVerde);

        var efectos = new System.Collections.Generic.List<Object>
        {
            Particulas(g, "Vapor_Porton_I", new Vector3(c.x - 3.2f, 0.2f, zf - 0.1f), new Color(0.9f, 0.92f, 0.95f, 0.5f), 40f, 3f, 1.2f, 0.9f, new Vector3(0.6f, 0.1f, 0.6f)),
            Particulas(g, "Vapor_Porton_D", new Vector3(c.x + 3.2f, 0.2f, zf - 0.1f), new Color(0.9f, 0.92f, 0.95f, 0.5f), 40f, 3f, 1.2f, 0.9f, new Vector3(0.6f, 0.1f, 0.6f)),
            Chispas(g, new Vector3(c.x, 5.8f, zf - 0.1f) - g.position),
        };

        var zona = new GameObject("Zona_Acceso_Salida");
        zona.transform.SetParent(g, false);
        zona.transform.position = new Vector3(c.x, 1.5f, c.z - 6f);
        var caja = zona.AddComponent<BoxCollider>(); caja.isTrigger = true; caja.size = new Vector3(14f, 3f, 9f);
        excluirNavMesh.Add(zona);
        var salida = zona.AddComponent<SalidaFinal>();
        Set(salida, "porton", compuerta);
        Set(salida, "secuencia", sec);
        Set(salida, "objetivoRequerido", objetivoRequerido);
        Set(salida, "balizas", balizas.ToArray());
        Set(salida, "pantallas", pantallas.ToArray());
        Set(salida, "efectos", efectos.ToArray());
        C.Informe.Add("Salida: portón con secuencia de acceso (SalidaFinal) en " + c + ".");
    }

    /// <summary>Panel de franjas diagonales amarillas y negras con marco.</summary>
    static void FranjaPeligro(Transform g, Vector3 centro, float ancho, float alto)
    {
        var raiz = new GameObject("Franja_Peligro").transform;
        raiz.SetParent(g, false);
        raiz.position = centro;
        Pieza(raiz, PrimitiveType.Cube, "Fondo", Vector3.zero, Vector3.zero, new Vector3(ancho, alto, 0.04f), matGoma);
        const int n = 5;
        for (int i = 0; i < n; i++)
        {
            float x = -ancho / 2f + ancho * (i + 0.5f) / n;
            Pieza(raiz, PrimitiveType.Cube, "Franja", new Vector3(x, 0, -0.025f), new Vector3(0, 0, 35f), new Vector3(ancho / n * 0.5f, alto * 1.1f, 0.02f), matAmarillo);
        }
        // Marco que recorta las puntas de las franjas.
        Pieza(raiz, PrimitiveType.Cube, "Marco_Sup", new Vector3(0, alto / 2f + 0.06f, -0.03f), Vector3.zero, new Vector3(ancho + 0.2f, 0.32f, 0.06f), matMetalOscuro);
        Pieza(raiz, PrimitiveType.Cube, "Marco_Inf", new Vector3(0, -alto / 2f - 0.06f, -0.03f), Vector3.zero, new Vector3(ancho + 0.2f, 0.32f, 0.06f), matMetalOscuro);
        Pieza(raiz, PrimitiveType.Cube, "Marco_I", new Vector3(-ancho / 2f - 0.06f, 0, -0.03f), Vector3.zero, new Vector3(0.14f, alto + 0.5f, 0.06f), matMetalOscuro);
        Pieza(raiz, PrimitiveType.Cube, "Marco_D", new Vector3(ancho / 2f + 0.06f, 0, -0.03f), Vector3.zero, new Vector3(0.14f, alto + 0.5f, 0.06f), matMetalOscuro);
    }

    /// <summary>
    /// Letras de tubo de neón (S, A, L, I, D) dibujadas con barras sobre una rejilla de 3 x 4 celdas,
    /// para leerse desde -Z (el lado del jugador). "unidad" es el tamaño de una celda en metros.
    /// </summary>
    static void CartelNeon(Transform g, string texto, Vector3 centro, float unidad, Material mat)
    {
        var trazos = new System.Collections.Generic.Dictionary<char, Vector4[]>
        {
            { 'S', new[] { new Vector4(3, 4, 0, 4), new Vector4(0, 4, 0, 2), new Vector4(0, 2, 3, 2), new Vector4(3, 2, 3, 0), new Vector4(3, 0, 0, 0) } },
            { 'A', new[] { new Vector4(0, 0, 0, 3.2f), new Vector4(0, 3.2f, 1.5f, 4), new Vector4(1.5f, 4, 3, 3.2f), new Vector4(3, 3.2f, 3, 0), new Vector4(0, 1.8f, 3, 1.8f) } },
            { 'L', new[] { new Vector4(0, 4, 0, 0), new Vector4(0, 0, 3, 0) } },
            { 'I', new[] { new Vector4(1.5f, 0, 1.5f, 4), new Vector4(0.5f, 4, 2.5f, 4), new Vector4(0.5f, 0, 2.5f, 0) } },
            { 'D', new[] { new Vector4(0, 0, 0, 4), new Vector4(0, 4, 2, 4), new Vector4(2, 4, 3, 3), new Vector4(3, 3, 3, 1), new Vector4(3, 1, 2, 0), new Vector4(2, 0, 0, 0) } },
        };
        var raiz = new GameObject("Cartel_" + texto).transform;
        raiz.SetParent(g, false);
        raiz.position = centro;
        const float paso = 4.2f;
        float total = (texto.Length - 1) * paso + 3f;
        for (int i = 0; i < texto.Length; i++)
        {
            if (!trazos.TryGetValue(texto[i], out var lista)) continue;
            // Visto desde -Z, +X queda a la derecha del jugador: las letras avanzan hacia +X.
            float x0 = -total / 2f + i * paso;
            foreach (var t in lista)
                Barra(raiz, "Neon_" + texto[i], new Vector3((x0 + t.x) * unidad, (t.y - 2f) * unidad, 0), new Vector3((x0 + t.z) * unidad, (t.w - 2f) * unidad, 0), unidad * 0.32f, mat);
        }
        foreach (var r in raiz.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // =====================================================================
    // Complejo industrial alrededor del mapa (fuera de la zona jugable, sin colliders)
    // =====================================================================

    static void ConstruirComplejoIndustrial(Transform g)
    {
        // Norte: nave de hormigón, hangar grande, fábrica moderna y chimeneas, unidas por una tubería elevada.
        var norte = C.Grupo(g, "Norte");
        NaveHormigon(C.Grupo(norte, "Nave_Hormigon_Norte"), new Vector3(-20, 0, 248), 0f, 2);
        Kenney("hangar_largeA", norte, "Hangar_Norte", new Vector3(62, 0, 245), 0f, Vector3.one * 10f);
        FabricaModerna(C.Grupo(norte, "Fabrica_Moderna_Norte"), new Vector3(110, 0, 228), 0f, 3, 2);
        foreach (var p in new[] { new Vector3(-62, 0, 238), new Vector3(-55, 0, 246), new Vector3(150, 0, 236) })
            Kenney("chimney_detailed", norte, "Chimenea", p, 0f, new Vector3(9f, 15f, 9f));
        TuberiaElevada(C.Grupo(norte, "Tuberia_Norte"), new Vector3(-60, 7, 212), new Vector3(120, 7, 212));

        // Este: monorraíl elevado de carga con un tren, fábrica moderna, anexo y torres de andamio.
        var este = C.Grupo(g, "Este");
        Monorrail(C.Grupo(este, "Monorrail"), 132f, -40f, 230f, 9f);
        FabricaModerna(C.Grupo(este, "Fabrica_Moderna_Este"), new Vector3(158, 0, 175), 90f, 2, 3);
        C.Colocar("Industrial_Zone_Factory_Set/Building_Small_Factory_Entrance", este, -90, new Vector3(150, 0, 15), new Vector3(0.5f, 0, 0.5f), "Anexo_Este", 1.3f);
        foreach (var p in new[] { new Vector3(148, 0, 85), new Vector3(165, 0, -35) })
            for (int i = 0; i < 3; i++)
                Kenney("structure_detailed", este, "Torre_Andamio", p + Vector3.up * 6f * i, 0f, Vector3.one * 6f);
        Kenney("satelliteDish_large", este, "Antena_Este", new Vector3(148, 18, 85), 250f, Vector3.one * 7f);

        // Oeste: nave de hormigón, anexos rojos y hangar.
        var oeste = C.Grupo(g, "Oeste");
        NaveHormigon(C.Grupo(oeste, "Nave_Hormigon_Oeste"), new Vector3(-145, 0, 150), 90f, 2);
        C.Colocar("Industrial_Zone_Factory_Set/Building_Small_Factory_Entrance", oeste, 90, new Vector3(-82, 0, -22), new Vector3(0.5f, 0, 0.5f), "Anexo_Oeste", 1.2f);
        C.Colocar("Industrial_Zone_Factory_Set/Building_Small_Factory_Entrance", oeste, 90, new Vector3(-85, 0, 130), new Vector3(0.5f, 0, 0.5f), "Anexo_Oeste_2", 1.2f);
        Kenney("hangar_largeB", oeste, "Hangar_Oeste", new Vector3(-100, 0, -70), 90f, Vector3.one * 10f);
        Kenney("satelliteDish_large", oeste, "Antena_Oeste", new Vector3(-78, 0, 112), 120f, Vector3.one * 7f);

        // Sur (detrás del inicio): fábrica moderna, hangar redondo y chimeneas.
        var sur = C.Grupo(g, "Sur");
        FabricaModerna(C.Grupo(sur, "Fabrica_Moderna_Sur"), new Vector3(45, 0, -88), 180f, 4, 2);
        Kenney("hangar_roundA", sur, "Hangar_Sur", new Vector3(-30, 0, -92), 180f, Vector3.one * 9f);
        foreach (var p in new[] { new Vector3(95, 0, -80), new Vector3(103, 0, -86) })
            Kenney("chimney_detailed", sur, "Chimenea", p, 0f, new Vector3(9f, 13f, 9f));

        // Todo es decorado lejano: sin colliders (no afecta a la navegación ni a la física).
        foreach (var c in g.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        C.Informe.Add("Complejo industrial: " + g.GetComponentsInChildren<Renderer>(true).Length + " renderers alrededor del mapa.");
    }

    /// <summary>Nave de hormigón del pack: tramos de 25 m de muros laterales con cubierta curva y arcos en los extremos.</summary>
    static void NaveHormigon(Transform g, Vector3 centro, float rotY, int tramos)
    {
        Quaternion rot = Quaternion.Euler(0, rotY, 0);
        const string H = "Industrial_Zone_Hangar_Concrete/";
        float largo = tramos * 25f;
        for (int i = 0; i < tramos; i++)
        {
            Vector3 c = centro + rot * new Vector3(-largo / 2f + 12.5f + 25f * i, 0, 0);
            C.Colocar(H + (i % 2 == 0 ? "Hangar_Concrete_Wall_Windowed" : "Hangar_Concrete_Wall"), g, rotY, c + rot * new Vector3(0, 0, -19f), new Vector3(0.5f, 0, 0.5f));
            C.Colocar(H + (i % 2 == 0 ? "Hangar_Concrete_Wall" : "Hangar_Concrete_Wall_Windowed"), g, rotY, c + rot * new Vector3(0, 0, 19f), new Vector3(0.5f, 0, 0.5f));
            C.Colocar(H + "Hangar_Concrete_Roof_Tile", g, rotY, c + Vector3.up * 5f, new Vector3(0.5f, 0, 0.5f));
        }
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 extremo = centro + rot * new Vector3(s * largo / 2f, 0, 0);
            C.Colocar(H + "Hangar_Concrete_Support_Arc", g, rotY, extremo + Vector3.up * 5f, new Vector3(0.5f, 0, 0.5f));
            foreach (float lado in new[] { -1f, 1f })
                C.Colocar(H + "Hangar_Concrete_Wall", g, rotY + 90f, extremo + rot * new Vector3(0, 0, lado * 9.5f), new Vector3(0.5f, 0, 0.5f));
        }
    }

    /// <summary>
    /// Nave moderna del Factory Set (paneles de 10 x 10 m con remate rojo, ventanas altas y anexo de entrada),
    /// como la de las capturas de referencia. ancho y fondo en módulos de 10 m.
    /// </summary>
    static void FabricaModerna(Transform g, Vector3 centro, float rotY, int ancho, int fondo)
    {
        Quaternion rot = Quaternion.Euler(0, rotY, 0);
        const string F = "Industrial_Zone_Factory_Set/";
        float ax = ancho * 10f, az = fondo * 10f;
        // Cuatro fachadas: los paneles son planos, así que se colocan dos caras espalda con espalda.
        void Fachada(Vector3 origen, Vector3 dir, float giro, int modulos)
        {
            for (int i = 0; i < modulos; i++)
            {
                Vector3 p = origen + dir * (5f + 10f * i);
                foreach (float cara in new[] { 0f, 180f })
                {
                    var panel = C.Colocar(F + "Factory_Wall_Tile", g, rotY + giro + cara, centro + rot * p, new Vector3(0.5f, 0, 0.5f));
                    panel.name = "Panel";
                }
                if (i % 2 == 0)
                    C.Colocar(F + "Building_Small_Factory_Wall_Windows_Tall", g, rotY + giro + 180f,
                              centro + rot * (p + Vector3.up * 6f) + rot * Quaternion.Euler(0, giro, 0) * new Vector3(0, 0, -0.08f), new Vector3(0.5f, 0.5f, 0.5f), "Ventanas");
            }
        }
        Fachada(new Vector3(-ax / 2f, 0, -az / 2f), Vector3.right, 0f, ancho);
        Fachada(new Vector3(-ax / 2f, 0, az / 2f), Vector3.right, 180f, ancho);
        Fachada(new Vector3(-ax / 2f, 0, -az / 2f), Vector3.forward, -90f, fondo);
        Fachada(new Vector3(ax / 2f, 0, -az / 2f), Vector3.forward, 90f, fondo);
        for (int i = 0; i < ancho; i++)
            for (int j = 0; j < fondo; j++)
                foreach (float cara in new[] { 0f, 180f })
                {
                    var techo = C.Colocar(F + "Building_Small_Factory_Ceiling_Tile", g, rotY,
                        centro + rot * new Vector3(-ax / 2f + 5f + 10f * i, 10f, -az / 2f + 5f + 10f * j), new Vector3(0.5f, 0, 0.5f));
                    if (cara > 0f) techo.transform.rotation = Quaternion.Euler(180f, rotY, 0f);
                }
        C.Colocar(F + "Building_Small_Factory_Entrance", g, rotY + 180f, centro + rot * new Vector3(0, 0, -az / 2f - 2.7f), new Vector3(0.5f, 0, 0.5f), "Entrada");
    }

    static void TuberiaElevada(Transform g, Vector3 desde, Vector3 hasta)
    {
        Vector3 dir = hasta - desde; float largo = dir.magnitude; dir /= largo;
        float rot = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        for (float s = 0; s < largo; s += 10f)
        {
            Vector3 p = desde + dir * (s + 5f);
            Kenney("pipe_straight", g, "Tuberia", new Vector3(p.x, desde.y, p.z), rot, new Vector3(4f, 4f, 10f));
            if (((int)(s / 10f)) % 2 == 0)
                Kenney("pipe_supportHigh", g, "Soporte", new Vector3(p.x, 0, p.z), rot, new Vector3(4f, desde.y, 4f));
        }
    }

    static void Monorrail(Transform g, float x, float z0, float z1, float altura)
    {
        for (float z = z0; z < z1; z += 10f)
        {
            Kenney("monorail_trackStraight", g, "Via", new Vector3(x, altura, z + 5f), 0f, new Vector3(6f, 6f, 10f));
            if (((int)((z - z0) / 10f)) % 2 == 0)
                Kenney("monorail_trackSupport", g, "Pilar", new Vector3(x, 0, z + 5f), 0f, new Vector3(6f, altura / 0.5f, 6f));
        }
        for (int i = 0; i < 4; i++)
            Kenney("monorail_trainCargo", g, "Vagon", new Vector3(x, altura + 0.75f, 60f + 6.3f * i), 0f, Vector3.one * 6f);
    }
}
