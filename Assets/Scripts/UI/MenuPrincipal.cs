using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menú de inicio: título del juego y botones Jugar, Estilo de R-01, Opciones, Controles, Créditos y Salir.
/// La interfaz se construye por código; la escena de fondo (diorama, cámara y música) la crea
/// el constructor del editor.
/// </summary>
public class MenuPrincipal : MonoBehaviour
{
    [SerializeField] private string escenaJuego = "Nivel_FabricaAmpliada";
    [Tooltip("Animator del modelo de R-01 del decorado: se abre (sale de la bola) al empezar.")]
    [SerializeField] private Animator robot;
    [Tooltip("Apariencia del R-01 del decorado: muestra en vivo el estilo elegido.")]
    [SerializeField] private AparienciaRobot apariencia;

    private GameObject principal, opciones, controles, creditos, estilo;
    private Text parpadeo, nombreEstilo, fichaEstilo;
    private RectTransform barrido;
    private Button primerBoton;

    /// <summary>Panel visible ("principal", "opciones", "controles", "creditos" o "estilo"); lo usan las pruebas.</summary>
    public string PanelActual =>
        principal.activeSelf ? "principal" : opciones.activeSelf ? "opciones" : controles.activeSelf ? "controles" : creditos.activeSelf ? "creditos" : "estilo";

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        EstiloUI.AsegurarEventSystem();
        if (robot != null) robot.SetBool("Open_Anim", true);
        Construir();
        PresentarRobot();
        Mostrar(principal);
    }

    private void Update()
    {
        // El indicador bajo el título parpadea suavemente y una línea de escaneo recorre el panel.
        if (parpadeo != null)
            parpadeo.color = new Color(EstiloUI.Ambar.r, EstiloUI.Ambar.g, EstiloUI.Ambar.b, 0.45f + 0.4f * Mathf.Sin(Time.unscaledTime * 2.2f));
        if (barrido != null)
            barrido.anchoredPosition = new Vector2(0f, -Mathf.Repeat(Time.unscaledTime * 120f, 1080f));

        var teclado = UnityEngine.InputSystem.Keyboard.current;
        if (teclado != null && teclado.escapeKey.wasPressedThisFrame && !principal.activeSelf) Mostrar(principal);
    }

    public void Jugar()
    {
        if (Transicion.EnCurso) return;
        Transicion.IrAEscena(escenaJuego);
    }

    /// <summary>Pasa al estilo anterior (-1) o siguiente (+1) de R-01 y lo guarda.</summary>
    public void CambiarEstilo(int paso)
    {
        if (apariencia == null || apariencia.Cantidad == 0) return;
        int n = apariencia.Cantidad;
        Ajustes.Estilo = ((Mathf.Clamp(Ajustes.Estilo, 0, n - 1) + paso) % n + n) % n;
        MostrarNombreEstilo();
    }

    private void MostrarNombreEstilo()
    {
        if (nombreEstilo == null || apariencia == null || apariencia.Cantidad == 0) return;
        int i = Mathf.Clamp(Ajustes.Estilo, 0, apariencia.Cantidad - 1);
        nombreEstilo.text = apariencia.Nombre(i).ToUpperInvariant() + "\n<size=20><color=#FFFFFF88>" + (i + 1) + " / " + apariencia.Cantidad + "</color></size>";
        if (fichaEstilo != null) fichaEstilo.text = "ESTILO  <color=#FFFFFF>" + apariencia.Nombre(i).ToUpperInvariant() + "</color>";
    }

    private void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Mostrar(GameObject panel)
    {
        principal.SetActive(panel == principal);
        opciones.SetActive(panel == opciones);
        controles.SetActive(panel == controles);
        creditos.SetActive(panel == creditos);
        estilo.SetActive(panel == estilo);
        // Al volver al menú, el teclado (flechas + Enter) parte de JUGAR.
        if (panel == principal && primerBoton != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(primerBoton.gameObject);
    }

    private void Construir()
    {
        var raiz = EstiloUI.CrearCanvas(transform, "MenuPrincipal_UI", 50).transform;

        // Degradado oscuro a la izquierda para que el texto se lea sobre el diorama.
        var sombra = EstiloUI.Imagen(raiz, "Sombra", Degradado(), Color.white);
        sombra.rectTransform.anchorMin = Vector2.zero; sombra.rectTransform.anchorMax = new Vector2(0.62f, 1f);
        sombra.rectTransform.offsetMin = sombra.rectTransform.offsetMax = Vector2.zero;

        var izq = new Vector2(0f, 1f);

        // Panel de cristal a la izquierda con un filo cian y una línea de escaneo que lo recorre.
        var panel = EstiloUI.Imagen(raiz, "Panel_Lateral", null, new Color(0.02f, 0.05f, 0.08f, 0.55f));
        panel.rectTransform.anchorMin = Vector2.zero; panel.rectTransform.anchorMax = new Vector2(0f, 1f);
        panel.rectTransform.pivot = new Vector2(0f, 0.5f); panel.rectTransform.sizeDelta = new Vector2(780f, 0f); panel.rectTransform.anchoredPosition = new Vector2(50f, 0f);
        var filo = EstiloUI.Imagen(panel.transform, "Filo", null, new Color(0.3f, 0.9f, 1f, 0.6f));
        filo.rectTransform.anchorMin = new Vector2(1f, 0f); filo.rectTransform.anchorMax = Vector2.one; filo.rectTransform.pivot = new Vector2(1f, 0.5f);
        filo.rectTransform.sizeDelta = new Vector2(2f, 0f); filo.rectTransform.anchoredPosition = Vector2.zero;
        panel.gameObject.AddComponent<RectMask2D>(); // la línea de escaneo no sale del panel
        var linea = EstiloUI.Imagen(panel.transform, "Escaneo", null, new Color(0.3f, 0.9f, 1f, 0.07f));
        barrido = linea.rectTransform;
        barrido.anchorMin = new Vector2(0f, 1f); barrido.anchorMax = Vector2.one; barrido.pivot = new Vector2(0.5f, 1f); barrido.sizeDelta = new Vector2(0f, 3f);

        // Cabecera: icono, código de unidad y versión.
        var icono = EstiloUI.Imagen(raiz, "Icono", IconosHUD.Engranaje, EstiloUI.Cian);
        EstiloUI.Colocar(icono.rectTransform, izq, new Vector2(120, -96), new Vector2(34, 34));
        EstiloUI.Texto(raiz, "Pretitulo", "UNIDAD R-01  //  PROTOCOLO DE ESCAPE", 22, EstiloUI.Cian, TextAnchor.MiddleLeft,
                       izq, new Vector2(166, -96), new Vector2(700, 34), FontStyle.Bold);

        // Título en dos tonos con subrayado de marcas.
        var titulo = EstiloUI.Texto(raiz, "Titulo", "ESCAPE DE\n<color=#4CE6FF>LA FÁBRICA</color>", 116, Color.white, TextAnchor.UpperLeft,
                                    izq, new Vector2(112, -150), new Vector2(1000, 280), FontStyle.Bold);
        titulo.lineSpacing = 0.85f;
        var contorno = titulo.gameObject.AddComponent<Outline>();
        contorno.effectColor = new Color(0.3f, 0.9f, 1f, 0.22f);
        contorno.effectDistance = new Vector2(3, -3);
        var subrayado = EstiloUI.Imagen(raiz, "Linea", null, EstiloUI.Cian);
        EstiloUI.Colocar(subrayado.rectTransform, izq, new Vector2(120, -432), new Vector2(300, 4));
        for (int i = 0; i < 6; i++)
            EstiloUI.Colocar(EstiloUI.Imagen(raiz, "Marca", null, new Color(0.3f, 0.9f, 1f, 0.45f)).rectTransform, izq, new Vector2(432 + i * 16, -432), new Vector2(8, 4));
        parpadeo = EstiloUI.Texto(raiz, "Estado", "● SISTEMAS EN LÍNEA · EVACUACIÓN PENDIENTE", 19, EstiloUI.Ambar, TextAnchor.UpperLeft,
                                  izq, new Vector2(120, -450), new Vector2(640, 30));

        // Botones numerados.
        var grupo = new GameObject("Botones", typeof(RectTransform)).GetComponent<RectTransform>();
        grupo.SetParent(raiz, false);
        EstiloUI.Colocar(grupo, izq, new Vector2(120, -520), new Vector2(480, 420));
        principal = grupo.gameObject;
        float y = 0f;
        primerBoton = BotonMenu(grupo, "01", "JUGAR", Jugar, y, true); y -= 66;
        BotonMenu(grupo, "02", "ESTILO DE R-01", () => Mostrar(estilo), y); y -= 66;
        BotonMenu(grupo, "03", "OPCIONES", () => Mostrar(opciones), y); y -= 66;
        BotonMenu(grupo, "04", "CONTROLES", () => Mostrar(controles), y); y -= 66;
        BotonMenu(grupo, "05", "CRÉDITOS", () => Mostrar(creditos), y); y -= 66;
        BotonMenu(grupo, "06", "SALIR", Salir, y);

        // Ficha de la unidad (abajo a la derecha) y marcas de esquina de pantalla.
        var ficha = EstiloUI.Panel(raiz, "Ficha_R01", new Vector2(1f, 0f), new Vector2(-70, 70), new Vector2(430, 150));
        EstiloUI.Texto(ficha, "Titulo", "UNIDAD R-01", 24, EstiloUI.Cian, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(30, -20), new Vector2(380, 30), FontStyle.Bold);
        fichaEstilo = EstiloUI.Texto(ficha, "Estilo", "", 19, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(30, -56), new Vector2(380, 26));
        EstiloUI.Texto(ficha, "Pulso", "PULSO ELÉCTRICO  <color=#4CE6FF>LISTO</color>", 19, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(30, -84), new Vector2(380, 26));
        for (int i = 0; i < 5; i++)
            EstiloUI.Colocar(EstiloUI.Imagen(ficha, "Celda", IconosHUD.Bateria, EstiloUI.Cian).rectTransform, new Vector2(0f, 1f), new Vector2(30 + i * 30, -118), new Vector2(22, 22));
        EstiloUI.Texto(raiz, "Version", "BETA 0.9", 18, new Color(1f, 1f, 1f, 0.4f), TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-70, -60), new Vector2(300, 26));
        foreach (var (ancla, sx, sy) in new[] { (new Vector2(0, 1), 1, -1), (new Vector2(1, 1), -1, -1), (new Vector2(0, 0), 1, 1), (new Vector2(1, 0), -1, 1) })
        {
            EstiloUI.Colocar(EstiloUI.Imagen(raiz, "Esquina_H", null, new Color(0.3f, 0.9f, 1f, 0.5f)).rectTransform, ancla, new Vector2(30 * sx, 30 * sy), new Vector2(60, 3));
            EstiloUI.Colocar(EstiloUI.Imagen(raiz, "Esquina_V", null, new Color(0.3f, 0.9f, 1f, 0.5f)).rectTransform, ancla, new Vector2(30 * sx, 30 * sy), new Vector2(3, 60));
        }

        opciones = EstiloUI.PanelOpciones(raiz, () => Mostrar(principal), izq, new Vector2(120, -540));
        controles = EstiloUI.PanelControles(raiz, () => Mostrar(principal), izq, new Vector2(120, -470));

        var c = EstiloUI.Panel(raiz, "PanelCreditos", izq, new Vector2(120, -540), new Vector2(700, 470));
        EstiloUI.Texto(c, "Titulo", "CRÉDITOS", 40, EstiloUI.Cian, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(600, 50), FontStyle.Bold);
        EstiloUI.Texto(c, "Texto",
            "Proyecto escolar de desarrollo de videojuegos\n<b>Luis Diaz</b>\n\n" +
            "Motor: Unity 6 · Universal Render Pipeline\n" +
            "Modelos: paquetes de la Asset Store\n(Industrial Zone Modular Pack · RobotSphere)\n" +
            "Enemigos: Quaternius y Kenney (CC0)\n\n" +
            "Música y efectos generados por código",
            24, EstiloUI.TextoClaro, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(620, 280));
        EstiloUI.Boton(c, "VOLVER", () => Mostrar(principal), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(260, 64));
        creditos = c.gameObject;

        // Selector de estilo: el R-01 del decorado cambia en vivo a la derecha.
        var e = EstiloUI.Panel(raiz, "PanelEstilo", izq, new Vector2(120, -560), new Vector2(560, 300));
        EstiloUI.Texto(e, "Titulo", "ESTILO DE R-01", 36, EstiloUI.Cian, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(500, 46), FontStyle.Bold);
        EstiloUI.Boton(e, "<", () => CambiarEstilo(-1), new Vector2(0.5f, 1), new Vector2(-200, -100), new Vector2(80, 80), 34);
        EstiloUI.Boton(e, ">", () => CambiarEstilo(1), new Vector2(0.5f, 1), new Vector2(200, -100), new Vector2(80, 80), 34);
        nombreEstilo = EstiloUI.Texto(e, "Nombre", "", 30, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(300, 80), FontStyle.Bold);
        EstiloUI.Boton(e, "LISTO", () => Mostrar(principal), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(260, 64));
        estilo = e.gameObject;
        MostrarNombreEstilo();

        EstiloUI.Texto(raiz, "Pie", "Ratón para elegir · Esc para volver", 18, new Color(1, 1, 1, 0.45f), TextAnchor.LowerLeft,
                       Vector2.zero, new Vector2(120, 40), new Vector2(800, 30));
    }

    /// <summary>
    /// Botón del menú: número, texto alineado a la izquierda, barra de acento y flecha. Los estados normal,
    /// resaltado (ratón o teclado) y pulsado los anima BotonMenuAnimado.
    /// </summary>
    private Button BotonMenu(RectTransform grupo, string numero, string texto, System.Action accion, float y, bool destacado = false)
    {
        var fondo = EstiloUI.Imagen(grupo, "Boton_" + texto, IconosHUD.Panel, new Color(0.05f, 0.09f, 0.12f, 0.75f));
        fondo.type = Image.Type.Sliced;
        fondo.raycastTarget = true;
        EstiloUI.Colocar(fondo.rectTransform, new Vector2(0f, 1f), new Vector2(0, y), new Vector2(460, 56));
        var boton = fondo.gameObject.AddComponent<Button>();
        boton.transition = Selectable.Transition.None;
        boton.onClick.AddListener(() => { Sonidos.Reproducir2D(Sonidos.Pitido, 0.5f); accion?.Invoke(); });

        var acento = EstiloUI.Imagen(fondo.transform, "Acento", null, destacado ? EstiloUI.Cian : EstiloUI.Ambar);
        acento.rectTransform.anchorMin = new Vector2(0f, 0f); acento.rectTransform.anchorMax = new Vector2(0f, 1f); acento.rectTransform.pivot = new Vector2(0f, 0.5f);
        acento.rectTransform.sizeDelta = new Vector2(6f, -14f); acento.rectTransform.anchoredPosition = new Vector2(0f, 0f);

        var contenido = new GameObject("Contenido", typeof(RectTransform)).GetComponent<RectTransform>();
        contenido.SetParent(fondo.transform, false);
        EstiloUI.Estirar(contenido, 0, 0);
        EstiloUI.Texto(contenido, "Numero", numero, 18, new Color(0.3f, 0.9f, 1f, 0.7f), TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(26, 0), new Vector2(40, 40), FontStyle.Bold);
        var etiqueta = EstiloUI.Texto(contenido, "Texto", texto, destacado ? 32 : 26, destacado ? EstiloUI.Cian : EstiloUI.TextoClaro, TextAnchor.MiddleLeft,
                                      new Vector2(0f, 0.5f), new Vector2(72, 0), new Vector2(340, 50), FontStyle.Bold);
        EstiloUI.Texto(contenido, "Flecha", ">", 26, new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-20, 0), new Vector2(40, 50), FontStyle.Bold);

        var anim = fondo.gameObject.AddComponent<BotonMenuAnimado>();
        anim.Configurar(acento.rectTransform, contenido, etiqueta, fondo, destacado ? EstiloUI.Cian : EstiloUI.TextoClaro);
        return boton;
    }

    /// <summary>
    /// Presentación de R-01 en el decorado: anillo luminoso en el suelo y foco suave desde arriba.
    /// Solo se añade en tiempo de ejecución (la escena del menú y sus ajustes manuales no se tocan).
    /// </summary>
    private void PresentarRobot()
    {
        if (robot == null) return;
        Transform r = robot.transform;
        var anillo = new GameObject("Anillo_R01").AddComponent<LineRenderer>();
        anillo.transform.SetParent(transform, false);
        anillo.loop = true; anillo.useWorldSpace = true; anillo.positionCount = 48; anillo.widthMultiplier = 0.05f;
        anillo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh != null) anillo.material = new Material(sh) { color = new Color(0.3f, 0.9f, 1f, 0.8f) };
        anillo.startColor = anillo.endColor = new Color(0.3f, 0.9f, 1f, 0.8f);
        for (int i = 0; i < 48; i++)
        {
            float a = i / 48f * Mathf.PI * 2f;
            anillo.SetPosition(i, r.position + new Vector3(Mathf.Cos(a) * 1.6f, 0.03f, Mathf.Sin(a) * 1.6f));
        }
        var foco = new GameObject("Foco_R01").AddComponent<Light>();
        foco.transform.SetParent(transform, false);
        foco.transform.SetPositionAndRotation(r.position + Vector3.up * 5f, Quaternion.Euler(90f, 0f, 0f));
        foco.type = LightType.Spot; foco.spotAngle = 40f; foco.range = 9f; foco.intensity = 6f; foco.color = new Color(0.75f, 0.92f, 1f);
        foco.shadows = LightShadows.Soft;
    }

    /// <summary>Sprite con un degradado horizontal de negro opaco a transparente.</summary>
    private static Sprite Degradado()
    {
        var tex = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 64; x++)
        {
            float k = x / 63f;
            tex.SetPixel(x, 0, new Color(0.01f, 0.02f, 0.04f, Mathf.Lerp(0.85f, 0f, k * k)));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 64, 1), new Vector2(0.5f, 0.5f));
    }
}
