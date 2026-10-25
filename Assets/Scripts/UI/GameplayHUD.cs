using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interfaz de juego discreta: integridad de R-01, objetivo actual, componentes recogidos,
/// indicación de interacción, mensajes breves, registros de mantenimiento y destello de daño.
/// Se construye por código al empezar (como VictoryScreen), así que basta con añadir el componente.
/// </summary>
public class GameplayHUD : MonoBehaviour
{
    private static readonly Color Cian = new Color(0.3f, 0.9f, 1f);
    private static readonly Color Naranja = new Color(1f, 0.6f, 0.2f);

    private Font fuente;
    private Text textoVida, textoObjetivo, textoContador, textoIndicacion, textoMensaje, textoRegistro;
    private Image[] pips;
    private Image destello;
    private GameObject panelRegistro;
    private Coroutine rutinaMensaje, rutinaRegistro, rutinaDestello;

    private PlayerHealth salud;
    private ObjectiveManager objetivos;
    private RegistroColeccionables coleccionables;

    private void Awake()
    {
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Construir();
    }

    private void Start()
    {
        salud = FindAnyObjectByType<PlayerHealth>();
        objetivos = FindAnyObjectByType<ObjectiveManager>();
        coleccionables = FindAnyObjectByType<RegistroColeccionables>();

        if (salud != null)
        {
            salud.VidaCambiada += ActualizarVida;
            salud.Danado += AlRecibirDanio;
            salud.Desactivado += AlDesactivarse;
            salud.Reaparecido += AlReaparecer;
            ActualizarVida(salud.Vida, salud.VidaMaxima);
        }
        if (objetivos != null)
        {
            objetivos.Cambio += ActualizarObjetivo;
            objetivos.ObjetivoCompletado += AlCompletarObjetivo;
            ActualizarObjetivo();
        }
        if (coleccionables != null)
        {
            coleccionables.Cambio += ActualizarContador;
            ActualizarContador();
        }
    }

    private void OnDestroy()
    {
        if (salud != null)
        {
            salud.VidaCambiada -= ActualizarVida;
            salud.Danado -= AlRecibirDanio;
            salud.Desactivado -= AlDesactivarse;
            salud.Reaparecido -= AlReaparecer;
        }
        if (objetivos != null)
        {
            objetivos.Cambio -= ActualizarObjetivo;
            objetivos.ObjetivoCompletado -= AlCompletarObjetivo;
        }
        if (coleccionables != null) coleccionables.Cambio -= ActualizarContador;
    }

    // ------------------------------------------------------------------ API

    public void MostrarIndicacion(string texto)
    {
        textoIndicacion.text = texto ?? "";
        textoIndicacion.enabled = !string.IsNullOrEmpty(texto);
    }

    public void MostrarMensaje(string texto, float duracion = 2.5f)
    {
        if (rutinaMensaje != null) StopCoroutine(rutinaMensaje);
        rutinaMensaje = StartCoroutine(Temporal(textoMensaje.gameObject, duracion, () => textoMensaje.text = texto));
    }

    public void MostrarRegistro(string titulo, string texto, float duracion = 8f)
    {
        if (rutinaRegistro != null) StopCoroutine(rutinaRegistro);
        rutinaRegistro = StartCoroutine(Temporal(panelRegistro, duracion, () => textoRegistro.text = "<b>" + titulo + "</b>\n\n" + texto));
    }

    public string ObjetivoMostrado => textoObjetivo.text;
    public string IndicacionMostrada => textoIndicacion.enabled ? textoIndicacion.text : "";

    // ------------------------------------------------------------------ Eventos

    private void ActualizarVida(int vida, int maxima)
    {
        for (int i = 0; i < pips.Length; i++)
        {
            pips[i].enabled = i < maxima;
            pips[i].color = i < vida ? Cian : new Color(0.2f, 0.25f, 0.3f, 0.8f);
        }
    }

    private void ActualizarObjetivo()
    {
        var o = objetivos.Actual;
        textoObjetivo.text = o != null ? "OBJETIVO: " + ObjectiveManager.Formatear(o) : "";
    }

    private void ActualizarContador()
    {
        textoContador.text = coleccionables.Total > 0 ? "Componentes " + coleccionables.Recogidos + "/" + coleccionables.Total : "";
    }

