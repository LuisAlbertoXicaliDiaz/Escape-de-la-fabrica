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

        cam.orthographic = true; cam.orthographicSize = 75; cam.aspect = 1280f / 720f;
        cam.transform.SetPositionAndRotation(new Vector3(0, 150, 65), Quaternion.Euler(90, 0, 0));
        Foto("00_planta", new Vector3(0, 150, 65), new Vector3(0, 0, 65.01f));
        Object.DestroyImmediate(camGO);
        Debug.Log("[CAPTURAS] Guardadas en " + salida);
    }
}
