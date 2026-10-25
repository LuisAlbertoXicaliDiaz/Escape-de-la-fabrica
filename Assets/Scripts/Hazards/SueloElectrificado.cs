using UnityEngine;

/// <summary>
/// Placas electrificadas: avisan con parpadeo ámbar y un pitido, y después descargan (luz cian
/// intensa, chispas y zumbido). Solo dañan durante la descarga.
/// </summary>
public class SueloElectrificado : PeligroCiclico
{
    [SerializeField] private Light[] luces;
    [SerializeField] private ParticleSystem chispas;
    [Tooltip("Color de las luces durante el aviso.")]
    [SerializeField] private Color colorAviso = new Color(1f, 0.7f, 0.1f);
    [Tooltip("Color durante la fase peligrosa (cian para electricidad, naranja para escoria caliente).")]
    [SerializeField] private Color colorDescarga = new Color(0.35f, 0.85f, 1f);
    private AudioSource zumbido;

    protected override void Start()
    {
        zumbido = Sonidos.Fuente(this);
        zumbido.clip = Sonidos.Zumbido;
        zumbido.loop = true;
        base.Start();
    }

    protected override void AlCambiarFase(Fase f)
    {
        foreach (var l in luces)
        {
            if (l == null) continue;
            l.enabled = f == Fase.Aviso || f == Fase.Peligro;
            l.color = f == Fase.Peligro ? colorDescarga : colorAviso;
            l.intensity = f == Fase.Peligro ? 6f : 2.5f;
        }
        if (chispas != null) { if (f == Fase.Peligro) chispas.Play(); else chispas.Stop(); }
        if (zumbido != null) { if (f == Fase.Peligro) zumbido.Play(); else zumbido.Stop(); }
        if (f == Fase.Aviso) Sonidos.Reproducir(this, Sonidos.Aviso, 0.8f);
        if (f == Fase.Peligro) Sonidos.Reproducir(this, Sonidos.Descarga, 0.8f);
    }

    protected override void ActualizarEfectos(Fase f, float t)
    {
        if (f != Fase.Aviso) return;
        bool encendida = Mathf.Repeat(t, 0.25f) < 0.125f;
        foreach (var l in luces) if (l != null) l.enabled = encendida;
    }
}
