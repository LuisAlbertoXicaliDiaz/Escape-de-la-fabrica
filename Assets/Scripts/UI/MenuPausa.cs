using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Menú de pausa del nivel (Esc o P). Congela el juego (Time.timeScale = 0), silencia los efectos,
/// baja la música, suelta el cursor y desactiva el control de R-01 hasta continuar.
/// Opciones: Continuar, Reiniciar, Opciones, Controles y Menú principal.
/// La interfaz se construye por código; basta con añadir el componente a un objeto de la escena.
/// </summary>
public class MenuPausa : MonoBehaviour
{
    [SerializeField] private string escenaMenu = "MenuPrincipal";

    /// <summary>True mientras el juego está en pausa.</summary>
    public static bool EnPausa { get; private set; }

    /// <summary>True si la escena actual tiene menú de pausa (la cámara deja de usar Esc para soltar el cursor).</summary>
    public static bool Presente { get; private set; }

    private GameObject raiz, principal, opciones, controles;
    private Text textoObjetivo;
    private Behaviour[] controlJugador;
    private bool[] estadoPrevio;
    private VictoryScreen victoria;
    private GameplayHUD hud;

    private void Awake()
    {
        EnPausa = false;
        Construir();
        raiz.SetActive(false);
    }

    private void OnEnable() => Presente = true;

    private void OnDisable()
    {
        Presente = false;
        if (EnPausa) Reanudar();
    }

    private void Start()
    {
        victoria = FindAnyObjectByType<VictoryScreen>();
        hud = FindAnyObjectByType<GameplayHUD>();
        controlJugador = new Behaviour[]
        {
            FindAnyObjectByType<PlayerController>(), FindAnyObjectByType<ElectricPulse>(),
            FindAnyObjectByType<Interactor>(), FindAnyObjectByType<CameraFollow>(),
        };
        estadoPrevio = new bool[controlJugador.Length];
    }

    private void Update()
    {
        var teclado = Keyboard.current;
        if (teclado == null || Transicion.EnCurso) return;
        bool esc = teclado.escapeKey.wasPressedThisFrame, p = teclado.pKey.wasPressedThisFrame;
        if (!esc && !p) return;

        if (!EnPausa)
        {
            if (victoria == null || !victoria.Mostrada) Pausar();
        }
        else if (esc && !principal.activeSelf) MostrarPrincipal(); // Esc en un submenú vuelve atrás
        else Reanudar();
    }

    public void Pausar()
    {
        if (EnPausa) return;
        EnPausa = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        for (int i = 0; i < controlJugador.Length; i++)
        {
            if (controlJugador[i] == null) continue;
            estadoPrevio[i] = controlJugador[i].enabled;
            controlJugador[i].enabled = false;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (textoObjetivo != null)
            textoObjetivo.text = hud != null && hud.ObjetivoMostrado != "" ? "OBJETIVO ACTUAL\n<color=#FFFFFF>" + hud.ObjetivoMostrado + "</color>" : "";
        EstiloUI.AsegurarEventSystem();
        raiz.SetActive(true);
        MostrarPrincipal();
        Sonidos.Reproducir2D(Sonidos.Pitido, 0.4f);
    }

    public void Reanudar()
    {
        if (!EnPausa) return;
        EnPausa = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (controlJugador != null)
            for (int i = 0; i < controlJugador.Length; i++)
                if (controlJugador[i] != null) controlJugador[i].enabled = estadoPrevio[i];
        if (raiz != null) raiz.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Reiniciar() => Transicion.FundirYEjecutar(VictoryScreen.Recargar);

    private void IrAlMenu() => Transicion.IrAEscena(escenaMenu);

    private void MostrarPrincipal() { principal.SetActive(true); opciones.SetActive(false); controles.SetActive(false); }
    private void MostrarOpciones() { principal.SetActive(false); opciones.SetActive(true); }
    private void MostrarControles() { principal.SetActive(false); controles.SetActive(true); }

    private void Construir()
    {
        var canvas = EstiloUI.CrearCanvas(transform, "MenuPausa_UI", 200);
        raiz = canvas.gameObject;

        var velo = EstiloUI.Imagen(raiz.transform, "Velo", null, new Color(0.01f, 0.02f, 0.04f, 0.72f));
        velo.raycastTarget = true; // bloquea los clics al juego
        EstiloUI.Estirar(velo.rectTransform, 0, 0);

        var centro = new Vector2(0.5f, 0.5f);
        var p = EstiloUI.Panel(raiz.transform, "PanelPausa", centro, Vector2.zero, new Vector2(560, 640));
        principal = p.gameObject;
        EstiloUI.Texto(p, "Titulo", "PAUSA", 64, EstiloUI.Cian, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(500, 80), FontStyle.Bold);
        int nivel = CatalogoNiveles.Indice(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        EstiloUI.Texto(p, "Sub", nivel >= 0 ? CatalogoNiveles.Niveles[nivel].titulo : "R-01 · SISTEMAS EN ESPERA", 20, new Color(1, 1, 1, 0.5f), TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -104), new Vector2(500, 30));

        bool hayMenu = Application.CanStreamedLevelBeLoaded(escenaMenu);
        var tam = new Vector2(400, 62);
        float y = -160f;
        EstiloUI.Boton(p, "CONTINUAR", Reanudar, new Vector2(0.5f, 1), new Vector2(0, y), tam); y -= 76;
        EstiloUI.Boton(p, "REINICIAR NIVEL", Reiniciar, new Vector2(0.5f, 1), new Vector2(0, y), tam); y -= 76;
        EstiloUI.Boton(p, "OPCIONES", MostrarOpciones, new Vector2(0.5f, 1), new Vector2(0, y), tam); y -= 76;
        EstiloUI.Boton(p, "CONTROLES", MostrarControles, new Vector2(0.5f, 1), new Vector2(0, y), tam); y -= 76;
        if (hayMenu) EstiloUI.Boton(p, "MENÚ PRINCIPAL", IrAlMenu, new Vector2(0.5f, 1), new Vector2(0, y), tam);

        textoObjetivo = EstiloUI.Texto(raiz.transform, "Objetivo", "", 22, EstiloUI.Ambar, TextAnchor.UpperCenter,
                                       new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1100, 90));

        opciones = EstiloUI.PanelOpciones(raiz.transform, MostrarPrincipal, centro, Vector2.zero);
        controles = EstiloUI.PanelControles(raiz.transform, MostrarPrincipal, centro, Vector2.zero);
    }
}
