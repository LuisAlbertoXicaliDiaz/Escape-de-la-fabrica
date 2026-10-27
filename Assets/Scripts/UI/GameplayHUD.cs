using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interfaz de juego: integridad (celdas de batería), objetivo actual con barra de progreso,
/// componentes recogidos, recarga del pulso, indicación de interacción, mensajes, registros,
/// ayuda de controles al empezar y viñeta de daño.
/// Se construye por código al empezar (como VictoryScreen) con los iconos de IconosHUD.
/// </summary>
public class GameplayHUD : MonoBehaviour
{
    private static readonly Color Cian = new Color(0.3f, 0.9f, 1f);
    private static readonly Color Ambar = new Color(1f, 0.68f, 0.2f);
    private static readonly Color Fondo = new Color(0.03f, 0.06f, 0.09f, 0.78f);
    private static readonly Color CeldaVacia = new Color(0.25f, 0.32f, 0.38f, 0.6f);
    private const int MaxCeldas = 10;

    [SerializeField] private float duracionAyudaControles = 12f;

    /// <summary>Tipo de mensaje: cambia el color, el icono y el acento de la banda central.</summary>
    public enum TipoMensaje { Info, Exito, Aviso, Peligro }

    private static readonly Color Verde = new Color(0.45f, 1f, 0.55f);
    private static readonly Color Rojo = new Color(1f, 0.38f, 0.32f);

    private Font fuente;
    private Text textoObjetivo, textoContador, textoIndicacion, textoMensaje, textoRegistro, textoPulso, textoOpcional, textoDerrota;
    private GameObject panelOpcional;
    private Image[] celdas;
    private Image vineta, barraObjetivo, fondoBarraObjetivo, barraPulso, iconoPulso, iconoMensaje, acentoMensaje;
    private GameObject panelIndicacion, panelMensaje, panelRegistro, panelAyuda, pantallaDerrota;
    private RectTransform rtEstado, rtOpcional, rtMensaje, rtIndicacion, rtRegistro;
    private Coroutine rutinaMensaje, rutinaRegistro, rutinaDestello;

    /// <summary>Tipo del último mensaje mostrado (lo usan las pruebas).</summary>
    public TipoMensaje UltimoTipo { get; private set; }
    public string MensajeMostrado => panelMensaje.activeSelf ? textoMensaje.text : "";
    public bool DerrotaVisible => pantallaDerrota.activeSelf;

    private PlayerHealth salud;
    private ObjectiveManager objetivos;
    private RegistroColeccionables coleccionables;
    private ElectricPulse pulso;

    public string ObjetivoMostrado => textoObjetivo.text;
    public string OpcionalMostrado => panelOpcional.activeSelf ? textoOpcional.text : "";
    public string IndicacionMostrada => panelIndicacion.activeSelf ? textoIndicacion.text : "";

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
        pulso = FindAnyObjectByType<ElectricPulse>();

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
        StartCoroutine(OcultarAyuda());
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

    private void Update()
    {
        if (pulso == null) return;
        float p = pulso.isActiveAndEnabled ? pulso.ProgresoRecarga : 0f;
        barraPulso.fillAmount = p;
        bool listo = p >= 1f;
        barraPulso.color = listo ? Cian : new Color(0.3f, 0.6f, 0.75f);
        iconoPulso.color = listo ? Cian : new Color(0.35f, 0.45f, 0.5f);
        textoPulso.text = listo ? "PULSO  [E]" : "RECARGANDO";
    }

    // ------------------------------------------------------------------ API

    public void MostrarIndicacion(string texto)
    {
        bool hay = !string.IsNullOrEmpty(texto);
        panelIndicacion.SetActive(hay);
        // El texto llega como "F — Acción": la tecla va en su propio recuadro.
        textoIndicacion.text = hay && texto.StartsWith("F — ") ? texto.Substring(4) : texto ?? "";
        if (!hay) return;
        // El recuadro se ajusta al texto (hasta dos líneas) para que nunca quede cortado.
        float ancho = Mathf.Clamp(textoIndicacion.preferredWidth + 4f, 200f, 860f);
        Ajustar(textoIndicacion, ancho);
        rtIndicacion.sizeDelta = new Vector2(ancho + 100f, Mathf.Max(64f, textoIndicacion.rectTransform.sizeDelta.y + 18f));
    }

    public void MostrarMensaje(string texto, float duracion = 2.5f) => MostrarMensaje(texto, duracion, Clasificar(texto));