    private void AlCompletarObjetivo(ObjectiveManager.Objetivo o)
    {
        if (o.id != "escapar") MostrarMensaje("Objetivo completado");
    }

    private void AlRecibirDanio()
    {
        if (rutinaDestello != null) StopCoroutine(rutinaDestello);
        rutinaDestello = StartCoroutine(Destellar());
    }

    private void AlDesactivarse() => MostrarMensaje("R-01 DESACTIVADO — reiniciando en el último punto de control", 2f);
    private void AlReaparecer() => MostrarMensaje("Sistemas restaurados");

    // ------------------------------------------------------------------ Construcción

    private void Construir()
    {
        var raiz = new GameObject("HUD_Juego");
        raiz.transform.SetParent(transform, false);
        var canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var escalador = raiz.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        destello = Imagen(raiz.transform, "DestelloDanio", new Color(1f, 0f, 0f, 0f));
        Estirar(destello.rectTransform);
        destello.raycastTarget = false;

        // Esquina superior izquierda: integridad y objetivo.
        textoVida = Texto(raiz.transform, "Integridad", "INTEGRIDAD", 26, Cian, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -30), new Vector2(400, 40));
        pips = new Image[10];
        for (int i = 0; i < pips.Length; i++)
        {
            pips[i] = Imagen(raiz.transform, "Pip" + i, Cian);
            var r = pips[i].rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.sizeDelta = new Vector2(34, 16);
            r.anchoredPosition = new Vector2(40 + i * 40, -72);
        }
        textoObjetivo = Texto(raiz.transform, "Objetivo", "", 28, Color.white, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -104), new Vector2(1100, 80));

        // Esquina superior derecha: coleccionables.
        textoContador = Texto(raiz.transform, "Contador", "", 26, Naranja, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(500, 40));

        // Abajo al centro: indicación de interacción. Centro: mensajes breves.
        textoIndicacion = Texto(raiz.transform, "Indicacion", "", 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(1200, 50));
        textoIndicacion.enabled = false;
        textoMensaje = Texto(raiz.transform, "Mensaje", "", 36, Cian, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(1600, 60));
        textoMensaje.gameObject.SetActive(false);

        // Panel de registros de mantenimiento.
        var fondo = Imagen(raiz.transform, "PanelRegistro", new Color(0f, 0.05f, 0.08f, 0.85f));
        panelRegistro = fondo.gameObject;
        var rf = fondo.rectTransform;
        rf.anchorMin = rf.anchorMax = rf.pivot = new Vector2(0.5f, 0);
        rf.sizeDelta = new Vector2(1100, 260);
        rf.anchoredPosition = new Vector2(0, 220);
        textoRegistro = Texto(panelRegistro.transform, "TextoRegistro", "", 26, new Color(0.85f, 0.95f, 1f), TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040, 220));
        textoRegistro.supportRichText = true;
        textoRegistro.horizontalOverflow = HorizontalWrapMode.Wrap;
        panelRegistro.SetActive(false);
    }

    private Text Texto(Transform padre, string nombre, string contenido, int tamano, Color color, TextAnchor alineacion, Vector2 ancla, Vector2 posicion, Vector2 tam)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = r.pivot = ancla;
        r.anchoredPosition = posicion;
        r.sizeDelta = tam;
        var t = go.GetComponent<Text>();
        t.font = fuente; t.fontSize = tamano; t.color = color; t.text = contenido; t.alignment = alineacion;
        t.raycastTarget = false;
        var sombra = go.AddComponent<Shadow>();
        sombra.effectColor = new Color(0, 0, 0, 0.8f);
        return t;
    }

    private static Image Imagen(Transform padre, string nombre, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    private IEnumerator Temporal(GameObject objeto, float duracion, System.Action preparar)
    {
        preparar();
        objeto.SetActive(true);
        yield return new WaitForSeconds(duracion);
        objeto.SetActive(false);
    }

    private IEnumerator Destellar()
    {
        for (float t = 0; t < 0.45f; t += Time.deltaTime)
        {
            destello.color = new Color(1f, 0f, 0f, Mathf.Lerp(0.35f, 0f, t / 0.45f));
            yield return null;
        }
        destello.color = new Color(1f, 0f, 0f, 0f);
    }
}
