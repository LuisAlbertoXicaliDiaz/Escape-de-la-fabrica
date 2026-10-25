using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fundidos a negro entre escenas y al reiniciar. El velo sobrevive al cambio de escena y,
/// cuando la nueva escena está cargada, se aclara solo. Funciona aunque el juego esté en pausa.
/// </summary>
public class Transicion : MonoBehaviour
{
    private Image velo;
    private static Transicion actual;

    /// <summary>True mientras hay un fundido en curso (los menús ignoran la entrada).</summary>
    public static bool EnCurso => actual != null;

    /// <summary>Oscurece la pantalla, ejecuta la acción (por ejemplo, cargar una escena) y vuelve a aclarar.</summary>
    public static void FundirYEjecutar(Action accion, float duracion = 0.35f)
    {
        if (actual != null) return;
        Crear(0f).StartCoroutine(actual.Secuencia(accion, duracion));
    }

    /// <summary>Carga una escena por nombre con fundido.</summary>
    public static void IrAEscena(string nombre)
    {
        FundirYEjecutar(() => { Time.timeScale = 1f; AudioListener.pause = false; SceneManager.LoadScene(nombre); });
    }

    /// <summary>Aclara la pantalla desde negro (al empezar una escena abierta directamente).</summary>
    public static void FundidoEntrada(float duracion = 0.8f)
    {
        if (actual != null) return;
        var t = Crear(1f);
        t.StartCoroutine(t.Aclarar(duracion));
    }

    private static Transicion Crear(float alfaInicial)
    {
        var go = new GameObject("Transicion");
        DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var img = new GameObject("Velo", typeof(RectTransform), typeof(Image));
        img.transform.SetParent(go.transform, false);
        var rt = img.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        actual = go.AddComponent<Transicion>();
        actual.velo = img.GetComponent<Image>();
        actual.velo.color = new Color(0f, 0f, 0f, alfaInicial);
        return actual;
    }

    private IEnumerator Secuencia(Action accion, float duracion)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            velo.color = new Color(0f, 0f, 0f, t / duracion);
            yield return null;
        }
        velo.color = Color.black;
        accion?.Invoke();
        yield return null; // deja que la escena nueva termine de cargarse
        yield return null;
        yield return Aclarar(duracion);
    }

    private IEnumerator Aclarar(float duracion)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            velo.color = new Color(0f, 0f, 0f, 1f - t / duracion);
            yield return null;
        }
        actual = null;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (actual == this) actual = null;
    }
}