    public void MostrarMensaje(string texto, float duracion, TipoMensaje tipo)
    {
        if (rutinaMensaje != null) StopCoroutine(rutinaMensaje);
        rutinaMensaje = StartCoroutine(Temporal(panelMensaje, duracion, () =>
        {
            UltimoTipo = tipo;
            Color c = ColorTipo(tipo);
            textoMensaje.text = texto;
            textoMensaje.color = tipo == TipoMensaje.Info ? Color.white : c;
            iconoMensaje.sprite = tipo == TipoMensaje.Exito ? IconosHUD.Check : tipo == TipoMensaje.Info ? IconosHUD.Rombo : IconosHUD.Aviso;
            iconoMensaje.color = c;
            acentoMensaje.color = c;
            float ancho = Mathf.Clamp(textoMensaje.preferredWidth + 4f, 240f, 1040f);
            Ajustar(textoMensaje, ancho);
            rtMensaje.sizeDelta = new Vector2(ancho + 110f, Mathf.Max(64f, textoMensaje.rectTransform.sizeDelta.y + 22f));
        }));
    }

    public void MostrarRegistro(string titulo, string texto, float duracion = 9f)
    {
        if (rutinaRegistro != null) StopCoroutine(rutinaRegistro);
        rutinaRegistro = StartCoroutine(Temporal(panelRegistro, duracion, () =>
        {
            textoRegistro.text = "<color=#4CE6FF><b>" + titulo.ToUpperInvariant() + "</b></color>\n\n" + texto;
            Ajustar(textoRegistro, 1020f);
            rtRegistro.sizeDelta = new Vector2(1100f, textoRegistro.rectTransform.sizeDelta.y + 44f);
        }));
    }

    /// <summary>Tipo deducido del texto, para que los mensajes existentes tengan su color sin cambiar a quien los envía.</summary>
    public static TipoMensaje Clasificar(string texto)
    {
        string t = (texto ?? "").ToLowerInvariant();
        if (t.Contains("r-01 desactivado") || t.Contains("intruso") || t.Contains("sobrecargado") || t.Contains("peligro"))
            return TipoMensaje.Peligro;
        if (t.Contains("bloquead") || t.Contains("necesitas") || t.Contains("sin energía") || t.Contains("acércate") || t.Contains("escudo") || t.StartsWith("sin "))
            return TipoMensaje.Aviso;
        if (t.Contains("completado") || t.Contains("concedido") || t.Contains("reactivad") || t.Contains("abierto") || t.Contains("restaurad")
            || t.Contains("punto de control") || t.Contains("apagado") || t.Contains("en marcha") || t.Contains("descubierto") || t.Contains("al máximo")
            || t.Contains("desactivado") || t.Contains("cancelada"))
            return TipoMensaje.Exito;
        return TipoMensaje.Info;
    }

    private static Color ColorTipo(TipoMensaje tipo) =>
        tipo == TipoMensaje.Exito ? Verde : tipo == TipoMensaje.Aviso ? Ambar : tipo == TipoMensaje.Peligro ? Rojo : Cian;

    /// <summary>Fija el ancho de un texto y le da el alto que necesita con ese ancho (ajuste de línea).</summary>
    private static void Ajustar(Text t, float ancho)
    {
        t.rectTransform.sizeDelta = new Vector2(ancho, 40f);
        t.rectTransform.sizeDelta = new Vector2(ancho, Mathf.Ceil(t.preferredHeight) + 2f);
    }

    // ------------------------------------------------------------------ Eventos

    private void ActualizarVida(int vida, int maxima)
    {
        for (int i = 0; i < celdas.Length; i++)
        {
            celdas[i].gameObject.SetActive(i < maxima);
            celdas[i].color = i < vida ? (vida <= 1 ? new Color(1f, 0.35f, 0.25f) : Cian) : CeldaVacia;
        }
    }

    private void ActualizarObjetivo()
    {
        var o = objetivos.Actual;
        textoObjetivo.text = o != null ? o.descripcion : "";
        bool conBarra = o != null && o.requerido > 1;
        fondoBarraObjetivo.gameObject.SetActive(conBarra);
        if (conBarra) barraObjetivo.fillAmount = o.progreso / (float)o.requerido;
        if (conBarra) textoObjetivo.text += "   " + o.progreso + "/" + o.requerido;

        var opcional = objetivos.OpcionalActual;
        panelOpcional.SetActive(opcional != null);
        if (opcional != null) textoOpcional.text = ObjectiveManager.Formatear(opcional);
        Recolocar();
    }

