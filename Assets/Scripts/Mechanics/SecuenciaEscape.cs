using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Secuencia final: al activarla (palanca de emergencia) suena la alarma, las luces de emergencia
/// parpadean en rojo, el portón exterior empieza a abrirse despacio, se encienden las defensas
/// indicadas y los peligros del muelle aceleran su ciclo. No hay temporizador de derrota.
/// </summary>
public class SecuenciaEscape : MonoBehaviour, IActivable
{
    [SerializeField] private CompuertaDeslizante portonFinal;
    [SerializeField] private List<Light> lucesEmergencia = new List<Light>();
    [SerializeField] private List<MonoBehaviour> activarDefensas = new List<MonoBehaviour>();
    [SerializeField] private List<PeligroCiclico> acelerar = new List<PeligroCiclico>();
    [SerializeField] private string mensaje = "¡ALERTA! Evacuación activada: el portón exterior se está abriendo";

    public bool Activa { get; private set; }

    private AudioSource sirena;

    private void Start()
    {
        foreach (var l in lucesEmergencia) if (l != null) l.enabled = false;
    }

    public void Activar()
    {
        if (Activa) return;
        Activa = true;
        if (portonFinal != null) portonFinal.Abrir();
        foreach (var m in activarDefensas) if (m is IActivable a) a.Activar();
        foreach (var p in acelerar) if (p != null) p.AjustarCiclo(1.6f, 0.8f, 1.6f);
        foreach (var l in lucesEmergencia) if (l != null) l.enabled = true;

        sirena = Sonidos.Fuente(this);
        sirena.clip = Sonidos.Sirena;
        sirena.loop = true;
        sirena.spatialBlend = 0.3f;
        sirena.volume = 0.35f * Ajustes.VolumenEfectos;
        sirena.Play();

        var hud = FindAnyObjectByType<GameplayHUD>();
        if (hud != null) hud.MostrarMensaje(mensaje, 4f);
    }

    public void Desactivar() { }

    private void OnEnable() { ExitTrigger.NivelCompletado += AlEscapar; }
    private void OnDisable() { ExitTrigger.NivelCompletado -= AlEscapar; }
    private void AlEscapar(GameObject j) { if (sirena != null) sirena.Stop(); }

    private void Update()
    {
        if (!Activa) return;
        float pulso = 2f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 6f;
        foreach (var l in lucesEmergencia) if (l != null) l.intensity = pulso;
    }
}
