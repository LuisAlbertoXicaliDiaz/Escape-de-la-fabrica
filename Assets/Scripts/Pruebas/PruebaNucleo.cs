using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Prueba automática del nivel 2 (Nivel_Nucleo, 8 sectores) en Play Mode con teclado simulado: orden libre de
/// objetivos, compuertas, atajos, alturas, IA (avisos, disparo de la élite, ataques en toda la ruta), jefe y salida.
/// Solo se activa con el argumento -pruebaNucleo (ver EjecutarPruebas.PruebaNucleo).
/// </summary>
public class PruebaNucleo : MonoBehaviour
{
    static int fallos, oks, errores;
    static bool iniciado;
    Keyboard kb;
    PlayerController p;
    PlayerHealth salud;
    ObjectiveManager om;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if (iniciado || Array.IndexOf(Environment.GetCommandLineArgs(), "-pruebaNucleo") < 0) return;
        iniciado = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Application.logMessageReceived += (msg, pila, tipo) =>
        {
            if ((tipo == LogType.Exception || tipo == LogType.Error) && !msg.StartsWith("[PRUEBA]")) { errores++; Debug.Log("[PRUEBA] ERROR CAPTURADO: " + msg); }
        };
        var go = new GameObject("PruebaNucleo");
        DontDestroyOnLoad(go);
        go.AddComponent<PruebaNucleo>();
    }

    static void Check(bool c, string m) { if (c) { oks++; Debug.Log("[PRUEBA] OK   " + m); } else { fallos++; Debug.LogError("[PRUEBA] FAIL " + m); } }
    void Teclas(params Key[] k) => InputSystem.QueueStateEvent(kb, new KeyboardState(k));
    IEnumerator Mantener(float s, params Key[] k) { Teclas(k); yield return new WaitForSeconds(s); Teclas(); yield return null; yield return null; }
    IEnumerator Pulsar(Key k) { Teclas(k); yield return null; yield return null; Teclas(); yield return null; yield return null; }
    IEnumerator Esperar(float s) { yield return new WaitForSeconds(s); }

    void Tp(Vector3 pos)
    {
        var cc = p.GetComponent<CharacterController>();
        cc.enabled = false; p.transform.position = pos; cc.enabled = true;
        typeof(PlayerController).GetField("velocidadVertical", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p, 0f);
        Physics.SyncTransforms();
    }

    static T Por<T>(string nombre) where T : Component
    {
        foreach (var c in FindObjectsByType<T>(FindObjectsSortMode.None)) if (c.name == nombre) return c;
        return null;
    }

    IEnumerator Start()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>();
        yield return new WaitForSeconds(1.5f);
        p = FindAnyObjectByType<PlayerController>();
        salud = p.GetComponent<PlayerHealth>();
        om = FindAnyObjectByType<ObjectiveManager>();
        var hud = FindAnyObjectByType<GameplayHUD>();
        var cc = p.GetComponent<CharacterController>();

        // ---------------- Inicio
        Check(cc.isGrounded && p.transform.position.z < 8f, "R-01 aparece apoyado en el patio de entrada: " + p.transform.position);
        Check(hud.ObjetivoMostrado.Contains("generadores"), "HUD muestra el primer objetivo: " + hud.ObjetivoMostrado);
        Check(FindAnyObjectByType<MenuPausa>() != null && FindAnyObjectByType<ReproductorMusica>() != null, "Hay menú de pausa y música");
        var enemigos = FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None);
        var torretas = FindObjectsByType<TorretaElectrica>(FindObjectsSortMode.None);
        var jefe = FindAnyObjectByType<GuardianJefe>();
        Check(enemigos.Length == 7 && torretas.Length == 2 && jefe != null,
              "Nivel 2: 3 drones, 2 centinelas, pesado, élite, 2 torretas y GUARDIAN-01 (" + enemigos.Length + "/" + torretas.Length + ")");
        int enNav = 0; foreach (var e in enemigos) if (e.GetComponent<NavMeshAgent>().isOnNavMesh) enNav++;
        Check(enNav == enemigos.Length && jefe.GetComponent<NavMeshAgent>().isOnNavMesh, "Enemigos y jefe sobre el NavMesh");
        Check(jefe.EstadoActual == GuardianJefe.Estado.Dormido, "GUARDIAN-01 empieza dormido");
        var pesado = Por<EnemigoPatrulla>("Pesado_Ensamblaje");
        var elite = Por<EnemigoPatrulla>("Elite_Ensamblaje");
        Check(pesado != null && elite != null && pesado.GetComponent<CapsuleCollider>().radius > 1f, "Hay un enemigo pesado y uno élite en la planta de ensamblaje");
        // Los ocho sectores tienen suelo navegable.
        int sectores = 0;
        foreach (var c in new[] { new Vector3(0, 0, 20), new Vector3(0, 0, 90), new Vector3(-75, 0, 40), new Vector3(75, 0, 30),
                                  new Vector3(-75, 0, 90), new Vector3(75, 0, 140), new Vector3(-20, 0, 175), new Vector3(0, 0, 205) })
            if (NavMesh.SamplePosition(c, out _, 2.5f, NavMesh.AllAreas)) sectores++;
        Check(sectores == 8, "Los 8 sectores tienen suelo navegable (" + sectores + "/8)");
        foreach (var e in enemigos) e.enabled = false;
        foreach (var t in torretas) t.enabled = false;

        // ---------------- Orden libre: primero el almacén (tarjeta), luego el sector eléctrico
        var puertaProd = Por<CompuertaDeslizante>("Compuerta_Produccion");
        var puertaSeg = Por<CompuertaDeslizante>("Compuerta_Seguridad");
        yield return Abrir(new Vector3(0, 1.1f, 57f));
        Check(!puertaProd.Abierta, "Sin energía la nave de producción sigue cerrada");
        yield return Abrir(new Vector3(-70, 1.1f, 57f));
        Check(!puertaSeg.Abierta, "Sin tarjeta el sector de seguridad sigue cerrado");
        Tp(new Vector3(-42, 1.1f, 25)); yield return Mantener(1.2f, Key.A);
        Check(p.transform.position.x < -46f, "Del patio se pasa al almacén por el oeste (x=" + p.transform.position.x.ToString("F1") + ")");
        Tp(new Vector3(-89.5f, 3.2f, 51.5f)); yield return Esperar(0.4f);
        Check(p.transform.position.y > 2.8f, "La plataforma de la tarjeta sostiene a R-01 (y=" + p.transform.position.y.ToString("F2") + ")");
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(om.EstaCompletado("tarjeta"), "La tarjeta se recoge en la plataforma del almacén");
        yield return Abrir(new Vector3(-70, 1.1f, 57f));
        Check(puertaSeg.Abierta, "Con la tarjeta se abre el sector de seguridad");

        Tp(new Vector3(42, 1.1f, 25)); yield return Mantener(1.2f, Key.D);
        Check(p.transform.position.x > 46f, "Del patio se pasa al sector eléctrico por el este (x=" + p.transform.position.x.ToString("F1") + ")");
        foreach (var n in FindObjectsByType<NodoEnergia>(FindObjectsSortMode.None))
        {
            if (n.name.StartsWith("Grua")) continue;
            Vector3 c = n.transform.position;
            Tp(new Vector3(c.x - 3f, 1.1f, c.z)); yield return Esperar(1.1f);
            yield return Pulsar(Key.E); yield return Esperar(0.4f);
        }
        Check(om.EstaCompletado("energia"), "Los 3 generadores restauran la energía (" + om.Progreso("energia") + "/3)");
        yield return Abrir(new Vector3(0, 1.1f, 57f));
        Check(puertaProd.Abierta, "Con energía se abre la nave de producción");

        // ---------------- B. Producción
        Tp(new Vector3(-39.5f, 3.2f, 110f)); yield return Esperar(0.3f);
        Check(p.transform.position.y > 2.8f, "La pasarela de producción sostiene a R-01 (y=" + p.transform.position.y.ToString("F2") + ")");
        var puertaEns = Por<CompuertaDeslizante>("Compuerta_Ensamblaje");
        yield return Abrir(new Vector3(42f, 1.1f, 95f));
        Check(!puertaEns.Abierta, "Sin arrancar la línea la planta de ensamblaje sigue cerrada");
        Tp(new Vector3(0, 1.1f, 98f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(0.4f);
        Check(om.EstaCompletado("linea"), "La consola arranca la línea de producción");
        yield return Abrir(new Vector3(42f, 1.1f, 95f));
        Check(puertaEns.Abierta, "Con la línea en marcha se abre la planta de ensamblaje");

        // ---------------- E. Seguridad y atajo
        var puertaNucleo = Por<CompuertaDeslizante>("Compuerta_Nucleo");
        yield return Abrir(new Vector3(0, 1.1f, 127f));
        Check(!puertaNucleo.Abierta, "Sin desbloquear la seguridad el núcleo sigue cerrado");
        var atajo = Por<CompuertaDeslizante>("Atajo_Seguridad_Produccion");
        yield return Abrir(new Vector3(-42f, 1.1f, 95f));
        Check(!atajo.Abierta, "El atajo no se abre desde producción");
        Tp(new Vector3(-98, 1.1f, 126f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(0.4f);
        bool apagadas = true; foreach (var t in torretas) apagadas &= t.EstadoActual == TorretaElectrica.Estado.Apagada;
        Check(om.EstaCompletado("seguridad") && apagadas, "El panel de seguridad desbloquea el núcleo y apaga las torretas del sector");
        yield return Abrir(new Vector3(-49f, 1.1f, 95f));
        Check(atajo.Abierta, "El atajo se abre desde el sector de seguridad");
        yield return Abrir(new Vector3(0, 1.1f, 127f));
        Check(puertaNucleo.Abierta, "Con la seguridad desbloqueada se abre el núcleo desde producción");

        // ---------------- F. Grúa opcional (varias alturas)
        var puertaGrua = Por<CompuertaDeslizante>("Compuerta_Grua_Nucleo");
        yield return Abrir(new Vector3(49f, 1.1f, 165f));
        Check(!puertaGrua.Abierta, "El atajo de la grúa empieza cerrado");
        Tp(new Vector3(85, 5.2f, 176f)); yield return Esperar(0.4f);
        Check(p.transform.position.y > 4.8f, "La plataforma alta (4 m) sostiene a R-01 (y=" + p.transform.position.y.ToString("F2") + ")");
        foreach (var n in FindObjectsByType<NodoEnergia>(FindObjectsSortMode.None))
        {
            if (!n.name.StartsWith("Grua")) continue;
            Vector3 c = n.transform.position;
            Tp(new Vector3(c.x, c.y + 1.2f, c.z - 3f)); yield return Esperar(1.1f);
            yield return Pulsar(Key.E); yield return Esperar(0.4f);
        }
        Check(om.EstaCompletado("grua"), "Los dos nodos reactivan la grúa (" + om.Progreso("grua") + "/2)");
        yield return Abrir(new Vector3(49f, 1.1f, 165f));
        Check(puertaGrua.Abierta, "La grúa abre el atajo de ensamblaje al núcleo");

        // ---------------- IA: avisos, disparo de la élite y ataques en toda la ruta
        yield return Avisos();
        yield return DisparoElite(elite);
        yield return AtaqueEnTodaLaRuta();

        // ---------------- G. GUARDIAN-01
        var salidaFinal = FindAnyObjectByType<SalidaFinal>();
        Tp(new Vector3(0, 1.1f, 214f)); yield return Esperar(0.6f);
        Check(salidaFinal.EstadoActual == SalidaFinal.Estado.Cerrada, "El portón de salida no se abre sin apagar el reactor");
        Tp(new Vector3(0, 1.1f, 133.5f)); yield return Esperar(0.4f);
        Check(Por<Checkpoint>("PuntoControl_Camara").Activado, "Punto de control a la entrada del núcleo");
        yield return Mantener(1.2f, Key.W);
        Check(jefe.EstadoActual != GuardianJefe.Estado.Dormido, "Al entrar en el núcleo GUARDIAN-01 despierta (" + jefe.EstadoActual + ")");
        Check(FindAnyObjectByType<ReproductorMusica>().PistaActual == MusicaProcedural.Pista.Alarma, "Suena la música de combate");

        // Escudo: el pulso no le hace daño si no está expuesto.
        float t0 = Time.time;
        while (Time.time - t0 < 15f && (Plano(jefe.transform.position - p.transform.position) > 6f || jefe.EstadoActual != GuardianJefe.Estado.Persecucion)) yield return null;
        int vidaJefe = jefe.Vida;
        yield return Pulsar(Key.E); yield return Esperar(0.3f);
        Check(jefe.Vida == vidaJefe, "El escudo absorbe el pulso fuera de la exposición (vida " + jefe.Vida + ")");

        // Reinicio: si R-01 cae, el jefe vuelve a dormir con la vida completa.
        while (salud.Vida > 0) { salud.RecibirDanio(1, p.transform.position); yield return Esperar(1.3f); }
        yield return Esperar(2.6f);
        Check(jefe.EstadoActual == GuardianJefe.Estado.Dormido && jefe.Vida == jefe.VidaMaxima && Plano(p.transform.position - new Vector3(0, 0, 133.5f)) < 1f,
              "Tras caer, R-01 reaparece a la entrada y el jefe se reinicia dormido");
        yield return Mantener(1.2f, Key.W);
        Check(jefe.EstadoActual != GuardianJefe.Estado.Dormido, "Volver a entrar lo despierta de nuevo");

        // Combate: esquivar cada golpe y castigar la exposición con el pulso.
        bool esquivo = true, vioFase2 = false, avisoLargo = true;
        int golpes = 0;
        t0 = Time.time;
        while (jefe.EstadoActual != GuardianJefe.Estado.Derrotado && Time.time - t0 < 120f)
        {
            salud.Curar(5);
            // Acercarse para provocar el golpe.
            if (jefe.EstadoActual == GuardianJefe.Estado.Persecucion && Plano(jefe.transform.position - p.transform.position) > 3.5f)
            {
                Vector3 junto = jefe.transform.position + Direccion(p.transform.position - jefe.transform.position) * 3f;
                Tp(Arena(junto));
            }
            if (jefe.EstadoActual == GuardianJefe.Estado.Preparacion)
            {
                float inicio = Time.time;
                foreach (var r in FindObjectsByType<ProyectilEnergia>(FindObjectsSortMode.None)) Destroy(r.gameObject);
                salud.Curar(5);
                // Esquivar: salir del anillo hacia un lado libre (sin pared ni reactor que devuelva a R-01 dentro).
                Tp(Esquiva(jefe.transform.position, p.transform.position));
                yield return null;
                int vidaAntes = salud.Vida;
                while (jefe.EstadoActual == GuardianJefe.Estado.Preparacion) yield return null;
                avisoLargo &= Time.time - inicio > 0.6f;
                golpes++;
                esquivo &= salud.Vida == vidaAntes;
                // Castigar: pulso a corta distancia durante la exposición.
                if (jefe.EstadoActual == GuardianJefe.Estado.Expuesto)
                {
                    Tp(Arena(jefe.transform.position + Direccion(p.transform.position - jefe.transform.position) * 4f));
                    yield return Esperar(1.05f); // recarga del pulso
                    if (jefe.EstadoActual == GuardianJefe.Estado.Expuesto) yield return Pulsar(Key.E);
                }
                vioFase2 |= jefe.EnFase2;
            }
            yield return null;
        }
        Check(golpes > 0 && avisoLargo, "Cada golpe se anuncia con el anillo de aviso (" + golpes + " golpes)");
        Check(esquivo, "Saliendo del anillo se esquiva el golpe en área");
        Check(vioFase2 && jefe.Rafagas > 0, "En la fase 2 lanza ráfagas de proyectiles (" + jefe.Rafagas + ")");
        Check(jefe.EstadoActual == GuardianJefe.Estado.Derrotado && om.EstaCompletado("guardian"), "El pulso en la exposición derrota a GUARDIAN-01");

        // ---------------- Consola del reactor y salida
        foreach (var r in FindObjectsByType<ProyectilEnergia>(FindObjectsSortMode.None)) Destroy(r.gameObject);
        Tp(new Vector3(0, 1.1f, 151.5f)); yield return Esperar(0.4f);
        yield return Pulsar(Key.F); yield return Esperar(0.5f);
        Check(om.EstaCompletado("reactor"), "La consola apaga el reactor tras derrotar al jefe");
        Tp(new Vector3(0, 1.1f, 214f)); yield return Esperar(0.3f);
        t0 = Time.time;
        while (Time.time - t0 < 10f && salidaFinal.EstadoActual != SalidaFinal.Estado.Abierta) yield return null;
        Check(salidaFinal.EstadoActual == SalidaFinal.Estado.Abierta, "Con el reactor apagado el portón de escape se abre (" + salidaFinal.EstadoActual + ")");
        int victorias = 0;
        Action<GameObject> contar = _ => victorias++;
        ExitTrigger.NivelCompletado += contar;
        Tp(new Vector3(0, 1.1f, 217f)); yield return Esperar(0.2f);
        yield return Mantener(2.5f, Key.W);
        ExitTrigger.NivelCompletado -= contar;
        Check(victorias == 1 && om.EstaCompletado("escapar"), "Cruzar el portón de escape da la victoria final");
        var victoria = FindAnyObjectByType<VictoryScreen>();
        Check(victoria != null && victoria.Mostrada && !victoria.HaySiguiente, "Pantalla de victoria final (sin siguiente nivel)");

        Check(errores == 0, "Sin errores ni excepciones en la consola durante la prueba (" + errores + ")");
        Debug.Log("[PRUEBA] RESULTADO ok=" + oks + " fallos=" + fallos);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(fallos == 0 ? 0 : 3);
#endif
    }

    IEnumerator Abrir(Vector3 desde)
    {
        Tp(desde); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(1.6f);
    }

    static readonly MethodInfo cambiarEstado = typeof(EnemigoPatrulla).GetMethod("CambiarEstado", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly MethodInfo volverAlInicio = typeof(EnemigoPatrulla).GetMethod("VolverAlInicio", BindingFlags.NonPublic | BindingFlags.Instance);

    /// <summary>Un dron que detecta a R-01 avisa a los enemigos cercanos (investigan) y no a los lejanos.</summary>
    IEnumerator Avisos()
    {
        var d1 = Por<EnemigoPatrulla>("Dron_Produccion_1");
        var d2 = Por<EnemigoPatrulla>("Dron_Produccion_2");
        var lejos = Por<EnemigoPatrulla>("Centinela_Electrico");
        Tp(new Vector3(-4, 1.1f, 104f));
        d1.GetComponent<NavMeshAgent>().Warp(new Vector3(-6, 0, 100));
        d2.GetComponent<NavMeshAgent>().Warp(new Vector3(6, 0, 110));
        int a2 = d2.AvisosRecibidos, aLejos = lejos.AvisosRecibidos;
        // En el mismo fotograma: el dron cercano aún no ha podido ver a R-01 por sí mismo.
        d2.enabled = true; lejos.enabled = true; d1.enabled = true;
        cambiarEstado.Invoke(d1, new object[] { EnemigoPatrulla.Estado.Alerta });
        Check(d2.AvisosRecibidos == a2 + 1 && d2.EstadoActual == EnemigoPatrulla.Estado.Investigacion,
              "El dron que detecta a R-01 avisa al cercano, que va a investigar (" + d2.EstadoActual + ")");
        Check(lejos.AvisosRecibidos == aLejos, "Los enemigos lejanos no reciben el aviso");
        foreach (var e in new[] { d1, d2, lejos }) { volverAlInicio.Invoke(e, null); e.enabled = false; }
        Check(d1.GetComponent<NavMeshAgent>().avoidancePriority != d2.GetComponent<NavMeshAgent>().avoidancePriority,
              "Cada enemigo tiene su prioridad de evitación (no se atascan juntos)");
        yield return null;
    }

    /// <summary>La élite anuncia el disparo, lo cancela si R-01 rompe la línea de visión y lo lanza si la mantiene.</summary>
    IEnumerator DisparoElite(EnemigoPatrulla elite)
    {
        elite.GetComponent<NavMeshAgent>().Warp(new Vector3(56, 0, 140));
        elite.transform.rotation = Quaternion.LookRotation(Vector3.forward);
        salud.Curar(5);
        Tp(new Vector3(56, 1.1f, 149f));
        int cancelados = elite.DisparosCancelados, lanzados = elite.DisparosLanzados;
        elite.enabled = true;
        float t0 = Time.time;
        while (Time.time - t0 < 8f && elite.EstadoActual != EnemigoPatrulla.Estado.Disparo) { salud.Curar(5); yield return null; }
        Check(elite.EstadoActual == EnemigoPatrulla.Estado.Disparo, "La élite prepara un disparo anunciado a media distancia (" + elite.EstadoActual + ")");
        Tp(new Vector3(40, 1.1f, 145f)); // al otro lado del muro del núcleo
        yield return Esperar(0.6f);
        Check(elite.DisparosCancelados > cancelados && elite.DisparosLanzados == lanzados, "Sin línea de visión la élite cancela el disparo");
        Tp(new Vector3(56, 1.1f, 149f));
        t0 = Time.time;
        while (Time.time - t0 < 10f && elite.DisparosLanzados == lanzados) { salud.Curar(5); yield return null; }
        Check(elite.DisparosLanzados > lanzados, "Con línea de visión la élite dispara (" + elite.DisparosLanzados + ")");
        volverAlInicio.Invoke(elite, null);
        elite.enabled = false;
        foreach (var r in FindObjectsByType<ProyectilEnergia>(FindObjectsSortMode.None)) Destroy(r.gameObject);
        salud.Curar(5);
        yield return null;
    }

    /// <summary>Cada enemigo con patrulla ataca a R-01 en el punto más lejano de su ruta (llegando por ella).</summary>
    IEnumerator AtaqueEnTodaLaRuta()
    {
        var campoPuntos = typeof(EnemigoPatrulla).GetField("puntosPatrulla", BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var e in FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None))
        {
            var puntos = (Transform[])campoPuntos.GetValue(e);
            if (puntos == null || puntos.Length < 2) { Check(false, e.name + " no tiene ruta de patrulla"); continue; }
            Vector3 inicio = e.transform.position;
            int lejano = 0;
            for (int i = 1; i < puntos.Length; i++)
                if ((puntos[i].position - inicio).sqrMagnitude > (puntos[lejano].position - inicio).sqrMagnitude) lejano = i;
            int anterior = (lejano + puntos.Length - 1) % puntos.Length;
            Vector3 objetivo = puntos[lejano].position;
            var camino = new NavMeshPath();
            NavMesh.CalculatePath(puntos[anterior].position, objetivo, NavMesh.AllAreas, camino);
            Check(camino.status == NavMeshPathStatus.PathComplete, e.name + ": su ruta llega al punto más lejano (" + camino.status + ")");
            Vector3 salida = objetivo;
            float restante = 6f;
            for (int i = camino.corners.Length - 1; i > 0 && restante > 0f; i--)
            {
                Vector3 tramo = camino.corners[i - 1] - camino.corners[i];
                float l = tramo.magnitude;
                salida = camino.corners[i] + tramo / Mathf.Max(l, 0.001f) * Mathf.Min(l, restante);
                restante -= l;
            }
            Vector3 hacia = objetivo - salida; hacia.y = 0f;
            if (hacia.sqrMagnitude < 0.01f) hacia = Vector3.forward;
            salud.Curar(5);
            Tp(new Vector3(objetivo.x, objetivo.y + 1.1f, objetivo.z));
            e.GetComponent<NavMeshAgent>().Warp(salida);
            e.transform.rotation = Quaternion.LookRotation(hacia.normalized);
            int ataques0 = e.AtaquesLanzados + e.DisparosLanzados;
            e.enabled = true;
            float t0 = Time.time;
            while (Time.time - t0 < 9f && e.AtaquesLanzados + e.DisparosLanzados == ataques0) { salud.Curar(5); yield return null; }
            Check(e.AtaquesLanzados + e.DisparosLanzados > ataques0, e.name + " ataca a R-01 en el punto más lejano de su ruta (estado " + e.EstadoActual
                  + ", R-01 en " + p.transform.position.ToString("F1") + ", enemigo en " + e.transform.position.ToString("F1") + ")");
            volverAlInicio.Invoke(e, null);
            e.enabled = false;
            yield return null;
        }
        foreach (var r in FindObjectsByType<ProyectilEnergia>(FindObjectsSortMode.None)) Destroy(r.gameObject);
        salud.Curar(5);
    }

    static float Plano(Vector3 v) { v.y = 0f; return v.magnitude; }

    static Vector3 Esquiva(Vector3 jefe, Vector3 jugador)
    {
        Vector3 primera = Direccion(jugador - jefe);
        for (int i = 0; i < 8; i++)
        {
            Vector3 punto = Arena(jefe + Quaternion.Euler(0, 45f * i, 0) * primera * 8f);
            if (Plano(punto - jefe) >= 6.5f) return punto;
        }
        return Arena(jefe + primera * 8f);
    }
    static Vector3 Direccion(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.01f ? v.normalized : Vector3.back; }

    /// <summary>Punto dentro de la cámara del núcleo, lejos del reactor central, a altura de R-01.</summary>
    static Vector3 Arena(Vector3 q)
    {
        q.x = Mathf.Clamp(q.x, -28f, 28f);
        q.z = Mathf.Clamp(q.z, 136f, 186f);
        Vector3 r = q - new Vector3(0, 0, 160); r.y = 0f;
        if (r.magnitude < 7f) q = new Vector3(0, 0, 160) + (r.sqrMagnitude > 0.01f ? r.normalized : Vector3.back) * 7f;
        q.y = 1.1f;
        return q;
    }
}