    /// <summary>
    /// El panel de objetivo crece con el texto (varias líneas) y la barra y el panel opcional se colocan debajo,
    /// así ningún objetivo largo queda cortado.
    /// </summary>
    private void Recolocar()
    {
        Ajustar(textoObjetivo, 512f);
        float alto = textoObjetivo.rectTransform.sizeDelta.y;
        bool conBarra = fondoBarraObjetivo.gameObject.activeSelf;
        fondoBarraObjetivo.rectTransform.anchoredPosition = new Vector2(24, -124 - alto - 8);
        float altoPanel = 124 + alto + (conBarra ? 34 : 18);
        rtEstado.sizeDelta = new Vector2(560, altoPanel);
        Ajustar(textoOpcional, 512f);
        rtOpcional.sizeDelta = new Vector2(560, 46 + textoOpcional.rectTransform.sizeDelta.y);
        rtOpcional.anchoredPosition = new Vector2(32, -28 - altoPanel - 12);
    }

    private void ActualizarContador()
    {
        textoContador.text = coleccionables.Total > 0 ? coleccionables.Recogidos + " / " + coleccionables.Total : "";
    }

    private void AlCompletarObjetivo(ObjectiveManager.Objetivo o)
    {
        if (o.id != "escapar") MostrarMensaje("OBJETIVO COMPLETADO");
    }

    private void AlRecibirDanio()
    {
        if (rutinaDestello != null) StopCoroutine(rutinaDestello);
        rutinaDestello = StartCoroutine(Destellar());
    }

    private void AlDesactivarse()
    {
        // Pantalla de derrota breve: R-01 vuelve solo al último punto de control.
        pantallaDerrota.SetActive(true);
        if (panelMensaje.activeSelf) panelMensaje.SetActive(false);
    }

    private void AlReaparecer()
    {
        pantallaDerrota.SetActive(false);
        MostrarMensaje("Sistemas restaurados", 2.5f, TipoMensaje.Exito);
    }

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
        Transform r = raiz.transform;

        vineta = Imagen(r, "VinetaDanio", IconosHUD.Vineta, new Color(1f, 0f, 0f, 0f));
        Estirar(vineta.rectTransform);

        // --- Panel superior izquierdo: integridad + objetivo ---
        var panelEstado = Panel(r, "PanelEstado", new Vector2(0, 1), new Vector2(32, -28), new Vector2(560, 172));
        rtEstado = panelEstado;
        Acento(panelEstado.transform, Cian);
        Texto(panelEstado.transform, "Titulo", "R-01  ·  INTEGRIDAD", 22, Cian, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(24, -14), new Vector2(400, 30), FontStyle.Bold);
        celdas = new Image[MaxCeldas];
        for (int i = 0; i < MaxCeldas; i++)
        {
            celdas[i] = Imagen(panelEstado.transform, "Celda" + i, IconosHUD.Bateria, Cian);
            Colocar(celdas[i].rectTransform, new Vector2(0, 1), new Vector2(24 + i * 30, -50), new Vector2(22, 38));
        }
        var rombo = Imagen(panelEstado.transform, "IconoObjetivo", IconosHUD.Rombo, Ambar);
        Colocar(rombo.rectTransform, new Vector2(0, 1), new Vector2(24, -102), new Vector2(18, 18));
        Texto(panelEstado.transform, "TituloObjetivo", "OBJETIVO", 18, Ambar, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(50, -100), new Vector2(300, 24), FontStyle.Bold);
        textoObjetivo = Texto(panelEstado.transform, "Objetivo", "", 22, Color.white, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(24, -124), new Vector2(520, 30));
        textoObjetivo.horizontalOverflow = HorizontalWrapMode.Wrap;
        fondoBarraObjetivo = Imagen(panelEstado.transform, "FondoBarraObjetivo", IconosHUD.Panel, new Color(1, 1, 1, 0.12f));
        fondoBarraObjetivo.type = Image.Type.Sliced;
        Colocar(fondoBarraObjetivo.rectTransform, new Vector2(0, 1), new Vector2(24, -156), new Vector2(512, 8));
        barraObjetivo = Imagen(fondoBarraObjetivo.transform, "Barra", IconosHUD.Panel, Ambar);

