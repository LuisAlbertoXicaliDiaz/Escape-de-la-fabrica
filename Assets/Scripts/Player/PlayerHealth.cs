using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Integridad (vida) de R-01.
/// - Tras un golpe hay una invulnerabilidad breve: el mismo peligro no puede quitar vida en cada frame.
/// - Al llegar a 0, R-01 se desactiva, vuelve al último punto de control y recupera toda la vida.
///   Los objetivos y coleccionables conseguidos se conservan.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int vidaMaxima = 5;
    [Tooltip("Segundos de invulnerabilidad después de recibir daño.")]
    [SerializeField] private float invulnerabilidad = 1.2f;
    [Tooltip("Segundos que R-01 permanece desactivado antes de reaparecer.")]
    [SerializeField] private float tiempoReaparicion = 2f;

    public int Vida { get; private set; }
    public int VidaMaxima => vidaMaxima;
    public bool Derrotado { get; private set; }

    /// <summary>(vida actual, vida máxima)</summary>
    public event Action<int, int> VidaCambiada;
    public event Action Danado;
    public event Action Desactivado;
    public event Action Reaparecido;

    private PlayerController movimiento;
    private ElectricPulse pulso;
    private Renderer[] renderers;
    private float invulnerableHasta;
    private bool partidaTerminada;

    private void Awake()
    {
        movimiento = GetComponent<PlayerController>();
        pulso = GetComponent<ElectricPulse>();
        // Solo los renderers visibles al empezar (la cápsula del prefab está oculta a propósito).
        renderers = Array.FindAll(GetComponentsInChildren<Renderer>(), r => r.enabled);
        Vida = vidaMaxima;
    }

    private void OnEnable() { ExitTrigger.NivelCompletado += AlTerminarNivel; }
    private void OnDisable() { ExitTrigger.NivelCompletado -= AlTerminarNivel; }
    private void Start() { VidaCambiada?.Invoke(Vida, vidaMaxima); }

    private void AlTerminarNivel(GameObject jugador) { partidaTerminada = true; }

    /// <summary>Aplica daño si R-01 no está protegido. Devuelve true si el golpe se aplicó.</summary>
    public bool RecibirDanio(int cantidad, Vector3 origen)
    {
        if (cantidad <= 0 || Derrotado || partidaTerminada || Time.time < invulnerableHasta) return false;

        Vida = Mathf.Max(0, Vida - cantidad);
        invulnerableHasta = Time.time + invulnerabilidad;
        VidaCambiada?.Invoke(Vida, vidaMaxima);
        Danado?.Invoke();
        Sonidos.Reproducir(this, Sonidos.Golpe, 0.9f);
        Destello.Crear(transform.position + Vector3.up * 0.5f, new Color(1f, 0.25f, 0.15f), 5f, 5f, 0.3f);

        if (Vida == 0) StartCoroutine(Desactivar());
        else StartCoroutine(Parpadeo());
        return true;
    }

    public void Curar(int cantidad)
    {
        if (Derrotado || cantidad <= 0) return;
        Vida = Mathf.Min(vidaMaxima, Vida + cantidad);
        VidaCambiada?.Invoke(Vida, vidaMaxima);
    }

    private IEnumerator Parpadeo()
    {
        if (renderers.Length == 0) yield break;
        while (Time.time < invulnerableHasta && !Derrotado)
        {
            MostrarModelo(!renderers[0].enabled);
            yield return new WaitForSeconds(0.1f);
        }
        MostrarModelo(true);
    }

    private IEnumerator Desactivar()
    {
        Derrotado = true;
        MostrarModelo(true);
        movimiento.enabled = false;
        if (pulso != null) pulso.enabled = false;
        Desactivado?.Invoke();

        yield return new WaitForSeconds(tiempoReaparicion);

        movimiento.VolverAlPuntoDeAparicion();
        movimiento.enabled = true;
        if (pulso != null) pulso.enabled = true;
        Vida = vidaMaxima;
        Derrotado = false;
        invulnerableHasta = Time.time + invulnerabilidad;
        VidaCambiada?.Invoke(Vida, vidaMaxima);
        Reaparecido?.Invoke();
    }

    private void MostrarModelo(bool visible)
    {
        foreach (var r in renderers) if (r != null) r.enabled = visible;
    }
}
