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
    private Text parpadeo, nombreEstilo;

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
        Mostrar(principal);
    }

    private void Update()
    {
        // El indicador bajo el título parpadea suavemente.
        if (parpadeo != null)
            parpadeo.color = new Color(EstiloUI.Ambar.r, EstiloUI.Ambar.g, EstiloUI.Ambar.b, 0.45f + 0.4f * Mathf.Sin(Time.unscaledTime * 2.2f));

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
    }

    private void Construir()
    {
        var raiz = EstiloUI.CrearCanvas(transform, "MenuPrincipal_UI", 50).transform;

        // Degradado oscuro a la izquierda para que el texto se lea sobre el diorama.
        var sombra = EstiloUI.Imagen(raiz, "Sombra", Degradado(), Color.white);
        sombra.rectTransform.anchorMin = Vector2.zero; sombra.rectTransform.anchorMax = new Vector2(0.62f, 1f);
        sombra.rectTransform.offsetMin = sombra.rectTransform.offsetMax = Vector2.zero;

        var izq = new Vector2(0f, 1f);
        EstiloUI.Texto(raiz, "Pretitulo", "UNIDAD R-01 · PROTOCOLO DE ESCAPE", 24, EstiloUI.Cian, TextAnchor.UpperLeft,
                       izq, new Vector2(120, -150), new Vector2(900, 40), FontStyle.Bold);
        var titulo = EstiloUI.Texto(raiz, "Titulo", "ESCAPE DE\nLA FÁBRICA", 118, Color.white, TextAnchor.UpperLeft,
                                    izq, new Vector2(112, -190), new Vector2(1000, 280), FontStyle.Bold);
        titulo.lineSpacing = 0.85f;
        var contorno = titulo.gameObject.AddComponent<Outline>();
        contorno.effectColor = new Color(0.3f, 0.9f, 1f, 0.25f);
        contorno.effectDistance = new Vector2(3, -3);
        var linea = EstiloUI.Imagen(raiz, "Linea", null, EstiloUI.Cian);
        EstiloUI.Colocar(linea.rectTransform, izq, new Vector2(120, -478), new Vector2(380, 4));
        parpadeo = EstiloUI.Texto(raiz, "Estado", "● SISTEMAS EN LÍNEA", 20, EstiloUI.Ambar, TextAnchor.UpperLeft,
                                  izq, new Vector2(120, -496), new Vector2(600, 30));

        // Botones.
        var grupo = new GameObject("Botones", typeof(RectTransform)).GetComponent<RectTransform>();
        grupo.SetParent(raiz, false);
        EstiloUI.Colocar(grupo, izq, new Vector2(120, -545), new Vector2(420, 420));
        principal = grupo.gameObject;
        var tam = new Vector2(400, 56);
        float y = 0f;
        var jugar = EstiloUI.Boton(grupo, "JUGAR", Jugar, izq, new Vector2(0, y), tam, 34); y -= 68;
        jugar.GetComponentInChildren<Text>().color = EstiloUI.Cian;
        EstiloUI.Boton(grupo, "ESTILO DE R-01", () => Mostrar(estilo), izq, new Vector2(0, y), tam); y -= 68;
        EstiloUI.Boton(grupo, "OPCIONES", () => Mostrar(opciones), izq, new Vector2(0, y), tam); y -= 68;
        EstiloUI.Boton(grupo, "CONTROLES", () => Mostrar(controles), izq, new Vector2(0, y), tam); y -= 68;
        EstiloUI.Boton(grupo, "CRÉDITOS", () => Mostrar(creditos), izq, new Vector2(0, y), tam); y -= 68;
        EstiloUI.Boton(grupo, "SALIR", Salir, izq, new Vector2(0, y), tam);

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