        // Objetivo opcional (solo visible cuando hay uno descubierto).
        var po = Panel(r, "PanelOpcional", new Vector2(0, 1), new Vector2(32, -208), new Vector2(560, 64));
        rtOpcional = po;
        panelOpcional = po.gameObject;
        Acento(po.transform, Cian);
        var romboOpcional = Imagen(po.transform, "IconoOpcional", IconosHUD.Rombo, Cian);
        Colocar(romboOpcional.rectTransform, new Vector2(0, 1), new Vector2(24, -12), new Vector2(14, 14));
        Texto(po.transform, "TituloOpcional", "OPCIONAL", 15, Cian, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(46, -9), new Vector2(200, 20), FontStyle.Bold);
        textoOpcional = Texto(po.transform, "Opcional", "", 19, new Color(0.85f, 0.95f, 1f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(24, -32), new Vector2(520, 28));
        textoOpcional.horizontalOverflow = HorizontalWrapMode.Wrap;
        panelOpcional.SetActive(false);
        barraObjetivo.type = Image.Type.Filled; barraObjetivo.fillMethod = Image.FillMethod.Horizontal;
        Estirar(barraObjetivo.rectTransform);

        // --- Panel superior derecho: componentes y pulso ---
        var panelDerecho = Panel(r, "PanelRecursos", new Vector2(1, 1), new Vector2(-32, -28), new Vector2(300, 112));
        Acento(panelDerecho.transform, Ambar);
        var engranaje = Imagen(panelDerecho.transform, "IconoComponentes", IconosHUD.Engranaje, Ambar);
        Colocar(engranaje.rectTransform, new Vector2(0, 1), new Vector2(22, -14), new Vector2(34, 34));
        Texto(panelDerecho.transform, "TituloComponentes", "COMPONENTES", 16, Ambar, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(66, -12), new Vector2(200, 22), FontStyle.Bold);
        textoContador = Texto(panelDerecho.transform, "Contador", "", 22, Color.white, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(66, -32), new Vector2(200, 28));
        iconoPulso = Imagen(panelDerecho.transform, "IconoPulso", IconosHUD.Rayo, Cian);
        Colocar(iconoPulso.rectTransform, new Vector2(0, 1), new Vector2(22, -62), new Vector2(34, 34));
        textoPulso = Texto(panelDerecho.transform, "TextoPulso", "PULSO  [E]", 16, Cian, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(66, -62), new Vector2(200, 22), FontStyle.Bold);
        var fondoPulso = Imagen(panelDerecho.transform, "FondoPulso", IconosHUD.Panel, new Color(1, 1, 1, 0.12f));
        fondoPulso.type = Image.Type.Sliced;
        Colocar(fondoPulso.rectTransform, new Vector2(0, 1), new Vector2(66, -88), new Vector2(206, 8));
        barraPulso = Imagen(fondoPulso.transform, "Barra", IconosHUD.Panel, Cian);
        barraPulso.type = Image.Type.Filled; barraPulso.fillMethod = Image.FillMethod.Horizontal;
        Estirar(barraPulso.rectTransform);

        // --- Indicación de interacción: recuadro de tecla + acción ---
        rtIndicacion = Panel(r, "PanelIndicacion", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(760, 64));
        panelIndicacion = rtIndicacion.gameObject;
        var tecla = Imagen(panelIndicacion.transform, "Tecla", IconosHUD.Marco, Cian);
        tecla.type = Image.Type.Sliced;
        Colocar(tecla.rectTransform, new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(46, 46));
        Texto(tecla.transform, "Letra", "F", 26, Cian, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 46), FontStyle.Bold);
        textoIndicacion = Texto(panelIndicacion.transform, "Accion", "", 26, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(78, 0), new Vector2(670, 50));
        textoIndicacion.horizontalOverflow = HorizontalWrapMode.Wrap;
        panelIndicacion.SetActive(false);

