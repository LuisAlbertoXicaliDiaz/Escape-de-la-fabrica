using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

/// <summary>
/// Prueba automática de Nivel_FabricaAmpliada en Play Mode, con física real y un teclado simulado.
/// Solo se activa si Unity se lanza con el argumento -pruebaFabrica (ver Assets/Editor/Pruebas).
/// En una partida normal no hace nada.
/// </summary>
public class PruebaFabricaAmpliada : MonoBehaviour
{
    static int fallos, oks, errores;
    static bool iniciado;
    Keyboard kb;
    PlayerController p;
    PlayerHealth salud;
    ObjectiveManager om;
    GameplayHUD hud;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if (iniciado || Array.IndexOf(Environment.GetCommandLineArgs(), "-pruebaFabrica") < 0) return;
        iniciado = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Application.logMessageReceived += (msg, pila, tipo) =>
        {
            if ((tipo == LogType.Exception || tipo == LogType.Error) && !msg.StartsWith("[PRUEBA]")) { errores++; Debug.Log("[PRUEBA] ERROR CAPTURADO: " + msg); }
        };
        var go = new GameObject("PruebaFabricaAmpliada");
        DontDestroyOnLoad(go);
        go.AddComponent<PruebaFabricaAmpliada>();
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

    void Referencias()
    {
        p = FindAnyObjectByType<PlayerController>();
        salud = p.GetComponent<PlayerHealth>();
        om = FindAnyObjectByType<ObjectiveManager>();
        hud = FindAnyObjectByType<GameplayHUD>();
    }

    static T Por<T>(string nombre) where T : Component
    {
        foreach (var c in FindObjectsByType<T>(FindObjectsSortMode.None)) if (c.name == nombre) return c;
        return null;
    }

