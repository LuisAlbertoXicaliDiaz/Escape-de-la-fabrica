using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Piezas de interfaz con el estilo del juego (paneles oscuros redondeados con acento cian),
/// compartidas por el menú principal, el menú de pausa y sus paneles de opciones y controles.
/// </summary>
public static class EstiloUI
{
    public static readonly Color Cian = new Color(0.3f, 0.9f, 1f);
    public static readonly Color Ambar = new Color(1f, 0.68f, 0.2f);
    public static readonly Color Verde = new Color(0.45f, 1f, 0.55f);
    public static readonly Color Violeta = new Color(0.72f, 0.5f, 1f);
    public static readonly Color Rojo = new Color(1f, 0.38f, 0.32f);
    public static readonly Color Fondo = new Color(0.03f, 0.06f, 0.09f, 0.88f);
    public static readonly Color FondoBoton = new Color(0.07f, 0.12f, 0.16f, 0.95f);
    public static readonly Color TextoClaro = new Color(0.88f, 0.95f, 1f);

    static Font fuente;
    public static Font Fuente => fuente != null ? fuente : (fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

    /// <summary>Los botones necesitan un EventSystem con el módulo del Input System.</summary>
    public static void AsegurarEventSystem()
    {
        if (EventSystem.current != null || UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    public static Canvas CrearCanvas(Transform padre, string nombre, int orden)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = orden;
        var esc = go.AddComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        esc.referenceResolution = new Vector2(1920f, 1080f);
        esc.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Panel(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color? color = null, bool acento = true)
    {
        var img = Imagen(padre, nombre, IconosHUD.Panel, color ?? Fondo);
        img.type = Image.Type.Sliced;
        Colocar(img.rectTransform, ancla, pos, tam);
        if (acento)
        {
            var a = Imagen(img.transform, "Acento", IconosHUD.Panel, Cian);
            a.type = Image.Type.Sliced;
            var rt = a.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
            rt.sizeDelta = new Vector2(5, -24); rt.anchoredPosition = new Vector2(8, 0);
        }
        return img.rectTransform;
    }

    public static Text Texto(Transform padre, string nombre, string contenido, int tamano, Color color, TextAnchor alineacion,
                             Vector2 ancla, Vector2 pos, Vector2 tam, FontStyle estilo = FontStyle.Normal)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        Colocar(go.GetComponent<RectTransform>(), ancla, pos, tam);
        var t = go.GetComponent<Text>();
        t.font = Fuente; t.fontSize = tamano; t.color = color; t.text = contenido; t.alignment = alineacion; t.fontStyle = estilo;
        t.supportRichText = true; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        go.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.75f);
        return t;
    }

    public static Image Imagen(Transform padre, string nombre, Sprite sprite, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite; img.color = color; img.raycastTarget = false;
        return img;
    }

    /// <summary>Botón con fondo oscuro que se ilumina en cian al pasar el ratón o seleccionarlo.</summary>
    public static Button Boton(Transform padre, string texto, Action accion, Vector2 ancla, Vector2 pos, Vector2 tam, int tamanoTexto = 30)
    {
        var img = Imagen(padre, "Boton_" + texto, IconosHUD.Panel, Color.white);
        img.type = Image.Type.Sliced;
        img.raycastTarget = true;
        Colocar(img.rectTransform, ancla, pos, tam);
        var b = img.gameObject.AddComponent<Button>();
        var c = b.colors;
        c.normalColor = FondoBoton;
        c.highlightedColor = new Color(0.12f, 0.42f, 0.5f, 1f);
        c.selectedColor = new Color(0.1f, 0.32f, 0.4f, 1f);
        c.pressedColor = new Color(0.3f, 0.9f, 1f, 1f);
        c.fadeDuration = 0.08f;
        b.colors = c;
        b.onClick.AddListener(() => { Sonidos.Reproducir2D(Sonidos.Pitido, 0.5f); accion?.Invoke(); });
        var t = Texto(img.transform, "Texto", texto, tamanoTexto, TextoClaro, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, tam, FontStyle.Bold);
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        return b;
    }

    /// <summary>Deslizador con etiqueta y porcentaje.</summary>
    public static Slider Deslizador(Transform padre, string etiqueta, float valor, float min, float max, Action<float> alCambiar, Vector2 pos)
    {
        var raiz = new GameObject("Deslizador_" + etiqueta, typeof(RectTransform)).GetComponent<RectTransform>();
        raiz.SetParent(padre, false);
        Colocar(raiz, new Vector2(0.5f, 1f), pos, new Vector2(620, 60));
        Texto(raiz, "Etiqueta", etiqueta, 24, TextoClaro, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), Vector2.zero, new Vector2(220, 40));
        var valorTxt = Texto(raiz, "Valor", "", 22, Cian, TextAnchor.MiddleRight, new Vector2(1, 0.5f), Vector2.zero, new Vector2(90, 40));

        var zona = new GameObject("Slider", typeof(RectTransform)).GetComponent<RectTransform>();
        zona.SetParent(raiz, false);
        Colocar(zona, new Vector2(0, 0.5f), new Vector2(230, 0), new Vector2(290, 28));
        var fondo = Imagen(zona, "Fondo", IconosHUD.Panel, new Color(1, 1, 1, 0.12f));
        fondo.type = Image.Type.Sliced; Estirar(fondo.rectTransform, 0, 8);
        var area = new GameObject("Area", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(zona, false); Estirar(area, 0, 8);
        var relleno = Imagen(area, "Relleno", IconosHUD.Panel, Cian);
        relleno.type = Image.Type.Sliced; Estirar(relleno.rectTransform, 0, 0);
        var areaMango = new GameObject("AreaMango", typeof(RectTransform)).GetComponent<RectTransform>();
        areaMango.SetParent(zona, false); Estirar(areaMango, 10, 0);
        var mango = Imagen(areaMango, "Mango", IconosHUD.Rombo, Color.white);
        mango.raycastTarget = true;
        mango.rectTransform.sizeDelta = new Vector2(28, 28);

        var s = zona.gameObject.AddComponent<Slider>();
        s.fillRect = relleno.rectTransform;
        s.handleRect = mango.rectTransform;
        s.targetGraphic = mango;
        s.minValue = min; s.maxValue = max; s.value = valor;
        void Mostrar(float v) => valorTxt.text = Mathf.RoundToInt((v - min) / (max - min) * 100f) + "%";
        Mostrar(valor);
        s.onValueChanged.AddListener(v => { Mostrar(v); alCambiar?.Invoke(v); });
        return s;
    }

    /// <summary>Panel de opciones (volumen de música, efectos y sensibilidad), ligado a Ajustes.</summary>
    public static GameObject PanelOpciones(Transform padre, Action alVolver, Vector2 ancla, Vector2 pos)
    {
        var p = Panel(padre, "PanelOpciones", ancla, pos, new Vector2(700, 470));
        Texto(p, "Titulo", "OPCIONES", 40, Cian, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(600, 50), FontStyle.Bold);
        Deslizador(p, "Música", Ajustes.VolumenMusica, 0f, 1f, v => Ajustes.VolumenMusica = v, new Vector2(0, -110));
        Deslizador(p, "Efectos", Ajustes.VolumenEfectos, 0f, 1f, v => Ajustes.VolumenEfectos = v, new Vector2(0, -190));
        Deslizador(p, "Sensibilidad", Ajustes.Sensibilidad, 0.3f, 2f, v => Ajustes.Sensibilidad = v, new Vector2(0, -270));
        Boton(p, "VOLVER", alVolver, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(260, 64));
        return p.gameObject;
    }

    /// <summary>Panel con la tabla de controles.</summary>
    public static GameObject PanelControles(Transform padre, Action alVolver, Vector2 ancla, Vector2 pos)
    {
        var p = Panel(padre, "PanelControles", ancla, pos, new Vector2(700, 560));
        Texto(p, "Titulo", "CONTROLES", 40, Cian, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(600, 50), FontStyle.Bold);
        string[,] filas =
        {
            { "W A S D", "Moverse" }, { "Shift", "Rodar en bola (sprint)" }, { "Espacio", "Saltar" },
            { "E", "Pulso eléctrico" }, { "F", "Interactuar" }, { "Ratón", "Girar la cámara" },
            { "Esc / P", "Pausa" }, { "R / N", "Al ganar: reiniciar / siguiente nivel" },
        };
        for (int i = 0; i < filas.GetLength(0); i++)
        {
            Texto(p, "Tecla", filas[i, 0], 24, Ambar, TextAnchor.MiddleRight, new Vector2(0.5f, 1), new Vector2(-130, -100 - i * 44), new Vector2(220, 40), FontStyle.Bold);
            Texto(p, "Accion", filas[i, 1], 24, TextoClaro, TextAnchor.MiddleLeft, new Vector2(0.5f, 1), new Vector2(150, -100 - i * 44), new Vector2(320, 40));
        }
        Boton(p, "VOLVER", alVolver, new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(260, 64));
        return p.gameObject;
    }

    public static void Colocar(RectTransform rt, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = ancla;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
    }

    public static void Estirar(RectTransform rt, float margenX, float margenY)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margenX, margenY); rt.offsetMax = new Vector2(-margenX, -margenY);
    }
}