        // --- Mensajes breves (banda central): icono y color según el tipo (información, logro, aviso, peligro) ---
        rtMensaje = Panel(r, "PanelMensaje", new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1100, 64));
        panelMensaje = rtMensaje.gameObject;
        acentoMensaje = Imagen(rtMensaje, "Acento", IconosHUD.Panel, Cian);
        acentoMensaje.type = Image.Type.Sliced;
        acentoMensaje.rectTransform.anchorMin = new Vector2(0, 0); acentoMensaje.rectTransform.anchorMax = new Vector2(1, 0);
        acentoMensaje.rectTransform.pivot = new Vector2(0.5f, 0); acentoMensaje.rectTransform.sizeDelta = new Vector2(-24, 4); acentoMensaje.rectTransform.anchoredPosition = new Vector2(0, 5);
        iconoMensaje = Imagen(rtMensaje, "Icono", IconosHUD.Rombo, Cian);
        Colocar(iconoMensaje.rectTransform, new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(34, 34));
        textoMensaje = Texto(rtMensaje, "Mensaje", "", 28, Cian, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(22, 0), new Vector2(1000, 56), FontStyle.Bold);
        textoMensaje.horizontalOverflow = HorizontalWrapMode.Wrap;
        panelMensaje.SetActive(false);

        // --- Registros de mantenimiento ---
        rtRegistro = Panel(r, "PanelRegistro", new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(1100, 270));
        Acento(rtRegistro, Cian);
        panelRegistro = rtRegistro.gameObject;
        textoRegistro = Texto(rtRegistro, "TextoRegistro", "", 24, new Color(0.85f, 0.95f, 1f), TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(10, 0), new Vector2(1020, 230));
        textoRegistro.supportRichText = true;
        textoRegistro.horizontalOverflow = HorizontalWrapMode.Wrap;
        panelRegistro.SetActive(false);

        // --- Pantalla de derrota (mientras R-01 se reinicia) ---
        var derrota = Imagen(r, "PantallaDerrota", null, new Color(0.08f, 0f, 0f, 0.55f));
        Estirar(derrota.rectTransform);
        pantallaDerrota = derrota.gameObject;
        var iconoDerrota = Imagen(derrota.transform, "Icono", IconosHUD.Aviso, Rojo);
        Colocar(iconoDerrota.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(84, 84));
        textoDerrota = Texto(derrota.transform, "Titulo", "R-01 DESACTIVADO", 72, Rojo, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1400, 90), FontStyle.Bold);
        Texto(derrota.transform, "Subtitulo", "Reiniciando en el último punto de control…", 28, new Color(1f, 0.85f, 0.8f), TextAnchor.MiddleCenter,
              new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(1400, 40));
        pantallaDerrota.SetActive(false);

        // --- Ayuda de controles (desaparece sola) ---
        var pa = Panel(r, "PanelAyuda", new Vector2(0, 0), new Vector2(32, 32), new Vector2(560, 150));
        panelAyuda = pa.gameObject;
        var ayuda = Texto(pa.transform, "Controles",
            "<b><color=#4CE6FF>CONTROLES</color></b>\nWASD  mover    ·    Espacio  saltar    ·    Shift  rodar\nE  pulso eléctrico    ·    F  interactuar\nRatón  cámara    ·    " + (FindAnyObjectByType<MenuPausa>() != null ? "Esc / P  pausa" : "Esc  liberar cursor"),
            19, new Color(0.88f, 0.95f, 1f), TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(8, 0), new Vector2(520, 130));
        ayuda.supportRichText = true;
    }

    private RectTransform Panel(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        var img = Imagen(padre, nombre, IconosHUD.Panel, Fondo);
        img.type = Image.Type.Sliced;
        Colocar(img.rectTransform, ancla, pos, tam);
        return img.rectTransform;
    }

    /// <summary>Barra de color en el borde izquierdo del panel.</summary>
    private void Acento(Transform panel, Color color)
    {
        var a = Imagen(panel, "Acento", IconosHUD.Panel, color);
        a.type = Image.Type.Sliced;
        var rt = a.rectTransform;
        rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
        rt.sizeDelta = new Vector2(5, -20); rt.anchoredPosition = new Vector2(6, 0);
    }

    private Text Texto(Transform padre, string nombre, string contenido, int tamano, Color color, TextAnchor alineacion,
                       Vector2 ancla, Vector2 posicion, Vector2 tam, FontStyle estilo = FontStyle.Normal)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        Colocar(go.GetComponent<RectTransform>(), ancla, posicion, tam);
        var t = go.GetComponent<Text>();
        t.font = fuente; t.fontSize = tamano; t.color = color; t.text = contenido; t.alignment = alineacion; t.fontStyle = estilo;
        t.raycastTarget = false;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow; // nunca se recorta: los paneles se ajustan al alto del texto
        var sombra = go.AddComponent<Shadow>();
        sombra.effectColor = new Color(0, 0, 0, 0.7f);
        return t;
    }

    private static Image Imagen(Transform padre, string nombre, Sprite sprite, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static void Colocar(RectTransform rt, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = ancla;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private IEnumerator Temporal(GameObject objeto, float duracion, System.Action preparar)
    {
        preparar();
        objeto.SetActive(true);
        yield return new WaitForSeconds(duracion);
        objeto.SetActive(false);
    }

    private IEnumerator OcultarAyuda()
    {
        yield return new WaitForSeconds(duracionAyudaControles);
        panelAyuda.SetActive(false);
    }

    private IEnumerator Destellar()
    {
        for (float t = 0; t < 0.6f; t += Time.deltaTime)
        {
            vineta.color = new Color(1f, 0.1f, 0.05f, Mathf.Lerp(0.85f, 0f, t / 0.6f));
            yield return null;
        }
        vineta.color = new Color(1f, 0f, 0f, 0f);
    }
}
