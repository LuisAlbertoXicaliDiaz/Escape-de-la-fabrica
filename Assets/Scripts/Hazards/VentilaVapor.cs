using UnityEngine;

/// <summary>
/// Salida de vapor: en el aviso suelta pequeños escapes y un silbido; en la fase peligrosa
/// expulsa un chorro de vapor que daña al contacto.
/// </summary>
public class VentilaVapor : PeligroCiclico
{
    [SerializeField] private ParticleSystem chorro;
    [SerializeField] private ParticleSystem escape;
    [SerializeField] private Light luzAviso;

    protected override void AlCambiarFase(Fase f)
    {
        if (chorro != null) { if (f == Fase.Peligro) chorro.Play(); else chorro.Stop(); }
        if (escape != null) { if (f == Fase.Aviso) escape.Play(); else escape.Stop(); }
        if (luzAviso != null) luzAviso.enabled = f == Fase.Aviso || f == Fase.Peligro;
        if (f == Fase.Aviso) Sonidos.Reproducir(this, Sonidos.Aviso, 0.6f);
        if (f == Fase.Peligro) Sonidos.Reproducir(this, Sonidos.Vapor, 0.9f);
    }
}
