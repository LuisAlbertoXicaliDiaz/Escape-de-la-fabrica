using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Utilidades para probar Nivel_FabricaAmpliada desde la línea de comandos (Unity en modo batch):
///
///   Unity.exe -batchmode -projectPath . -executeMethod EjecutarPruebas.PruebaJugabilidad -pruebaFabrica -logFile prueba.log
///   Unity.exe -batchmode -projectPath . -executeMethod EjecutarPruebas.Capturas -quit -logFile capturas.log
///
/// La primera entra en Play Mode y ejecuta PruebaFabricaAmpliada (el código de salida es 0 si todo pasa).
/// La segunda renderiza vistas del nivel en Logs/CapturasNivel (carpeta ignorada por git) para revisar el aspecto.
/// </summary>
public static class EjecutarPruebas
{
    public static void PruebaJugabilidad()
    {
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    /// <summary>
    /// Construye el nivel dos veces seguidas y compara el número de objetos de cada tipo:
    /// el constructor debe partir siempre de SampleScene y no acumular duplicados.
    /// </summary>
    public static void Idempotencia()
    {
        string Contar()
        {
            EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
            return "objetos=" + Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length
                 + " enemigos=" + Object.FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None).Length
                 + " torretas=" + Object.FindObjectsByType<TorretaElectrica>(FindObjectsSortMode.None).Length
                 + " checkpoints=" + Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length
                 + " gestores=" + Object.FindObjectsByType<ObjectiveManager>(FindObjectsSortMode.None).Length
                 + " jugadores=" + Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length;
        }
        ConstructorFabricaAmpliada.Construir();
        string primera = Contar();
        ConstructorFabricaAmpliada.Construir();
        string segunda = Contar();
        Debug.Log("[IDEMPOTENCIA] primera: " + primera + " | segunda: " + segunda + " | " + (primera == segunda ? "IGUALES" : "DIFERENTES"));
    }

    public static void Capturas()
    {
        EditorSceneManager.OpenScene(ConstructorFabricaAmpliada.Escena);
        string salida = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "CapturasNivel");
        Directory.CreateDirectory(salida);

        var camGO = new GameObject("CamCaptura");
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = 60; cam.farClipPlane = 1500; cam.nearClipPlane = 0.1f;
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;

        void Foto(string nombre, Vector3 pos, Vector3 mirar)
        {
            cam.transform.position = pos; cam.transform.LookAt(mirar);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(salida, nombre + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        Foto("01_almacen", new Vector3(-18, 3.2f, 26), new Vector3(-40, 1.5f, 45));
        Foto("02_almacen_secreto", new Vector3(-50, 2.5f, 51), new Vector3(-57, 2f, 44));
        Foto("03_pasillos", new Vector3(-50, 3f, 64), new Vector3(-20, 1.5f, 66));
        Foto("04_calderas", new Vector3(-20, 3.5f, 73), new Vector3(-42, 2f, 98));
        Foto("05_laboratorio_sala1", new Vector3(17.5f, 3.2f, 50), new Vector3(30, 1.5f, 64));
        Foto("06_laboratorio_sala2", new Vector3(38, 3.2f, 43), new Vector3(50, 1, 64));
        Foto("07_muelle", new Vector3(0, 3.2f, 82), new Vector3(20, 2f, 110));
        Foto("08_pasillo_final", new Vector3(20, 3f, 101), new Vector3(20, 3f, 131));
        Foto("09_ruta_elevada", new Vector3(5, 4f, 88), new Vector3(-10, 3f, 112));
        Foto("10_acceso_hub", new Vector3(8, 3f, 52), new Vector3(-15, 2f, 64));

        // Primeros planos de los enemigos (el dron se eleva a su altura de vuelo, como haría el NavMeshAgent).
        void Retrato(string nombreObjeto, string foto, float elevar, Vector3 desde, float alturaMirada)
        {
            var go = GameObject.Find(nombreObjeto);
            if (go == null) { Debug.LogWarning("[CAPTURAS] No existe " + nombreObjeto); return; }
            go.transform.position += Vector3.up * elevar;
            Vector3 c = go.transform.position + Vector3.up * alturaMirada;
            Foto(foto, c + go.transform.TransformDirection(desde), c);
        }
        Retrato("Dron_Almacen", "11_dron_frente", 2.2f, new Vector3(1.6f, 0.6f, 2.6f), 0f);
        Retrato("Dron_Calderas", "12_dron_lado", 2.2f, new Vector3(-2.8f, 1.2f, -0.6f), 0f);
        Retrato("Centinela_Muelle", "13_centinela", 0f, new Vector3(2.4f, 1.0f, 3.6f), 1.3f);
        Retrato("Torreta_Laboratorio", "14_torreta", 0f, new Vector3(-2.6f, 1.2f, -2.8f), 1.8f);

        // Zonas de la expansión.
        Foto("15_almacen_automatizado", new Vector3(-19, 4f, -38), new Vector3(-40, 1.5f, -5));
        Foto("16_generadores", new Vector3(60, 4f, 33), new Vector3(90, 2f, 60));
        Foto("17_fundicion", new Vector3(50, 4.5f, 84), new Vector3(78, 2f, 118));
        Foto("18_pasarela_fundicion", new Vector3(101.5f, 4.6f, 99.5f), new Vector3(101.5f, 3f, 125));
        Foto("19_centro_seguridad", new Vector3(-20, 4f, 113), new Vector3(-38, 2f, 146));
        Foto("20_sector_exterior", new Vector3(20, 4.5f, 133), new Vector3(28, 2f, 175));
        Foto("21_salida_norte", new Vector3(28, 3.5f, 172), new Vector3(40, 3f, 191));

        cam.orthographic = true; cam.orthographicSize = 122; cam.aspect = 1280f / 720f;
        cam.transform.SetPositionAndRotation(new Vector3(20, 200, 75), Quaternion.Euler(90, 0, 0));
        Foto("00_planta", new Vector3(20, 200, 75), new Vector3(20, 0, 75.01f));
        Object.DestroyImmediate(camGO);
        Debug.Log("[CAPTURAS] Guardadas en " + salida);
    }
}
