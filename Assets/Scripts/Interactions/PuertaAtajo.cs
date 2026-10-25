using UnityEngine;

/// <summary>
/// Atajo que solo se desbloquea desde un lado (el que apunta transform.forward).
/// Una vez abierto queda abierto y conecta las zonas sin repetir el recorrido.
/// </summary>
[RequireComponent(typeof(CompuertaDeslizante))]
public class PuertaAtajo : Interactable
{
    private CompuertaDeslizante compuerta;
    private Transform jugador;
    private GameplayHUD hud;

    private bool LadoCorrecto => jugador == null || Vector3.Dot(jugador.position - transform.position, transform.forward) > 0f;

    public override string Texto => LadoCorrecto ? "Desbloquear atajo" : "Atajo bloqueado desde el otro lado";
    public override bool Disponible => LadoCorrecto;
    public override bool Visible => base.Visible && !compuerta.Abierta;

    private void Awake() { compuerta = GetComponent<CompuertaDeslizante>(); }

    private void Start()
    {
        var pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) jugador = pc.transform;
        hud = FindAnyObjectByType<GameplayHUD>();
    }

    public override void Interactuar(GameObject quien)
    {
        compuerta.Abrir();
        if (hud != null) hud.MostrarMensaje("Atajo abierto");
    }
}
