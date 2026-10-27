using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Capturas de la interfaz en Play Mode (menú, selector de estilos y niveles, HUD, mensajes, pausa, derrota y
/// victoria) en 16:9, 5:4 y 21:9. Solo se activa con el argumento -capturaInterfaz (EjecutarPruebas.CapturaInterfaz).
/// Los Canvas en modo Overlay no salen en el render de una cámara, así que durante cada foto se pasan a
/// "Screen Space - Camera" y después se restauran. Imágenes en Logs/CapturasInterfaz.
/// </summary>
public class CapturaInterfaz : MonoBehaviour
{
    static bool iniciado;
    string salida;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if (iniciado || Array.IndexOf(Environment.GetCommandLineArgs(), "-capturaInterfaz") < 0) return;
        iniciado = true;
        var go = new GameObject("CapturaInterfaz");
        DontDestroyOnLoad(go);
        go.AddComponent<CapturaInterfaz>();
    }

    IEnumerator Start()
    {
        salida = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "CapturasInterfaz");
        Directory.CreateDirectory(salida);
        yield return new WaitForSecondsRealtime(2.5f);

        // ---- Menú principal
        var menu = FindAnyObjectByType<MenuPrincipal>();
        Foto("01_menu_16x9", 1920, 1080);
        Foto("01_menu_5x4", 1280, 1024);
        Foto("01_menu_21x9", 2560, 1080);
        GameObject.Find("Boton_JUGAR").GetComponent<Button>().onClick.Invoke();
        yield return null;
        Foto("02_niveles_16x9", 1920, 1080);
        Foto("02_niveles_5x4", 1280, 1024);
        Invocar(menu, "Mostrar", Campo<GameObject>(menu, "estilo"));
        menu.ElegirEstilo(1);
        yield return new WaitForSecondsRealtime(0.5f);
        Foto("03_estilos_cian", 1920, 1080);
        menu.ElegirEstilo(7);
        yield return new WaitForSecondsRealtime(0.5f);
        Foto("03_estilos_violeta", 1920, 1080);
        menu.ElegirEstilo(8);
        yield return new WaitForSecondsRealtime(0.5f);
        Foto("03_estilos_dorado_21x9", 2560, 1080);

        // ---- Nivel 2: HUD, mensajes, pausa, derrota y victoria (con el estilo dorado elegido)
        menu.JugarNivel(CatalogoNiveles.EscenaNivel2);
        yield return new WaitForSecondsRealtime(4f);
        foreach (var e in FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None)) e.enabled = false;
        var hud = FindAnyObjectByType<GameplayHUD>();
        var om = FindAnyObjectByType<ObjectiveManager>();
        Foto("04_hud_inicio_16x9", 1920, 1080);
        om.Descubrir("grua");
        om.Progresar("energia");
        hud.MostrarMensaje("Núcleo bloqueado: desactiva el bloqueo en el sector de seguridad (oeste)", 3f);
        hud.MostrarIndicacion("F — Abrir la planta de ensamblaje");
        yield return null;
        Foto("05_hud_aviso_16x9", 1920, 1080);
        Foto("05_hud_aviso_5x4", 1280, 1024);
        hud.MostrarMensaje("Generador reactivado (2/3)", 3f);
        hud.MostrarIndicacion("");
        yield return null;
        Foto("06_hud_exito_21x9", 2560, 1080);
        hud.MostrarRegistro("Registro 09 — Seguridad", "Las torretas del sector siguen a quien cruza el pasillo central. Los muros de hormigón paran sus disparos. " +
                            "El panel del fondo libera el acceso al núcleo y desconecta estas defensas. Hay un atajo de vuelta a producción al este.");
        yield return null;
        Foto("07_hud_registro", 1920, 1080);

        var pausa = FindAnyObjectByType<MenuPausa>();
        pausa.Pausar();
        yield return null;
        Foto("08_pausa", 1920, 1080);
        pausa.Reanudar();
        yield return new WaitForSecondsRealtime(0.3f);

        var salud = FindAnyObjectByType<PlayerHealth>();
        while (salud.Vida > 0) { salud.RecibirDanio(1, salud.transform.position); yield return new WaitForSeconds(1.3f); }
        yield return new WaitForSeconds(0.3f);
        Foto("09_derrota", 1920, 1080);
        yield return new WaitForSeconds(3f);

        foreach (var o in om.Objetivos) if (o.id != "escapar") om.Completar(o.id);
        var victoria = FindAnyObjectByType<VictoryScreen>();
        typeof(VictoryScreen).GetMethod("AlCompletarNivel", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(victoria, new object[] { salud.gameObject });
        yield return null;
        Foto("10_victoria_16x9", 1920, 1080);
        Foto("10_victoria_5x4", 1280, 1024);

        Debug.Log("[CAPTURAS] Interfaz guardada en " + salida);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#endif
    }

    static T Campo<T>(object o, string nombre) => (T)o.GetType().GetField(nombre, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
    static void Invocar(object o, string metodo, params object[] args) =>
        o.GetType().GetMethod(metodo, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(o, args);

    void Foto(string nombre, int ancho, int alto)
    {
        var cam = Camera.main;
        var rt = new RenderTexture(ancho, alto, 24);
        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        var modos = new RenderMode[canvases.Length];
        var anterior = cam.targetTexture;
        cam.targetTexture = rt;
        for (int i = 0; i < canvases.Length; i++)
        {
            modos[i] = canvases[i].renderMode;
            if (!canvases[i].isRootCanvas || modos[i] != RenderMode.ScreenSpaceOverlay) continue;
            canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
            canvases[i].worldCamera = cam;
            canvases[i].planeDistance = cam.nearClipPlane + 0.05f + canvases[i].sortingOrder * 0.0001f;
        }
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(salida, nombre + ".png"), tex.EncodeToPNG());
        Destroy(tex);
        for (int i = 0; i < canvases.Length; i++)
            if (canvases[i] != null && canvases[i].isRootCanvas) canvases[i].renderMode = modos[i];
        cam.targetTexture = anterior;
        rt.Release();
        Destroy(rt);
    }
}
