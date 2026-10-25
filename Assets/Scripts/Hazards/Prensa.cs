using UnityEngine;

/// <summary>
/// Prensa industrial con ciclo predecible: arriba (paso libre) -> aviso (luz roja y pitido,
/// la prensa tiembla) -> golpe rápido -> abajo un momento -> sube.
/// Si R-01 está debajo al caer recibe daño y es empujado fuera: nunca queda atrapado.
/// </summary>
public class Prensa : PeligroCiclico
{
    [Tooltip("Parte móvil (cabezal y vástago).")]
    [SerializeField] private Transform cabezal;
    [SerializeField] private float recorrido = 3.2f;
    [SerializeField] private Light luzAviso;

    private Vector3 posicionArriba;
    private bool golpeAplicado;

    protected override bool DanioContinuo => false;

    protected override void Start()
    {
        posicionArriba = cabezal.position;
        base.Start();
    }

    protected override void AlCambiarFase(Fase f)
    {
        if (luzAviso != null) luzAviso.enabled = f == Fase.Aviso || f == Fase.Peligro;
        if (f == Fase.Aviso) Sonidos.Reproducir(this, Sonidos.Aviso, 0.7f);
        golpeAplicado = false;
    }

    protected override void Update()
    {
        base.Update();
        if (FaseActual == Fase.Apagado) cabezal.position = Vector3.MoveTowards(cabezal.position, posicionArriba, 3f * Time.deltaTime);
    }

    protected override void ActualizarEfectos(Fase f, float t)
    {
        Vector3 abajo = posicionArriba + Vector3.down * recorrido;
        switch (f)
        {
            case Fase.Inactivo:
                cabezal.position = Vector3.MoveTowards(cabezal.position, posicionArriba, (recorrido / 1.2f) * Time.deltaTime);
                break;
            case Fase.Aviso:
                cabezal.position = posicionArriba + new Vector3(Mathf.Sin(t * 60f) * 0.03f, 0f, 0f);
                break;
            case Fase.Peligro:
                cabezal.position = Vector3.MoveTowards(cabezal.position, abajo, recorrido / 0.15f * Time.deltaTime);
                if (!golpeAplicado && cabezal.position == abajo)
                {
                    golpeAplicado = true;
                    Sonidos.Reproducir(this, Sonidos.Golpe, 1f);
                    if (JugadorDentro()) Expulsar();
                }
                break;
        }
    }

    /// <summary>Daña a R-01 y lo saca de debajo de la prensa por el lado más cercano.</summary>
    private void Expulsar()
    {
        jugador.RecibirDanio(danio, transform.position);
        var cc = jugador.GetComponent<CharacterController>();
        Vector3 d = jugador.transform.position - zona.bounds.center;
        d.y = 0f;
        Vector3 ext = zona.bounds.extents;
        Vector3 salida = Mathf.Abs(d.x) / ext.x > Mathf.Abs(d.z) / ext.z
            ? new Vector3(Mathf.Sign(d.x) * (ext.x + 0.7f) - d.x, 0f, 0f)
            : new Vector3(0f, 0f, Mathf.Sign(d.z == 0f ? 1f : d.z) * (ext.z + 0.7f) - d.z);
        if (cc != null) { cc.enabled = false; jugador.transform.position += salida; cc.enabled = true; }
    }
}
