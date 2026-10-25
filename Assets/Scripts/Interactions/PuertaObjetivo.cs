using UnityEngine;

/// <summary>
/// Compuerta que solo se puede abrir (con F) cuando un objetivo está completado,
/// por ejemplo, la puerta del laboratorio que exige la tarjeta de acceso.
/// </summary>
[RequireComponent(typeof(CompuertaDeslizante))]
public class PuertaObjetivo : Interactable
{
    [SerializeField] private string objetivoRequerido = "tarjeta";
    [SerializeField] private string textoAbrir = "Abrir compuerta";
    [SerializeField] private string textoBloqueada = "Compuerta bloqueada: necesitas la tarjeta de acceso";

    private CompuertaDeslizante compuerta;
    private ObjectiveManager objetivos;
    private GameplayHUD hud;

    public override string Texto => Disponible ? textoAbrir : textoBloqueada;
    public override bool Disponible => objetivos == null || objetivos.EstaCompletado(objetivoRequerido);
    public override bool Visible => base.Visible && !compuerta.Abierta;

    private void Awake() { compuerta = GetComponent<CompuertaDeslizante>(); }

    private void Start()
    {
        objetivos = FindAnyObjectByType<ObjectiveManager>();
        hud = FindAnyObjectByType<GameplayHUD>();
    }

    public override void Interactuar(GameObject jugador)
    {
        compuerta.Abrir();
        if (hud != null) hud.MostrarMensaje("Acceso concedido");
    }
}
