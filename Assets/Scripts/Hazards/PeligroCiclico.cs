using UnityEngine;

/// <summary>
/// Base de los peligros con ciclo reconocible: Inactivo -> Aviso -> Peligro -> Inactivo...
/// Solo hace daño durante la fase Peligro y solo si R-01 está dentro de la zona (collider trigger).
/// Se puede apagar de forma permanente (Desactivar, desde un panel o válvula) o temporal (Aturdir).
/// </summary>
public abstract class PeligroCiclico : MonoBehaviour, IActivable
{
    public enum Fase { Inactivo, Aviso, Peligro, Apagado }

    [SerializeField] protected float tiempoInactivo = 3f;
    [SerializeField] protected float tiempoAviso = 1f;
    [SerializeField] protected float tiempoPeligro = 2f;
    [SerializeField] protected float desfase = 0f;
    [SerializeField] protected int danio = 1;
    [Tooltip("Zona de daño (BoxCollider trigger).")]
    [SerializeField] protected Collider zona;

    public Fase FaseActual { get; private set; } = Fase.Inactivo;

    protected PlayerHealth jugador;
    private Collider colliderJugador;
    private float tiempoFase;
    private float apagadoHasta;
    private bool apagadoPermanente;

    protected virtual void Start()
    {
        jugador = FindAnyObjectByType<PlayerHealth>();
        if (jugador != null) colliderJugador = jugador.GetComponent<Collider>();
        CambiarFase(Fase.Inactivo);
        tiempoFase = -desfase; // desfase inicial para que peligros vecinos no vayan sincronizados
    }

    protected virtual void Update()
    {
        if (apagadoPermanente) return;
        if (FaseActual == Fase.Apagado)
        {
            if (Time.time < apagadoHasta) return;
            CambiarFase(Fase.Inactivo);
        }

        tiempoFase += Time.deltaTime;
        switch (FaseActual)
        {
            case Fase.Inactivo: if (tiempoFase >= tiempoInactivo) CambiarFase(Fase.Aviso); break;
            case Fase.Aviso: if (tiempoFase >= tiempoAviso) CambiarFase(Fase.Peligro); break;
            case Fase.Peligro:
                if (DanioContinuo && JugadorDentro()) jugador.RecibirDanio(danio, transform.position);
                if (tiempoFase >= tiempoPeligro) CambiarFase(Fase.Inactivo);
                break;
        }
        ActualizarEfectos(FaseActual, tiempoFase);
    }

    /// <summary>Si es false, el peligro aplica el daño él mismo (la prensa solo daña en el impacto).</summary>
    protected virtual bool DanioContinuo => true;

    protected bool JugadorDentro() =>
        zona != null && colliderJugador != null && colliderJugador.enabled && zona.bounds.Intersects(colliderJugador.bounds);

    /// <summary>Apaga el peligro de forma permanente (válvula, panel).</summary>
    public void Desactivar() { apagadoPermanente = true; CambiarFase(Fase.Apagado); }

    /// <summary>Vuelve a encender el ciclo.</summary>
    public void Activar() { apagadoPermanente = false; CambiarFase(Fase.Inactivo); }

    /// <summary>Apaga el peligro durante unos segundos (por ejemplo, con el pulso).</summary>
    public void Aturdir(float segundos)
    {
        if (apagadoPermanente) return;
        apagadoHasta = Time.time + segundos;
        CambiarFase(Fase.Apagado);
    }

    /// <summary>Cambia la duración de las fases (la alarma final acelera algunos peligros).</summary>
    public void AjustarCiclo(float inactivo, float aviso, float peligro)
    {
        tiempoInactivo = inactivo; tiempoAviso = aviso; tiempoPeligro = peligro;
    }

    private void CambiarFase(Fase f)
    {
        FaseActual = f;
        tiempoFase = 0f;
        AlCambiarFase(f);
    }

    protected abstract void AlCambiarFase(Fase f);
    protected virtual void ActualizarEfectos(Fase f, float t) { }
}
