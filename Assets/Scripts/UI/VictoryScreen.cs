using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Esta directiva solo se compila si el proyecto usa el Input System nuevo.
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Interfaz de victoria del nivel.
/// Escucha el evento ExitTrigger.NivelCompletado: muestra un panel con el mensaje de victoria,
/// detiene el control de R-01 y permite reiniciar el nivel pulsando R (o volver al menú principal con M).
/// La interfaz se construye por código al empezar, así que basta con añadir este componente
/// a un objeto vacío de la escena.
/// </summary>
public class VictoryScreen : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private string titulo = "¡R-01 ha escapado de la fábrica!";
    [SerializeField] private string instrucciones = "Pulsa R para reiniciar el nivel";
    [SerializeField] private string instruccionesMenu = "M · volver al menú principal";
    [SerializeField] private string escenaMenu = "MenuPrincipal";
    [Tooltip("Escena del siguiente nivel (vacío = no hay siguiente). Se abre con la tecla N.")]
    [SerializeField] private string siguienteEscena = "";
    [SerializeField] private string instruccionesSiguiente = "N · siguiente nivel";

    [Header("Colores")]
    [SerializeField] private Color colorFondo = new Color(0f, 0f, 0f, 0.75f);
    [SerializeField] private Color colorTitulo = new Color(0.3f, 0.9f, 1f, 1f);
    [SerializeField] private Color colorInstrucciones = Color.white;

    // Raíz del panel; permanece oculta hasta la victoria.
    private GameObject panel;
    private bool mostrada = false;

    /// <summary>True desde que se muestra la pantalla de victoria (el menú de pausa ya no se abre).</summary>
    public bool Mostrada => mostrada;

    private void Awake()
    {
        CrearInterfaz();
        panel.SetActive(false);
    }

    private void OnEnable()
    {
        // Primero se quita (no hace nada si no estaba suscrito) para evitar suscripciones duplicadas.
        ExitTrigger.NivelCompletado -= AlCompletarNivel;
        ExitTrigger.NivelCompletado += AlCompletarNivel;
    }

    private void OnDisable()
    {
        ExitTrigger.NivelCompletado -= AlCompletarNivel;
    }

    private void Update()
    {
        if (!mostrada || Transicion.EnCurso) return;

        if (TeclaReinicioPulsada())
            Transicion.FundirYEjecutar(Recargar);
        else if (TeclaMenuPulsada() && Application.CanStreamedLevelBeLoaded(escenaMenu))
            Transicion.IrAEscena(escenaMenu);
        else if (TeclaSiguientePulsada())
            IrAlSiguiente();
    }

    /// <summary>True si hay un siguiente nivel configurado y está en Build Settings.</summary>
    public bool HaySiguiente => !string.IsNullOrEmpty(siguienteEscena) && Application.CanStreamedLevelBeLoaded(siguienteEscena);

    /// <summary>Carga el siguiente nivel con fundido (tecla N en la pantalla de victoria).</summary>
    public void IrAlSiguiente()
    {
        if (!mostrada || !HaySiguiente || Transicion.EnCurso) return;
        Transicion.IrAEscena(siguienteEscena);
    }

    /// <summary>Recarga la escena actual: todo vuelve a su estado inicial.</summary>
    public static void Recargar()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Scene actual = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        // En el editor, una escena que no está en Build Settings tiene buildIndex -1: se recarga por ruta.
        if (actual.buildIndex < 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                actual.path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(actual.buildIndex);
    }

    /// <summary>
    /// Se ejecuta cuando R-01 llega a la salida.
    /// </summary>
    private void AlCompletarNivel(GameObject jugador)
    {
        if (mostrada) return;
        mostrada = true;

        // R-01 deja de moverse y de emitir pulsos mientras se muestra la victoria.
        if (jugador != null)
        {
            PlayerController movimiento = jugador.GetComponent<PlayerController>();
            if (movimiento != null) movimiento.enabled = false;

            ElectricPulse pulso = jugador.GetComponent<ElectricPulse>();
            if (pulso != null) pulso.enabled = false;
        }

        panel.SetActive(true);
    }

    /// <summary>
    /// Crea un Canvas a pantalla completa con un fondo oscuro y dos textos centrados.
    /// </summary>
    private void CrearInterfaz()
    {
        panel = new GameObject("PantallaVictoria");
        panel.transform.SetParent(transform, false);

        Canvas canvas = panel.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler escalador = panel.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        // Fondo semitransparente que ocupa toda la pantalla.
        GameObject fondo = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
        fondo.transform.SetParent(panel.transform, false);
        Estirar(fondo.GetComponent<RectTransform>());
        fondo.GetComponent<Image>().color = colorFondo;

        Font fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        CrearTexto("Titulo", titulo, 72, colorTitulo, fuente, new Vector2(0f, 60f));
        CrearTexto("Instrucciones", instrucciones, 40, colorInstrucciones, fuente, new Vector2(0f, -60f));
        if (Application.CanStreamedLevelBeLoaded(escenaMenu))
            CrearTexto("InstruccionesMenu", instruccionesMenu, 30, new Color(1f, 1f, 1f, 0.7f), fuente, new Vector2(0f, -130f));
        if (HaySiguiente)
            CrearTexto("InstruccionesSiguiente", instruccionesSiguiente, 40, new Color(0.3f, 0.9f, 1f, 1f), fuente, new Vector2(0f, -200f));
    }

    private void CrearTexto(string nombre, string contenido, int tamano, Color color, Font fuente, Vector2 posicion)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        objeto.transform.SetParent(panel.transform, false);

        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(0f, tamano * 1.5f);
        rect.anchoredPosition = posicion;

        Text texto = objeto.GetComponent<Text>();
        texto.text = contenido;
        texto.font = fuente;
        texto.fontSize = tamano;
        texto.color = color;
        texto.alignment = TextAnchor.MiddleCenter;
        texto.horizontalOverflow = HorizontalWrapMode.Overflow;
    }

    private static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Devuelve true solo en el frame en que se pulsa R.
    /// </summary>
    private bool TeclaReinicioPulsada()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard teclado = Keyboard.current;
        return teclado != null && teclado.rKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.R);
#else
        return false;
#endif
    }

    private bool TeclaSiguientePulsada()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard teclado = Keyboard.current;
        return teclado != null && teclado.nKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.N);
#else
        return false;
#endif
    }

    private bool TeclaMenuPulsada()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard teclado = Keyboard.current;
        return teclado != null && teclado.mKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.M);
#else
        return false;
#endif
    }
}