    static void SetEnemigosActivos(bool activos)
    {
        foreach (var e in FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None)) e.enabled = activos;
    }

    IEnumerator EsperarFase(PeligroCiclico peligro, PeligroCiclico.Fase fase, float max = 10f)
    {
        float t0 = Time.time;
        while (peligro.FaseActual != fase && Time.time - t0 < max) yield return null;
    }

    IEnumerator Start()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>();
        yield return new WaitForSeconds(1.5f);
        Referencias();
        var cc = p.GetComponent<CharacterController>();
        Vector3 spawn = p.transform.position;

        // ---------------- Jugador y objetivo inicial
        Check(cc.isGrounded && spawn.y > 0.9f && spawn.y < 1.2f, "R-01 aparece apoyado: " + spawn);
        Check(hud.ObjetivoMostrado.Contains("Explora"), "HUD muestra el primer objetivo: " + hud.ObjetivoMostrado);
        Check(salud.Vida == 5, "Vida inicial 5");
        int canvasIniciales = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length;
        Check(GameObject.Find("HUD_Juego") != null, "El HUD de juego existe (" + canvasIniciales + " canvas en escena)");
        ComprobarModelosEnemigos();
        ComprobarObjetosClave();
        SetEnemigosActivos(false);

        // ---------------- Aspecto de R-01: estilos y visor
        var apariencia = p.GetComponentInChildren<AparienciaRobot>();
        Check(apariencia != null && apariencia.Cantidad == 9 && apariencia.EstiloActual >= 0, "R-01 tiene 9 estilos y aplica el elegido");
        var visor = Array.Find(p.GetComponentsInChildren<Renderer>(), x => x.name == "eyeDome1");
        Check(visor != null && visor.sharedMaterial.GetColor("_BaseColor").a < 0.6f, "El visor es de cristal (ya no tapa los ojos)");
        var ojo = Array.Find(p.GetComponentsInChildren<Renderer>(), x => x.name == "l_eye");
        Check(ojo != null && ojo.sharedMaterial.IsKeywordEnabled("_EMISSION"), "Los ojos de R-01 brillan");

        // ---------------- Música y menú de pausa
        var musica = FindAnyObjectByType<ReproductorMusica>();
        Check(musica != null && musica.FuenteActiva.isPlaying && musica.PistaActual == MusicaProcedural.Pista.Exploracion,
              "Suena la música de exploración");
        Check(RenderSettings.skybox != null && RenderSettings.skybox.shader.name == "Skybox/Panoramic", "El nivel usa el cielo panorámico");
        Check(FindAnyObjectByType<MenuPausa>() != null, "El nivel tiene menú de pausa");
        var camara = FindAnyObjectByType<CameraFollow>();
        var pulsoJugador = p.GetComponent<ElectricPulse>();
        yield return Pulsar(Key.Escape);
        Check(MenuPausa.EnPausa && Time.timeScale == 0f && AudioListener.pause, "Esc pausa el juego (tiempo detenido y efectos en silencio)");
        Check(!p.enabled && !pulsoJugador.enabled && !camara.enabled && Cursor.lockState == CursorLockMode.None,
              "En pausa se desactivan el control de R-01 y la cámara, y se libera el cursor");
        Check(GameObject.Find("MenuPausa_UI") != null, "La interfaz de pausa es visible");
        Vector3 antesPausa = p.transform.position;
        Teclas(Key.W); yield return new WaitForSecondsRealtime(0.5f); Teclas(); yield return null;
        Check((p.transform.position - antesPausa).magnitude < 0.01f, "En pausa R-01 no se mueve");
        Check(musica.FuenteActiva.isPlaying && !musica.FuenteActiva.mute, "La música sigue sonando en pausa");
        yield return Pulsar(Key.P);
        Check(!MenuPausa.EnPausa && Time.timeScale == 1f && !AudioListener.pause && p.enabled && pulsoJugador.enabled && camara.enabled,
              "P reanuda el juego y devuelve el control");
        Check(GameObject.Find("MenuPausa_UI") == null, "La interfaz de pausa se oculta al continuar");

        Tp(new Vector3(-8.5f, 1.1f, 8.5f)); yield return Esperar(0.3f);
        Check(hud.IndicacionMostrada.Contains("Leer registro"), "Indicación contextual junto al registro: '" + hud.IndicacionMostrada + "'");
        Tp(spawn); yield return Esperar(0.3f);
        Check(hud.IndicacionMostrada == "", "La indicación se oculta al alejarse");
        yield return Mantener(3.6f, Key.W);
        Check(om.EstaCompletado("explorar"), "Entrar en producción completa 'explorar' (z=" + p.transform.position.z.ToString("F1") + ")");

        // ---------------- Sprint con Shift y animación de bola
        var animator = p.GetComponentInChildren<Animator>();
        var animRobot = p.GetComponent<AnimacionRobot>();
        Check(animRobot != null && animator != null, "El jugador tiene AnimacionRobot y Animator");
        var demo = p.GetComponentInChildren<RobotFreeAnim>(true);
        Check(demo == null || !demo.enabled, "El script de demostración RobotFreeAnim está desactivado");
        // Pasillo despejado: el lado este del almacén (x -19.5, de z 22 a z 58).
        Tp(new Vector3(-19.5f, 1.1f, 22)); yield return Esperar(0.5f);
        Teclas(Key.W); yield return Esperar(0.6f); // primero andando, como en el juego
        Vector3 a0 = p.transform.position;
        Teclas(Key.W, Key.LeftShift);
        float t0s = Time.time, tBola = -1f, vAntesBola = 0f;
        Vector3 prev = p.transform.position;
        while (Time.time - t0s < 3f)
        {
            yield return null;
            float v = (p.transform.position - prev).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            prev = p.transform.position;
            if (tBola < 0f && animRobot.EnBola) tBola = Time.time - t0s;
            if (tBola < 0f) vAntesBola = Mathf.Max(vAntesBola, v);
        }
        Vector3 ultimo = p.transform.position;
        yield return Esperar(0.5f);
        float vFinal = (p.transform.position - ultimo).magnitude / 0.5f;
        Debug.Log("[PRUEBA] Sprint: el modelo se cierra en bola a los " + tBola.ToString("F2") + " s; velocidad antes " + vAntesBola.ToString("F1") + ", rodando " + vFinal.ToString("F1"));
        Check(tBola > 0f, "Con Shift el modelo llega a la animación de bola (" + tBola.ToString("F2") + " s)");
        Check(vAntesBola < 5.6f, "No acelera antes de cerrarse en bola (máx " + vAntesBola.ToString("F1") + " m/s)");
        Check(vFinal > 7.3f, "Rodando alcanza la velocidad de sprint (" + vFinal.ToString("F1") + " m/s)");
        Teclas(); yield return Esperar(0.6f);
        Check(!animator.GetBool("Roll_Anim") && !animRobot.EnBola, "Al soltar Shift deja de rodar");
        Check(Vector3.Distance(animator.transform.position, p.transform.position + Vector3.down) < 0.3f, "El modelo sigue pegado al jugador (sin deriva por root motion)");

        // ---------------- Puerta del laboratorio sin tarjeta
        var puertaLab = Por<CompuertaDeslizante>("Compuerta_Laboratorio");
        Tp(new Vector3(12.5f, 1.1f, 55)); yield return Esperar(0.3f);
        Check(hud.IndicacionMostrada.Contains("tarjeta"), "La compuerta del laboratorio pide la tarjeta: '" + hud.IndicacionMostrada + "'");
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(!puertaLab.Abierta, "Sin tarjeta, la compuerta del laboratorio no se abre");

        // ---------------- Interruptor sin energía
        var interruptor = FindAnyObjectByType<PulseSwitch>();
        var puertaSeg = FindAnyObjectByType<PulseDoor>();
        Tp(new Vector3(-11, 1.1f, 58)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(0.5f);
        Check(!interruptor.EstaActivado, "Sin los tres nodos, el interruptor de seguridad no responde");
        yield return Esperar(1f);

        // ---------------- Almacén: entrada y dron
        Tp(new Vector3(-11.5f, 1.1f, 35)); yield return Esperar(0.3f);
        Check(Por<Checkpoint>("PuntoControl_Produccion").Activado, "Punto de control junto al almacén activado");
        yield return Mantener(2.5f, Key.A);
        Check(p.transform.position.x < -17f, "Se entra al almacén por el hueco del muro oeste: x=" + p.transform.position.x.ToString("F1"));

        var dron = Por<EnemigoPatrulla>("Dron_Almacen");
        var agente = dron.GetComponent<NavMeshAgent>();
        var vision = dron.GetComponent<VisionEnemigo>();
        Check(agente.isOnNavMesh, "El dron del almacén está sobre el NavMesh");
        // Visión bloqueada por una estantería y visión libre.
        Tp(new Vector3(-41, 1.1f, 31));
        agente.Warp(new Vector3(-31, 0, 31)); dron.transform.rotation = Quaternion.LookRotation(Vector3.left);
        yield return null; Physics.SyncTransforms();
        Check(!vision.PuedeVer(p.transform), "El dron NO ve a R-01 a través de un contenedor");
        Tp(new Vector3(-31, 1.1f, 23));
        agente.Warp(new Vector3(-31, 0, 33.5f)); dron.transform.rotation = Quaternion.LookRotation(Vector3.back);
        yield return null; Physics.SyncTransforms();
        Check(vision.PuedeVer(p.transform), "El dron SÍ ve a R-01 con línea de visión libre");
        Tp(new Vector3(-31, 1.1f, 23));
        agente.Warp(new Vector3(-21, 0, 23)); dron.transform.rotation = Quaternion.LookRotation(Vector3.right);
        yield return null; Physics.SyncTransforms();
        Check(!vision.PuedeVer(p.transform), "El dron NO ve a R-01 a su espalda");

        // Patrulla -> alerta -> persecución -> daño controlado.
        dron.enabled = true;
        Tp(new Vector3(-20, 1.1f, 38));
        agente.Warp(new Vector3(-20, 0, 46)); dron.transform.rotation = Quaternion.LookRotation(Vector3.back);
        int vida0 = salud.Vida;
        float t0 = Time.time; bool vioAlerta = false, vioPersecucion = false, vioPreparacion = false;
        float inicioPreparacion = -1f, golpeEn = -1f;
        while (Time.time - t0 < 6f && salud.Vida == vida0)
        {
            vioAlerta |= dron.EstadoActual == EnemigoPatrulla.Estado.Alerta;
            vioPersecucion |= dron.EstadoActual == EnemigoPatrulla.Estado.Persecucion;
            if (dron.EstadoActual == EnemigoPatrulla.Estado.Ataque && !vioPreparacion) { vioPreparacion = true; inicioPreparacion = Time.time; }
            yield return null;
        }
        golpeEn = Time.time;
        Check(vioAlerta && vioPersecucion, "El dron pasa por alerta y persecución al ver a R-01");
        Check(salud.Vida == vida0 - 1, "El dron hace 1 de daño al alcanzarlo (vida " + salud.Vida + ")");
        Check(vioPreparacion && golpeEn - inicioPreparacion > 0.35f,
              "El golpe del dron se anuncia antes de llegar (" + (golpeEn - inicioPreparacion).ToString("F2") + " s de aviso)");
        int vidaTrasGolpe = salud.Vida;
        yield return Esperar(0.8f);
        Check(salud.Vida == vidaTrasGolpe, "Invulnerabilidad: sin daño repetido inmediato");

        // Esquivar: si R-01 se aparta durante el aviso, el golpe falla.
        int fallados0 = dron.AtaquesFallados;
        t0 = Time.time;
        while (Time.time - t0 < 5f && dron.EstadoActual != EnemigoPatrulla.Estado.Ataque) yield return null;
        bool preparo = dron.EstadoActual == EnemigoPatrulla.Estado.Ataque;
        int vidaAntesEsquivar = salud.Vida;
        Vector3 alejarse = p.transform.position - dron.transform.position; alejarse.y = 0f;
        // (si el dron está justo encima no hay dirección "lejos de él": se esquiva hacia un lado)
        Vector3 destinoEsquiva = p.transform.position + (alejarse.sqrMagnitude > 0.25f ? alejarse.normalized : Vector3.right) * 5f; destinoEsquiva.y = 1.1f;
        Tp(destinoEsquiva);
        yield return Esperar(0.7f);
        Check(preparo && dron.AtaquesFallados == fallados0 + 1 && salud.Vida == vidaAntesEsquivar,
              "Apartarse durante el aviso esquiva el golpe del dron (fallados " + dron.AtaquesFallados + ", vida " + salud.Vida + ")");

        // Modelo animado del dron.
        var animDron = dron.GetComponentInChildren<Animation>();
        Check(animDron != null && animDron.isPlaying && dron.GetComponent<ModeloEnemigoAnimado>() != null, "El modelo del dron está animado");

        // Pulso: aturde, y después queda inmune un tiempo.
        yield return Pulsar(Key.E); yield return Esperar(0.2f);
        Check(dron.EstadoActual == EnemigoPatrulla.Estado.Aturdido, "El pulso aturde al dron: " + dron.EstadoActual);
        yield return Esperar(4.3f);
        Check(dron.EstadoActual != EnemigoPatrulla.Estado.Aturdido, "El aturdimiento termina (" + dron.EstadoActual + ")");
        yield return Pulsar(Key.E); yield return Esperar(0.2f);
        Check(dron.EstadoActual != EnemigoPatrulla.Estado.Aturdido, "Inmunidad tras aturdir: un segundo pulso inmediato no lo neutraliza");

        // Perder de vista -> investigar -> volver a patrullar.
        Tp(new Vector3(0, 1.1f, 30));
        t0 = Time.time; bool investigo = false;
        while (Time.time - t0 < 20f && dron.EstadoActual != EnemigoPatrulla.Estado.Patrulla)
        {
            investigo |= dron.EstadoActual == EnemigoPatrulla.Estado.Investigacion;
            yield return null;
        }
        Check(investigo && dron.EstadoActual == EnemigoPatrulla.Estado.Patrulla, "Pierde a R-01, investiga y vuelve a patrullar");
        float alturaDron = dron.transform.position.y;
        Check(alturaDron > 1.8f && alturaDron < 2.6f, "El dron vuela a su altura (y=" + alturaDron.ToString("F2") + ")");
        dron.enabled = false;

        // ---------------- Tarjeta y sala secreta del almacén
        Tp(new Vector3(-44, 1.1f, 52.6f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(0.2f);
        Check(om.EstaCompletado("tarjeta"), "Recoger la tarjeta completa el objetivo");
        var registro = FindAnyObjectByType<RegistroColeccionables>();
        Tp(new Vector3(-52, 1.1f, 47.8f)); yield return Esperar(0.2f);
        yield return Mantener(2.2f, Key.A);
        Check(p.transform.position.x < -57f, "Se entra a la sala secreta por el hueco entre los tablones: x=" + p.transform.position.x.ToString("F1"));
        Tp(new Vector3(-61, 1.1f, 45)); yield return Esperar(0.4f);
        Check(registro.Recogidos == 1, "Componente secreto 1 recogido (" + registro.Recogidos + "/" + registro.Total + ")");
        Check(registro.Total == 9, "Hay 9 componentes opcionales en el nivel (" + registro.Total + ")");

        // ---------------- Derrota y reaparición en el último punto de control
        Tp(new Vector3(-11.5f, 1.1f, 35)); yield return Esperar(0.3f);
        Tp(new Vector3(-30, 1.1f, 40)); yield return Esperar(0.2f);
        while (salud.Vida > 0) { salud.RecibirDanio(1, p.transform.position); yield return Esperar(1.3f); }
        Check(salud.Derrotado && !p.enabled, "Con 0 de vida R-01 queda desactivado");
        yield return Esperar(2.5f);
        Check(!salud.Derrotado && salud.Vida == 5 && Vector3.Distance(p.transform.position, new Vector3(-11.5f, p.transform.position.y, 35)) < 0.6f,
              "Reaparece en el último punto de control con la vida completa: " + p.transform.position);
        Check(om.EstaCompletado("tarjeta") && registro.Recogidos == 1, "El progreso se conserva al reaparecer");

        // ---------------- Laboratorio
        Tp(new Vector3(12.5f, 1.1f, 55)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(1.6f);
        Check(puertaLab.Abierta, "Con la tarjeta, la compuerta del laboratorio se abre");
        yield return Mantener(1.4f, Key.D);
        Check(p.transform.position.x > 16.5f, "Se entra al laboratorio: x=" + p.transform.position.x.ToString("F1"));
        Tp(new Vector3(26, 1.1f, 58.5f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(0.3f);
        Check(om.Progreso("nodos") == 1, "El pulso reactiva el nodo B (nodos " + om.Progreso("nodos") + "/3)");

        var torreta = Por<TorretaElectrica>("Torreta_Laboratorio");
        Tp(new Vector3(42, 1.1f, 62)); yield return Esperar(0.1f);
        int vidaT = salud.Vida; t0 = Time.time; bool cargo = false;
        while (Time.time - t0 < 6f && torreta.Disparos == 0) { cargo |= torreta.EstadoActual == TorretaElectrica.Estado.Carga; yield return null; }
        Check(cargo && torreta.Disparos > 0, "La torreta avisa (carga) antes de disparar");
        yield return Esperar(1.5f);
        Check(salud.Vida <= vidaT, "El proyectil puede alcanzar a R-01 (vida " + vidaT + " -> " + salud.Vida + ")");
        Tp(new Vector3(38.5f, 1.1f, 45.2f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(torreta.EstadoActual == TorretaElectrica.Estado.Apagada, "El panel desconecta la torreta");
        salud.Curar(5);

        var placas = FindAnyObjectByType<SueloElectrificado>();
        Tp(new Vector3(46, 1.1f, 47.5f)); yield return Esperar(0.2f);
        yield return EsperarFase(placas, PeligroCiclico.Fase.Inactivo);
        yield return EsperarFase(placas, PeligroCiclico.Fase.Aviso);
        yield return EsperarFase(placas, PeligroCiclico.Fase.Inactivo);
        int vidaP = salud.Vida;
        yield return Mantener(3.2f, Key.W);
        Check(salud.Vida == vidaP && p.transform.position.z > 61f, "Cruzar las placas en la fase segura no hace daño (z=" + p.transform.position.z.ToString("F1") + ")");
        Tp(new Vector3(46, 1.1f, 55)); yield return null;
        yield return EsperarFase(placas, PeligroCiclico.Fase.Inactivo);
        vidaP = salud.Vida; yield return Esperar(1f);
        Check(salud.Vida == vidaP, "Las placas no dañan mientras están inactivas");
        yield return EsperarFase(placas, PeligroCiclico.Fase.Peligro); yield return Esperar(0.3f);
        Check(salud.Vida == vidaP - 1, "Las placas dañan durante la descarga (vida " + salud.Vida + ")");
        salud.Curar(5);
        Tp(new Vector3(46, 1.1f, 62.5f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(0.3f);
        Check(om.Progreso("nodos") == 2, "Nodo C reactivado (nodos " + om.Progreso("nodos") + "/3)");

        // Secreto del laboratorio: panel que se abre con el pulso.
        var panelSecreto = Por<CompuertaDeslizante>("Panel_Secreto");
        yield return Esperar(1.1f);
        Tp(new Vector3(31, 1.1f, 67.5f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(1.5f);
        Check(panelSecreto.Abierta, "El pulso abre el panel secreto del laboratorio");
        yield return Mantener(2f, Key.W);
        Tp(new Vector3(29, 1.1f, 75.6f)); yield return Esperar(0.4f);
        Check(registro.Recogidos == 2, "Componente secreto 2 recogido (" + registro.Recogidos + ")");

        // ---------------- Atajo y pasillos
        var atajo = Por<CompuertaDeslizante>("Atajo_Pasillos");
        Tp(new Vector3(-12.5f, 1.1f, 65)); yield return Esperar(0.3f);
        Check(hud.IndicacionMostrada.Contains("otro lado"), "Desde el acceso, el atajo indica que está bloqueado: '" + hud.IndicacionMostrada + "'");
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(!atajo.Abierta, "El atajo no se abre desde el lado equivocado");
        Tp(new Vector3(-19, 1.1f, 65)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(1.6f);
        Check(atajo.Abierta, "El atajo se abre desde los pasillos");
        yield return Mantener(1.5f, Key.D);
        Check(p.transform.position.x > -15f, "El atajo conecta pasillos y acceso eléctrico: x=" + p.transform.position.x.ToString("F1"));

        // ---------------- Sala de calderas
        Tp(new Vector3(-21, 1.1f, 66)); yield return Esperar(0.2f);
        yield return Mantener(2f, Key.W);
        Check(p.transform.position.z > 71f, "Se entra a la sala de calderas desde los pasillos: z=" + p.transform.position.z.ToString("F1"));
        var vapor = Por<VentilaVapor>("Vapor_Plataforma_1");
        Tp(new Vector3(-29, 1.1f, 85.2f)); yield return Esperar(0.2f);
        yield return Mantener(1.2f, Key.W);
        Check(p.transform.position.y > 1.9f, "La escalera sube al bloque de 1 m: y=" + p.transform.position.y.ToString("F2"));
        Tp(new Vector3(-30.5f, 2.1f, 91.5f));
        yield return EsperarFase(vapor, PeligroCiclico.Fase.Aviso);
        int vidaV = salud.Vida;
        yield return EsperarFase(vapor, PeligroCiclico.Fase.Peligro); yield return Esperar(0.2f);
        Check(salud.Vida == vidaV - 1, "El vapor avisa y luego daña al contacto (vida " + salud.Vida + ")");
        salud.Curar(5);
        Tp(new Vector3(-23.5f, 1.1f, 86)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(vapor.FaseActual == PeligroCiclico.Fase.Apagado, "La válvula corta el vapor");
        Tp(new Vector3(-32.5f, 2.1f, 93)); yield return Esperar(0.4f);
        Teclas(Key.A, Key.Space); yield return null; Teclas(Key.A);
        yield return Esperar(0.9f); Teclas(); yield return Esperar(0.3f);
        Check(p.transform.position.y > 2.9f && p.transform.position.x < -36f, "Se salta del bloque de 1 m al de 2 m: " + p.transform.position);
        Tp(new Vector3(-39.5f, 3.1f, 93)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(0.4f);
        Check(om.EstaCompletado("nodos"), "Nodo A reactivado: los tres nodos completos");
        Check(interruptor.enabled, "Con los nodos, el interruptor de seguridad recibe energía");
        Tp(new Vector3(-40.5f, 3.1f, 96.5f)); yield return Esperar(0.2f);
        yield return Saltar(Key.W, 1.2f);
        Tp(new Vector3(-42, 3.1f, 105.5f)); yield return Esperar(0.4f);
        Check(registro.Recogidos == 3, "Componente secreto 3 (plataforma alta) recogido (" + registro.Recogidos + ")");

        // Dron de calderas activo de nuevo tras reiniciar al jugador (sin duplicados).
        Check(FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None).Length == 7, "Hay exactamente 7 enemigos patrulla (4 drones y 3 centinelas)");

        yield return ZonasNuevas(registro);

        // ---------------- Puerta de seguridad
        yield return Esperar(1.1f);
        Tp(new Vector3(-11, 1.1f, 58)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(0.3f);
        Check(interruptor.EstaActivado && !puertaSeg.EstaAbierta, "Interruptor activado; la puerta aún no se abre con ese pulso");
        yield return Esperar(1.1f);
        Tp(new Vector3(0, 1.1f, 67.5f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(1.8f);
        Check(puertaSeg.EstaAbierta && om.EstaCompletado("seguridad"), "La puerta de seguridad se abre y completa el objetivo");
        yield return Mantener(3f, Key.W);
        Check(p.transform.position.z > 81f, "Se llega al muelle de carga: z=" + p.transform.position.z.ToString("F1"));

        var accesoSeg = Por<CompuertaDeslizante>("Compuerta_Seguridad_Muelle");
        Tp(new Vector3(-18.5f, 1.1f, 125)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(1.6f);
        Check(accesoSeg.Abierta, "Tras la puerta de seguridad, el acceso del centro de seguridad al muelle se abre");
        var atajoFund = Por<CompuertaDeslizante>("Atajo_Fundicion");
        Tp(new Vector3(42.5f, 1.1f, 96.5f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(1.6f);
        Check(atajoFund.Abierta, "Desde el muelle se abre el atajo a la fundición");

        // ---------------- Muelle: centinela, ruta elevada, palanca, prensas y salida
        var centinela = Por<EnemigoPatrulla>("Centinela_Muelle");
        centinela.enabled = true;
        Check(centinela.GetComponent<NavMeshAgent>().isOnNavMesh, "El centinela está sobre el NavMesh");
        Tp(centinela.transform.position + centinela.transform.forward * 3f + Vector3.up * 1.1f); yield return Esperar(0.2f);
        yield return Pulsar(Key.E); yield return Esperar(0.2f);
        Check(centinela.EstadoActual == EnemigoPatrulla.Estado.Aturdido, "El pulso aturde al centinela");
        centinela.enabled = false;
        salud.Curar(5);

        Tp(new Vector3(-10, 1.1f, 85.2f)); yield return Esperar(0.3f);
        yield return Mantener(8.5f, Key.W);
        Check(p.transform.position.y > 6f, "La ruta elevada (escalera, bloque, rampa) llega a lo alto del contenedor: " + p.transform.position);
        Check(registro.Recogidos == 8, "Componente del contenedor mirador recogido (" + registro.Recogidos + "/" + registro.Total + ")");

        var palanca = Por<PanelInteractivo>("Palanca_Evacuacion");
        Tp(new Vector3(40.5f, 2.1f, 89)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        var secuencia = FindAnyObjectByType<SecuenciaEscape>();
        Check(om.EstaCompletado("emergencia") && secuencia.Activa, "La palanca activa la secuencia de escape");
        Check(Por<TorretaElectrica>("Torreta_Muelle").EstadoActual == TorretaElectrica.Estado.Apagada, "Desconectada desde el centro de seguridad, la alarma ya no enciende la torreta del muelle");

        var prensa = Por<Prensa>("Prensa_1");
        Tp(new Vector3(20, 1.1f, 110.5f));
        yield return EsperarFase(prensa, PeligroCiclico.Fase.Inactivo);
        Tp(new Vector3(20, 1.1f, 110.5f));
        int vidaPr = salud.Vida;
        yield return EsperarFase(prensa, PeligroCiclico.Fase.Peligro); yield return Esperar(0.6f);
        var b = prensa.GetComponentInChildren<BoxCollider>(true);
        Check(salud.Vida < vidaPr, "La prensa daña a R-01 si está debajo al caer (vida " + vidaPr + " -> " + salud.Vida + ")");
        Vector3 pj = p.transform.position;
        Check(Mathf.Abs(pj.z - 110.5f) > 2.4f || Mathf.Abs(pj.x - 20f) > 2.4f, "La prensa expulsa a R-01: no queda atrapado (" + pj + ")");
        salud.Curar(5);

        var porton = Por<CompuertaDeslizante>("Porton_Exterior");
        yield return Esperar(6.5f);
        Check(porton.Abierta, "El portón exterior se ha abierto");
        Check(musica.PistaActual == MusicaProcedural.Pista.Alarma, "Con la evacuación activa suena la música de alarma");
        int victorias = 0;
        Action<GameObject> contar = _ => victorias++;
        ExitTrigger.NivelCompletado += contar;
        Tp(new Vector3(20, 1.1f, 128.6f)); yield return Esperar(0.1f);
        yield return Mantener(1.5f, Key.W);
        Check(p.transform.position.z > 131.5f && victorias == 0, "El portón del muelle lleva al sector exterior (aún sin victoria): z=" + p.transform.position.z.ToString("F1"));
        Check(Por<Checkpoint>("PuntoControl_Exterior").Activado, "Punto de control del sector exterior activado");
        Check(Camino(new Vector3(20, 0, 134), new Vector3(40, 0, 188.5f)), "Hay camino transitable del portón a la salida norte");
        Check(Por<EnemigoPatrulla>("Centinela_Exterior").GetComponent<NavMeshAgent>().isOnNavMesh, "El centinela exterior está sobre el NavMesh");
        // ---------------- Portón de la salida norte: cerrado hasta llegar con la evacuación activa
        SetEnemigosActivos(false);
        var torretaSalida = Por<TorretaElectrica>("Torreta_Exterior");
        Check(torretaSalida != null, "Hay una torreta defendiendo el sector exterior");
        if (torretaSalida != null) torretaSalida.enabled = false;
        var portonSalida = Por<CompuertaDeslizante>("Porton_Salida");
        var salidaFinal = FindAnyObjectByType<SalidaFinal>();
        Check(portonSalida != null && !portonSalida.Abierta && salidaFinal != null && salidaFinal.EstadoActual == SalidaFinal.Estado.Cerrada,
              "El portón de la salida norte empieza cerrado");
        salud.Curar(5);
        var cajaPorton = portonSalida.GetComponent<BoxCollider>();
        Check(cajaPorton != null && cajaPorton.enabled && !cajaPorton.isTrigger && cajaPorton.bounds.size.x >= 6.9f && cajaPorton.bounds.min.y < 0.2f
              && cajaPorton.bounds.max.y > 5f && FindAnyObjectByType<ExitTrigger>().transform.position.z > cajaPorton.bounds.max.z,
              "El portón cerrado tapa todo el hueco y la salida (ExitTrigger) queda detrás");
        Tp(new Vector3(40, 1.1f, 185f)); yield return Esperar(0.2f);
        t0 = Time.time; bool vioConcedido = false;
        while (Time.time - t0 < 8f && salidaFinal.EstadoActual != SalidaFinal.Estado.Abierta)
        {
            vioConcedido |= salidaFinal.EstadoActual == SalidaFinal.Estado.Concedido;
            yield return null;
        }
        Check(vioConcedido && salidaFinal.EstadoActual == SalidaFinal.Estado.Abierta && portonSalida.Abierta,
              "Al llegar con la evacuación activa: acceso concedido y el portón se abre solo (" + salidaFinal.EstadoActual + ")");
        Check(victorias == 0, "La victoria no llega hasta cruzar el portón");
        yield return Mantener(2.5f, Key.W);
        Check(victorias == 1 && om.EstaCompletado("escapar"), "Cruzar la salida norte da la victoria");
        yield return Mantener(1f, Key.S); yield return Mantener(1.2f, Key.W);
        Check(victorias == 1, "La victoria se dispara una sola vez (" + victorias + ")");
        ExitTrigger.NivelCompletado -= contar;
        var panel = GameObject.Find("PantallaVictoria");
        Check(panel != null && panel.activeInHierarchy, "Pantalla de victoria visible");
        var pantalla = FindAnyObjectByType<VictoryScreen>();
        Check(pantalla.HaySiguiente && GameObject.Find("InstruccionesSiguiente") != null, "La victoria ofrece pasar al nivel 2 (tecla N)");
        yield return Pulsar(Key.Escape);
        Check(!MenuPausa.EnPausa, "Con la pantalla de victoria no se abre el menú de pausa");

        // ---------------- Reinicio
        yield return Pulsar(Key.R);
        Check(Transicion.EnCurso, "R reinicia con un fundido a negro");
        yield return Esperar(2f);
        Referencias();
        Check(Vector3.Distance(p.transform.position, spawn) < 0.3f && !om.EstaCompletado("explorar"), "R reinicia el nivel desde el principio");
        int canvasFinales = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length;
        Check(canvasFinales == canvasIniciales, "Tras reiniciar no se duplican las interfaces (" + canvasIniciales + " -> " + canvasFinales + ")");
        Check(FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None).Length == 7, "Tras reiniciar no se duplican los enemigos");

        // ---------------- Caída fuera del mapa
        Tp(new Vector3(0, 2f, -150f));
        t0 = Time.time;
        while (Time.time - t0 < 6f && Vector3.Distance(p.transform.position, spawn) > 0.5f) yield return null;
        Check(Vector3.Distance(p.transform.position, spawn) < 0.5f, "La zona de caída devuelve al punto de control");

        // ---------------- Todos los drones y centinelas atacan en cualquier punto de su ruta
        SetEnemigosActivos(false);
        yield return AtaqueEnTodaLaRuta();

        // ---------------- Menú principal: pausa -> "Menú principal" -> Jugar
        yield return Pulsar(Key.Escape);
        typeof(MenuPausa).GetMethod("IrAlMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(FindAnyObjectByType<MenuPausa>(), null);
        yield return new WaitForSecondsRealtime(2f);
        var menu = FindAnyObjectByType<MenuPrincipal>();
        Check(SceneManager.GetActiveScene().name == "MenuPrincipal" && menu != null && menu.PanelActual == "principal",
              "Desde la pausa se vuelve al menú principal (" + SceneManager.GetActiveScene().name + ")");
        Check(Time.timeScale == 1f && !AudioListener.pause && !MenuPausa.EnPausa, "Al salir al menú el tiempo y el audio se restablecen");
        var musicaMenu = FindAnyObjectByType<ReproductorMusica>();
        Check(musicaMenu != null && musicaMenu.PistaActual == MusicaProcedural.Pista.Menu && musicaMenu.FuenteActiva.isPlaying, "En el menú suena su música");
        Check(FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null, "El menú tiene EventSystem para los clics");
        // Cada botón del menú rediseñado abre su panel (Salir no se pulsa: cerraría el editor) y Esc vuelve.
        int botonesOk = 0;
        foreach (var (boton, panelEsperado) in new[] { ("Boton_ESTILO DE R-01", "estilo"), ("Boton_OPCIONES", "opciones"), ("Boton_CONTROLES", "controles"), ("Boton_CRÉDITOS", "creditos") })
        {
            var botonMenu = GameObject.Find(boton);
            if (botonMenu == null) continue;
            botonMenu.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            bool abre = menu.PanelActual == panelEsperado;
            yield return Pulsar(Key.Escape);
            if (abre && menu.PanelActual == "principal") botonesOk++;
        }
        Check(botonesOk == 4 && GameObject.Find("Boton_JUGAR") != null && GameObject.Find("Boton_SALIR") != null,
              "Los botones del menú abren su panel y Esc vuelve al principal (" + botonesOk + "/4)");
        var sel = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
        Check(sel != null && sel.name == "Boton_JUGAR", "Con teclado, la selección parte de JUGAR");
        // JUGAR abre el selector de niveles con una tarjeta por nivel del catálogo.
        GameObject.Find("Boton_JUGAR").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        int tarjetas = 0;
        foreach (var n in CatalogoNiveles.Niveles) if (GameObject.Find("Tarjeta_" + n.escena) != null) tarjetas++;
        var selTarjeta = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
        Check(menu.PanelActual == "niveles" && tarjetas == CatalogoNiveles.Niveles.Length && tarjetas >= 2 && selTarjeta != null && selTarjeta.name.StartsWith("Tarjeta_"),
              "JUGAR abre el selector de niveles (" + tarjetas + " tarjetas, la primera seleccionada)");
        int vistas = 0;
        foreach (var n in CatalogoNiveles.Niveles) if (Resources.Load<Sprite>(n.vistaPrevia) != null) vistas++;
        Check(vistas == CatalogoNiveles.Niveles.Length, "Cada nivel tiene su imagen de vista previa (" + vistas + ")");
        yield return Pulsar(Key.Escape);
        // R-01 del decorado de cara a la cámara (su +Z local es la cara).
        var robotMenu = GameObject.Find("R01_Menu").transform;
        Vector3 haciaCam = Camera.main.transform.position - robotMenu.position; haciaCam.y = 0f;
        float anguloCara = Vector3.Angle(new Vector3(robotMenu.forward.x, 0f, robotMenu.forward.z), haciaCam);
        Check(anguloCara < 40f, "En el menú R-01 mira hacia la cámara (" + anguloCara.ToString("F0") + "° de desvío)");

        int estiloPrevio = Ajustes.Estilo;
        var aparienciaMenu = FindAnyObjectByType<AparienciaRobot>();
        Check(aparienciaMenu.Cantidad == 9, "Hay 9 estilos de R-01 (" + aparienciaMenu.Cantidad + ")");
        menu.CambiarEstilo(1);
        int estiloElegido = Ajustes.Estilo;
        Check(estiloElegido == (estiloPrevio + 1) % aparienciaMenu.Cantidad && aparienciaMenu.EstiloActual == estiloElegido,
              "El selector cambia el estilo del R-01 del menú (" + aparienciaMenu.Nombre(estiloElegido) + ")");
        menu.ElegirEstilo(8);
        Check(Ajustes.Estilo == 8 && aparienciaMenu.EstiloActual == 8, "Las muestras eligen un estilo directamente (" + aparienciaMenu.Nombre(8) + ")");
        estiloElegido = 8;
        menu.Jugar();
        yield return new WaitForSecondsRealtime(2.5f);
        Referencias();
        Check(SceneManager.GetActiveScene().name == "Nivel_FabricaAmpliada" && p != null && p.enabled, "Jugar carga el nivel con R-01 controlable");
        Check(p.GetComponentInChildren<AparienciaRobot>().EstiloActual == estiloElegido, "En el nivel R-01 lleva el estilo elegido en el menú");
        Ajustes.Estilo = estiloPrevio; // deja la preferencia del jugador como estaba

        Check(errores == 0, "Sin errores ni excepciones en la consola durante la prueba (" + errores + ")");
        Debug.Log("[PRUEBA] RESULTADO ok=" + oks + " fallos=" + fallos);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(fallos == 0 ? 0 : 3);
#endif
    }

    /// <summary>
    /// Cada dron y centinela debe atacar a R-01 en cualquier punto de su ruta, también en el más alejado de
    /// donde empieza (ahí fallaba la correa de persecución). El enemigo empieza a 6 m del punto, mirando a R-01.
    /// Al terminar, cada enemigo vuelve a su inicio en patrulla y queda desactivado como el resto de la prueba espera.
    /// </summary>
    IEnumerator AtaqueEnTodaLaRuta()
    {
        var volver = typeof(EnemigoPatrulla).GetMethod("VolverAlInicio", BindingFlags.NonPublic | BindingFlags.Instance);
        var campoPuntos = typeof(EnemigoPatrulla).GetField("puntosPatrulla", BindingFlags.NonPublic | BindingFlags.Instance);
        var enemigos = FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None);
        foreach (var e in enemigos)
        {
            var puntos = (Transform[])campoPuntos.GetValue(e);
            if (puntos == null || puntos.Length < 2) { Check(false, e.name + " no tiene ruta de patrulla"); continue; }
            Vector3 inicio = e.transform.position;
            int lejano = 0, anterior;
            for (int i = 1; i < puntos.Length; i++)
                if ((puntos[i].position - inicio).sqrMagnitude > (puntos[lejano].position - inicio).sqrMagnitude) lejano = i;
            anterior = (lejano + puntos.Length - 1) % puntos.Length;
            Vector3 objetivo = puntos[lejano].position;
            // El enemigo llega por su ruta real: se calcula el camino desde el punto anterior de patrulla y se
            // coloca 6 m antes del final, mirando hacia R-01.
            var camino = new NavMeshPath();
            NavMesh.CalculatePath(puntos[anterior].position, objetivo, NavMesh.AllAreas, camino);
            Check(camino.status == NavMeshPathStatus.PathComplete, e.name + ": su ruta llega al punto más lejano (" + camino.status + ")");
            Vector3 salida = objetivo, haciaAnterior = Vector3.forward;
            float restante = 6f;
            for (int i = camino.corners.Length - 1; i > 0 && restante > 0f; i--)
            {
                Vector3 tramo = camino.corners[i - 1] - camino.corners[i];
                float l = tramo.magnitude;
                salida = camino.corners[i] + tramo / Mathf.Max(l, 0.001f) * Mathf.Min(l, restante);
                restante -= l;
            }
            haciaAnterior = salida - objetivo; haciaAnterior.y = 0f;
            if (haciaAnterior.sqrMagnitude < 0.01f) haciaAnterior = Vector3.forward;

            salud.Curar(5);
            Tp(new Vector3(objetivo.x, objetivo.y + 1.1f, objetivo.z));
            var agente = e.GetComponent<NavMeshAgent>();
            agente.Warp(salida);
            e.transform.rotation = Quaternion.LookRotation(-haciaAnterior.normalized);
            int ataques0 = e.AtaquesLanzados;
            e.enabled = true;
            float t0 = Time.time;
            while (Time.time - t0 < 8f && e.AtaquesLanzados == ataques0) yield return null;
            float distInicio = Vector3.Distance(new Vector3(objetivo.x, 0, objetivo.z), new Vector3(inicio.x, 0, inicio.z));
            Vector3 dj = p.transform.position - e.transform.position;
            if (e.AtaquesLanzados == ataques0)
            {
                NavMesh.SamplePosition(objetivo, out var muestra, 5f, NavMesh.AllAreas);
                var ruta = new NavMeshPath();
                NavMesh.CalculatePath(e.transform.position - Vector3.up * 2.2f, objetivo, NavMesh.AllAreas, ruta);
                Debug.Log("[PRUEBA] Diagnóstico " + e.name + ": punto en NavMesh a " + Vector3.Distance(muestra.position, objetivo).ToString("F2")
                          + " m (" + muestra.position.ToString("F1") + "), ruta " + ruta.status + " con " + ruta.corners.Length + " esquinas, destino del agente "
                          + agente.destination.ToString("F1") + ", parado " + agente.isStopped + ", restante " + agente.remainingDistance.ToString("F1"));
            }
            Check(e.AtaquesLanzados > ataques0, e.name + " ataca a R-01 en el punto más lejano de su ruta (a " + distInicio.ToString("F0")
                  + " m de su inicio; estado " + e.EstadoActual + "; R-01 en " + p.transform.position.ToString("F1") + ", enemigo en "
                  + e.transform.position.ToString("F1") + ", distancia plana " + new Vector2(dj.x, dj.z).magnitude.ToString("F1") + ")");
            volver.Invoke(e, null);
            e.enabled = false;
            yield return null;
        }
        salud.Curar(5);
    }

    /// <summary>El interruptor y los objetos de misión tienen su aspecto nuevo sin perder sus piezas funcionales.</summary>
    void ComprobarObjetosClave()
    {
        var interruptor = GameObject.Find("Interruptor");
        var ps = interruptor != null ? interruptor.GetComponent<PulseSwitch>() : null;
        var col = interruptor != null ? interruptor.GetComponent<BoxCollider>() : null;
        Check(ps != null && col != null && col.enabled && !col.isTrigger && interruptor.transform.Find("Modulo_Energia") != null
              && interruptor.GetComponent<IndicadorInterruptor>() != null && !interruptor.GetComponent<MeshRenderer>().enabled,
              "El interruptor conserva PulseSwitch y su collider, con el módulo de energía en lugar del cubo");
        Recogible tarjeta = null;
        foreach (var r in FindObjectsByType<Recogible>(FindObjectsSortMode.None)) if (r.Tipo == Recogible.TipoRecogible.Tarjeta) tarjeta = r;
        Check(tarjeta != null && tarjeta.GetComponentInChildren<Light>() != null && tarjeta.transform.Find("Haz") != null
              && tarjeta.GetComponentsInChildren<Renderer>().Length >= 6, "La tarjeta de acceso es una credencial con marco luminoso, haz y luz");
        int baterias = 0, conLuz = 0;
        foreach (var r in FindObjectsByType<Recogible>(FindObjectsSortMode.None))
            if (r.Tipo == Recogible.TipoRecogible.Bateria) { baterias++; if (r.GetComponentInChildren<Light>() != null) conLuz++; }
        Check(baterias > 0 && conLuz == baterias, "Las baterías tienen su célula verde y luz (" + conLuz + "/" + baterias + ")");
    }

    /// <summary>Cada familia de enemigos usa su modelo y se ve a escala razonable.</summary>
    void ComprobarModelosEnemigos()
    {
        int conModelo = 0, total = 0;
        foreach (var e in FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None))
        {
            total++;
            var a = e.GetComponentInChildren<Animation>();
            if (a != null && a.GetClipCount() >= 5 && e.GetComponent<ModeloEnemigoAnimado>() != null) conModelo++;
        }
        Check(total > 0 && conModelo == total, "Drones y centinelas usan modelos animados (" + conModelo + "/" + total + ")");
        // Los límites de las mallas llevan un 25 % de margen para las animaciones.
        var centinela = Por<EnemigoPatrulla>("Centinela_Muelle");
        var mallas = centinela.GetComponentsInChildren<SkinnedMeshRenderer>();
        Bounds bc = mallas.Length > 0 ? mallas[0].bounds : new Bounds();
        foreach (var r in mallas) bc.Encapsulate(r.bounds);
        Check(mallas.Length == 2 && bc.size.y > 1.6f && bc.size.y < 3f && bc.min.y < centinela.transform.position.y + 0.3f,
              "El modelo del centinela tiene escala de juego y apoya en el suelo (" + bc.size.y.ToString("F2") + " m de alto)");
        int torretas = 0;
        foreach (var t in FindObjectsByType<TorretaElectrica>(FindObjectsSortMode.None))
            if (t.transform.Find("Modelo_Torreta") != null && t.GetComponentInChildren<VisualTorreta>() != null) torretas++;
        Check(torretas == 5, "Las 5 torretas usan el modelo nuevo (" + torretas + ")");
    }

    bool Camino(Vector3 a, Vector3 b)
    {
        var c = new NavMeshPath();
        return NavMesh.CalculatePath(a, b, NavMesh.AllAreas, c) && c.status == NavMeshPathStatus.PathComplete;
    }

    IEnumerator ZonasNuevas(RegistroColeccionables registro)
    {
        // ---------------- Enemigos: diseño visual separado de la lógica
        var enemigos = FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None);
        int drones = 0, centinelas = 0, enNav = 0;
        foreach (var e in enemigos)
        {
            if (e.GetComponent<VisualDron>() != null) drones++;
            else if (e.GetComponent<ModeloEnemigoAnimado>() != null) centinelas++;
            if (e.GetComponent<NavMeshAgent>().isOnNavMesh) enNav++;
        }
        Check(drones == 4 && centinelas == 3, "Drones y centinelas tienen su diseño visual (" + drones + " drones, " + centinelas + " centinelas)");
        Check(enNav == enemigos.Length, "Todos los enemigos están sobre el NavMesh (" + enNav + "/" + enemigos.Length + ")");
        var torretas = FindObjectsByType<TorretaElectrica>(FindObjectsSortMode.None);
        int visTor = 0; foreach (var t in torretas) if (t.GetComponent<VisualTorreta>() != null) visTor++;
        Check(torretas.Length == 5 && visTor == 5, "Hay 5 torretas con diseño visual (" + visTor + "/" + torretas.Length + ")");
        int colVisual = 0;
        foreach (var e in enemigos) foreach (var c in e.transform.Find("Visual").GetComponentsInChildren<Collider>()) if (c.enabled) colVisual++;
        Check(colVisual == 0, "La geometría visual de los enemigos no tiene colliders (" + colVisual + ")");

        // ---------------- Conexiones entre zonas (huecos abiertos, sin puertas)
        Check(Camino(new Vector3(-31, 0, 30), new Vector3(-36, 0, -24)), "Almacén -> almacén automatizado conectados");
        Check(Camino(new Vector3(46, 0, 45), new Vector3(64, 0, 40)), "Laboratorio -> planta de generadores conectados");
        Check(Camino(new Vector3(66, 0, 76), new Vector3(75, 0, 90)), "Planta de generadores -> fundición conectadas");
        Check(Camino(new Vector3(-31, 0, 100), new Vector3(-31, 0, 125)), "Calderas -> centro de seguridad conectados");

        // ---------------- Puntos de control fuera de la geometría
        int dentro = 0;
        foreach (var cp in FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
        {
            Vector3 b = cp.transform.position;
            foreach (var c in Physics.OverlapCapsule(b + Vector3.up * 0.6f, b + Vector3.up * 1.6f, 0.5f, ~0, QueryTriggerInteraction.Ignore))
                if (c.GetComponentInParent<PlayerController>() == null) { dentro++; Debug.Log("[PRUEBA] Checkpoint " + cp.name + " toca " + c.name); }
        }
        Check(dentro == 0, "Ningún punto de control deja a R-01 dentro de geometría (" + dentro + ")");

        // ---------------- Almacén automatizado: atajo de un solo sentido al taller y plataformas
        var atajoTaller = Por<CompuertaDeslizante>("Atajo_Taller");
        Tp(new Vector3(-12.5f, 1.1f, 5)); yield return Esperar(0.3f);
        Check(hud.IndicacionMostrada.Contains("otro lado"), "Desde el taller, el atajo indica que está bloqueado: '" + hud.IndicacionMostrada + "'");
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(!atajoTaller.Abierta, "El atajo del taller no se abre desde el taller");
        Tp(new Vector3(-19, 1.1f, 5)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(1.6f);
        Check(atajoTaller.Abierta, "El atajo se abre desde el almacén automatizado");
        yield return Mantener(1.5f, Key.D);
        Check(p.transform.position.x > -15f, "El atajo conecta con el taller: x=" + p.transform.position.x.ToString("F1"));
        int antes = registro.Recogidos;
        Tp(new Vector3(-25, 1.1f, 1.5f)); yield return Esperar(0.2f);
        yield return Mantener(1.2f, Key.W);
        Check(p.transform.position.y > 1.9f, "La escalera sube a la plataforma de carga de 1 m: y=" + p.transform.position.y.ToString("F2"));
        Tp(new Vector3(-29f, 2.1f, 12.5f)); yield return Esperar(0.3f);
        Teclas(Key.A, Key.Space); yield return null; Teclas(Key.A);
        yield return Esperar(0.9f); Teclas(); yield return Esperar(0.4f);
        Check(p.transform.position.y > 2.9f, "Se salta a la plataforma de carga de 2 m: " + p.transform.position);
        Tp(new Vector3(-39f, 3.1f, 13f)); yield return Esperar(0.4f);
        Check(registro.Recogidos == antes + 1, "Componente del almacén automatizado recogido");

        // ---------------- Planta de generadores: objetivo opcional, placas, escalera, pasarela
        Tp(new Vector3(61, 1.1f, 45)); yield return Esperar(0.4f);
        Check(om.Actual != null && om.Actual.id == "seguridad", "El objetivo opcional no cambia el objetivo principal (" + om.Actual?.id + ")");
        Check(hud.OpcionalMostrado.Contains("generadores"), "El HUD muestra el objetivo opcional: '" + hud.OpcionalMostrado + "'");
        var placas = Por<SueloElectrificado>("Placas_Generadores");
        Tp(new Vector3(62.3f, 1.1f, 54)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(placas.FaseActual == PeligroCiclico.Fase.Apagado, "El panel corta las placas electrificadas de la planta");
        Tp(new Vector3(77.5f, 1.1f, 45)); yield return Esperar(0.3f);
        yield return Mantener(1.6f, Key.D);
        Check(p.transform.position.y > 2.9f, "La escalera (orientada por medición) sube a la plataforma del generador 2: " + p.transform.position);
        Tp(new Vector3(86f, 3.1f, 43.2f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(0.3f);
        Check(om.Progreso("generadores") == 1, "Generador 2 reactivado (" + om.Progreso("generadores") + "/3)");
        Tp(new Vector3(91, 3.1f, 48)); yield return Esperar(0.3f);
        yield return Mantener(2.6f, Key.W);
        Check(p.transform.position.y > 2.9f && p.transform.position.z > 60.5f, "La pasarela une las dos plataformas: " + p.transform.position);
        yield return Esperar(1.1f);
        Tp(new Vector3(91, 3.1f, 63.2f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(0.3f);
        Tp(new Vector3(94.5f, 3.1f, 68.5f)); yield return Esperar(0.4f);
        Check(registro.Recogidos == antes + 2, "Componente de la planta de generadores recogido");
        yield return Esperar(1.1f);
        Tp(new Vector3(65.5f, 1.1f, 72.5f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.E); yield return Esperar(0.5f);
        Check(om.EstaCompletado("generadores"), "Los tres generadores completan el objetivo opcional");
        yield return Esperar(2.8f);
        Check(Por<CompuertaDeslizante>("Reja_Pasarela").Abierta, "Recompensa: la reja de la pasarela de la fundición se abre");
        Check(Por<SueloElectrificado>("Escoria_Caliente").FaseActual == PeligroCiclico.Fase.Apagado, "Recompensa: la escoria caliente se apaga");

        // ---------------- Fundición: atajo de un solo sentido, pasarela elevada con salto y torreta
        Tp(new Vector3(47.5f, 1.1f, 95)); yield return Esperar(0.3f);
        Check(hud.IndicacionMostrada.Contains("otro lado"), "Desde la fundición, el atajo al muelle está bloqueado: '" + hud.IndicacionMostrada + "'");
        Tp(new Vector3(101, 1.1f, 82.6f)); yield return Esperar(0.3f);
        yield return Mantener(4.4f, Key.W);
        Check(p.transform.position.y > 2.9f && p.transform.position.z > 99f, "Escalera, rellano y reja abierta llevan a la pasarela: " + p.transform.position);
        Tp(new Vector3(101.5f, 3.1f, 106.5f)); yield return Esperar(0.3f);
        yield return Saltar(Key.W, 0.9f);
        Check(p.transform.position.y > 2.9f && p.transform.position.z > 110.2f, "Se salta el hueco de la pasarela: " + p.transform.position);
        salud.Curar(5);
        var torF = Por<TorretaElectrica>("Torreta_Fundicion");
        Tp(new Vector3(100.3f, 3.1f, 119.5f)); yield return Esperar(0.2f);
        yield return Pulsar(Key.E); yield return Esperar(0.2f);
        var chispasT = torF.transform.Find("Cabeza/Chispas");
        Check(torF.EstadoActual == TorretaElectrica.Estado.Aturdida, "El pulso aturde a la torreta de la pasarela");
        Check(chispasT != null && chispasT.GetComponent<ParticleSystem>().particleCount > 0, "La torreta suelta chispas al recibir el pulso");
        Tp(new Vector3(101.5f, 3.1f, 128.3f)); yield return Esperar(0.4f);
        Check(registro.Recogidos == antes + 3, "Componente del final de la pasarela recogido");
        salud.Curar(5);

        // ---------------- Centro de seguridad: compuerta bloqueada, torreta que protege el panel, armario secreto
        Tp(new Vector3(-31, 1.1f, 121)); yield return Esperar(0.4f);
        Check(hud.OpcionalMostrado.Contains("torreta del muelle"), "El HUD muestra el objetivo opcional de seguridad: '" + hud.OpcionalMostrado + "'");
        var accesoSeg = Por<CompuertaDeslizante>("Compuerta_Seguridad_Muelle");
        Tp(new Vector3(-18.5f, 1.1f, 125)); yield return Esperar(0.3f);
        Check(hud.IndicacionMostrada.Contains("Bloqueo"), "Sin abrir la puerta de seguridad, el acceso al muelle está bloqueado: '" + hud.IndicacionMostrada + "'");
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(!accesoSeg.Abierta, "El centro de seguridad no permite saltarse la puerta de seguridad");
        var torS = Por<TorretaElectrica>("Torreta_Seguridad");
        Tp(new Vector3(-33.8f, 2.1f, 142.6f)); yield return Esperar(0.2f);
        yield return Pulsar(Key.E); yield return Esperar(0.2f);
        Check(torS.EstadoActual == TorretaElectrica.Estado.Aturdida, "El pulso aturde a la torreta que protege el panel");
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(om.EstaCompletado("vigilancia") && Por<TorretaElectrica>("Torreta_Muelle").Inutilizada, "El panel desconecta para siempre la torreta del muelle");
        salud.Curar(5);
        Tp(new Vector3(-52.5f, 1.1f, 145)); yield return Esperar(1.1f); // recarga del pulso
        yield return Pulsar(Key.E); yield return Esperar(1.6f);
        Check(Por<CompuertaDeslizante>("Panel_Secreto_Seguridad").Abierta, "El pulso abre el armario secreto del centro de seguridad");
        Tp(new Vector3(-62, 1.1f, 146)); yield return Esperar(0.4f);
        Check(registro.Recogidos == antes + 4, "Componente del armario secreto recogido");
        salud.Curar(5);
        SetEnemigosActivos(false);
    }

    IEnumerator Saltar(Key dir, float segundos)
    {
        Teclas(dir, Key.Space); yield return null; Teclas(dir);
        yield return new WaitForSeconds(segundos);
        Teclas(); yield return null;
    }
}
