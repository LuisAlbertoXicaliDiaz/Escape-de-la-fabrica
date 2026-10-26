using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Prueba automática del nivel 2 (Nivel_Nucleo) en Play Mode con teclado simulado.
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
        Check(cc.isGrounded && p.transform.position.z < 8f, "R-01 aparece apoyado en el acceso de servicio: " + p.transform.position);
        Check(hud.ObjetivoMostrado.Contains("condensadores"), "HUD muestra el primer objetivo: " + hud.ObjetivoMostrado);
        Check(FindAnyObjectByType<MenuPausa>() != null && FindAnyObjectByType<ReproductorMusica>() != null, "Hay menú de pausa y música");
        var enemigos = FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None);
        var torretas = FindObjectsByType<TorretaElectrica>(FindObjectsSortMode.None);
        var jefe = FindAnyObjectByType<GuardianJefe>();
        Check(enemigos.Length == 2 && torretas.Length == 2 && jefe != null, "Nivel 2: 1 dron, 1 centinela, 2 torretas y GUARDIAN-01 (" + enemigos.Length + "/" + torretas.Length + ")");
        int enNav = 0; foreach (var e in enemigos) if (e.GetComponent<NavMeshAgent>().isOnNavMesh) enNav++;
        Check(enNav == enemigos.Length && jefe.GetComponent<NavMeshAgent>().isOnNavMesh, "Enemigos y jefe sobre el NavMesh");
        Check(jefe.EstadoActual == GuardianJefe.Estado.Dormido, "GUARDIAN-01 empieza dormido");
        foreach (var e in enemigos) e.enabled = false;
        foreach (var t in torretas) t.enabled = false;

        // ---------------- B. Refrigeración
        var puerta1 = Por<CompuertaDeslizante>("Compuerta_Refrigeracion");
        Tp(new Vector3(0, 1.1f, 57f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(!puerta1.Abierta, "Sin refrigeración la compuerta a las pasarelas no se abre");
        foreach (var n in FindObjectsByType<NodoEnergia>(FindObjectsSortMode.None))
        {
            Vector3 c = n.transform.position;
            Tp(new Vector3(c.x + (c.x < 0 ? 3f : -3f), 1.1f, c.z)); yield return Esperar(1.1f);
            yield return Pulsar(Key.E); yield return Esperar(0.4f);
        }
        Check(om.EstaCompletado("refrigeracion"), "Los 3 condensadores restauran la refrigeración (" + om.Progreso("refrigeracion") + "/3)");
        Tp(new Vector3(0, 1.1f, 57f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(1.6f);
        Check(puerta1.Abierta, "Con la refrigeración restaurada la compuerta se abre");
        yield return Mantener(1.2f, Key.W);
        Check(p.transform.position.z > 61f, "Se pasa a las pasarelas del reactor: z=" + p.transform.position.z.ToString("F1"));

        // ---------------- C. Pasarela elevada con salto y llave
        Tp(new Vector3(-19.5f, 3.2f, 80f)); yield return Esperar(0.3f);
        Check(p.transform.position.y > 2.8f, "La pasarela elevada sostiene a R-01 (y=" + p.transform.position.y.ToString("F2") + ")");
        Tp(new Vector3(-19.5f, 3.2f, 86.5f)); yield return Esperar(0.3f);
        Teclas(Key.W); yield return Esperar(0.12f); Teclas(Key.W, Key.Space); yield return Esperar(0.1f); Teclas(Key.W); yield return Esperar(0.7f); Teclas(); yield return Esperar(0.3f);
        Check(p.transform.position.z > 90f && p.transform.position.y > 2.8f, "Se salta el hueco entre tramos de la pasarela: " + p.transform.position);
        Tp(new Vector3(-19f, 3.2f, 104.5f)); yield return Esperar(0.4f);
        yield return Pulsar(Key.F); yield return Esperar(0.3f);
        Check(om.EstaCompletado("llave"), "La llave del núcleo se recoge al final de la pasarela");

        var puerta2 = Por<CompuertaDeslizante>("Compuerta_Nucleo");
        Tp(new Vector3(0, 1.1f, 107f)); yield return Esperar(0.3f);
        yield return Pulsar(Key.F); yield return Esperar(1.6f);
        Check(puerta2.Abierta, "Con la llave se abre la cámara del núcleo");

        // ---------------- D. GUARDIAN-01
        Tp(new Vector3(0, 1.1f, 113.5f)); yield return Esperar(0.4f);
        Check(Por<Checkpoint>("PuntoControl_Camara").Activado, "Punto de control a la entrada de la cámara");
        yield return Mantener(1.2f, Key.W);
        Check(jefe.EstadoActual != GuardianJefe.Estado.Dormido, "Al entrar en la cámara GUARDIAN-01 despierta (" + jefe.EstadoActual + ")");
        Check(FindAnyObjectByType<ReproductorMusica>().PistaActual == MusicaProcedural.Pista.Alarma, "Suena la música de combate");

        // Escudo: el pulso no le hace daño si no está expuesto.
        float t0 = Time.time;
        while (Time.time - t0 < 6f && (Plano(jefe.transform.position - p.transform.position) > 6f || jefe.EstadoActual != GuardianJefe.Estado.Persecucion)) yield return null;
        int vidaJefe = jefe.Vida;
        yield return Pulsar(Key.E); yield return Esperar(0.3f);
        Check(jefe.Vida == vidaJefe, "El escudo absorbe el pulso fuera de la exposición (vida " + jefe.Vida + ")");

        // Reinicio: si R-01 cae, el jefe vuelve a dormir con la vida completa.
        while (salud.Vida > 0) { salud.RecibirDanio(1, p.transform.position); yield return Esperar(1.3f); }
        yield return Esperar(2.6f);
        Check(jefe.EstadoActual == GuardianJefe.Estado.Dormido && jefe.Vida == jefe.VidaMaxima && Plano(p.transform.position - new Vector3(0, 0, 113.5f)) < 1f,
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
        var salida = Por<CompuertaDeslizante>("Compuerta_Salida_Nucleo");
        Check(!salida.Abierta, "La compuerta de salida sigue cerrada hasta apagar el reactor");
        Tp(new Vector3(0, 1.1f, 131.5f)); yield return Esperar(0.4f);
        yield return Pulsar(Key.F); yield return Esperar(3.4f);
        Check(om.EstaCompletado("reactor") && salida.Abierta, "La consola apaga el reactor y abre la compuerta norte");
        int victorias = 0;
        Action<GameObject> contar = _ => victorias++;
        ExitTrigger.NivelCompletado += contar;
        Tp(new Vector3(0, 1.1f, 157f)); yield return Esperar(0.2f);
        yield return Mantener(2f, Key.W);
        ExitTrigger.NivelCompletado -= contar;
        Check(victorias == 1 && om.EstaCompletado("escapar"), "Cruzar la compuerta norte da la victoria final");
        var victoria = FindAnyObjectByType<VictoryScreen>();
        Check(victoria != null && victoria.Mostrada && !victoria.HaySiguiente, "Pantalla de victoria final (sin siguiente nivel)");

        Check(errores == 0, "Sin errores ni excepciones en la consola durante la prueba (" + errores + ")");
        Debug.Log("[PRUEBA] RESULTADO ok=" + oks + " fallos=" + fallos);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(fallos == 0 ? 0 : 3);
#endif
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
        q.x = Mathf.Clamp(q.x, -22f, 22f);
        q.z = Mathf.Clamp(q.z, 114f, 158f);
        Vector3 r = q - new Vector3(0, 0, 140); r.y = 0f;
        if (r.magnitude < 6f) q = new Vector3(0, 0, 140) + (r.sqrMagnitude > 0.01f ? r.normalized : Vector3.back) * 6f;
        q.y = 1.1f;
        return q;
    }
}
