using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Animación de los botones del menú principal: al pasar el ratón o seleccionarlo con el teclado, la barra de
/// acento se alarga, el texto se desplaza y se ilumina; al pulsar, un destello breve. Usa tiempo sin escalar.
/// </summary>
public class BotonMenuAnimado : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler
{
    [SerializeField] private RectTransform acento;
    [SerializeField] private RectTransform contenido;
    [SerializeField] private Text texto;
    [SerializeField] private Image fondo;
    [SerializeField] private Color colorTexto = new Color(0.88f, 0.95f, 1f);
    [SerializeField] private Color colorResaltado = Color.white;

    private bool encima, seleccionado;
    private float resalte, destello;

    /// <summary>Asigna las piezas al construir el botón por código.</summary>
    public void Configurar(RectTransform acento, RectTransform contenido, Text texto, Image fondo, Color colorTexto)
    {
        this.acento = acento; this.contenido = contenido; this.texto = texto; this.fondo = fondo; this.colorTexto = colorTexto;
        Aplicar();
    }

    public void OnPointerEnter(PointerEventData e) { encima = true; Sonidos.Reproducir2D(Sonidos.Aviso, 0.15f); }
    public void OnPointerExit(PointerEventData e) => encima = false;
    public void OnSelect(BaseEventData e) => seleccionado = true;
    public void OnDeselect(BaseEventData e) => seleccionado = false;
    public void OnPointerDown(PointerEventData e) => destello = 1f;

    private void OnDisable() { encima = seleccionado = false; resalte = destello = 0f; Aplicar(); }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        resalte = Mathf.MoveTowards(resalte, encima || seleccionado ? 1f : 0f, dt * 6f);
        destello = Mathf.MoveTowards(destello, 0f, dt * 4f);
        Aplicar();
    }

    private void Aplicar()
    {
        float k = Mathf.SmoothStep(0f, 1f, resalte);
        if (acento != null) acento.sizeDelta = new Vector2(Mathf.Lerp(6f, 14f, k), acento.sizeDelta.y);
        if (contenido != null) contenido.anchoredPosition = new Vector2(Mathf.Lerp(0f, 14f, k), 0f);
        if (texto != null) texto.color = Color.Lerp(colorTexto, colorResaltado, k);
        if (fondo != null) fondo.color = Color.Lerp(new Color(0.05f, 0.09f, 0.12f, 0.75f), new Color(0.1f, 0.38f, 0.46f, 0.92f), k)
                                         + new Color(0.3f, 0.6f, 0.65f, 0f) * destello;
    }
}
