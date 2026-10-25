using UnityEngine;

/// <summary>
/// Objeto que R-01 puede recoger: componentes coleccionables, baterías (curan),
/// la tarjeta de acceso (objetivo) o registros de mantenimiento (texto de historia).
/// Las baterías y componentes se recogen al tocarlos; tarjeta y registros, con F.
/// </summary>
public class Recogible : Interactable
{
    public enum TipoRecogible { Componente, Bateria, Tarjeta, Registro }

    [SerializeField] private TipoRecogible tipo = TipoRecogible.Componente;
    [SerializeField] private string titulo = "";
    [TextArea(3, 8)] [SerializeField] private string contenido = "";
    [SerializeField] private int curacion = 2;
    [SerializeField] private string objetivo = "tarjeta";
    [Tooltip("Gira el objeto para hacerlo más visible.")]
    [SerializeField] private bool girar = true;

    private bool recogido;
    private GameplayHUD hud;
    private Vector3 posicionBase;

    public TipoRecogible Tipo => tipo;
    public bool Recogido => recogido;
    public override string Texto => tipo == TipoRecogible.Registro ? "Leer registro: " + titulo : tipo == TipoRecogible.Tarjeta ? "Recoger tarjeta de acceso" : "Recoger";
    public override bool Visible => base.Visible && !recogido;
    private bool AlTocar => tipo == TipoRecogible.Componente || tipo == TipoRecogible.Bateria;

    private void Start()
    {
        hud = FindAnyObjectByType<GameplayHUD>();
        posicionBase = transform.position;
    }

    private void Update()
    {
        if (!girar || recogido) return;
        transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
        transform.position = posicionBase + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.1f);
    }

    private void OnTriggerEnter(Collider otro)
    {
        if (!AlTocar || recogido) return;
        var jugador = otro.GetComponent<PlayerController>();
        if (jugador != null) Interactuar(jugador.gameObject);
    }

    public override void Interactuar(GameObject jugador)
    {
        if (recogido) return;

        switch (tipo)
        {
            case TipoRecogible.Bateria:
                var salud = jugador.GetComponent<PlayerHealth>();
                if (salud != null && salud.Vida >= salud.VidaMaxima)
                {
                    if (hud != null) hud.MostrarMensaje("Integridad al máximo");
                    return; // se conserva para más tarde
                }
                if (salud != null) salud.Curar(curacion);
                Mensaje("Batería: +" + curacion + " de integridad");
                break;
            case TipoRecogible.Componente:
                var registro = FindAnyObjectByType<RegistroColeccionables>();
                if (registro != null) registro.Registrar();
                Mensaje("Componente recuperado" + (registro != null ? " (" + registro.Recogidos + "/" + registro.Total + ")" : ""));
                break;
            case TipoRecogible.Tarjeta:
                var objetivos = FindAnyObjectByType<ObjectiveManager>();
                if (objetivos != null) objetivos.Completar(objetivo);
                Mensaje("Tarjeta de acceso obtenida");
                break;
            case TipoRecogible.Registro:
                if (hud != null) hud.MostrarRegistro(titulo, contenido);
                break;
        }

        recogido = true;
        Sonidos.Reproducir(jugador.GetComponent<PlayerController>(), Sonidos.Recoger, 0.8f);
        // Los registros se pueden releer, así que se quedan; el resto desaparece.
        if (tipo == TipoRecogible.Registro) recogido = false;
        else gameObject.SetActive(false);
    }

    private void Mensaje(string m) { if (hud != null) hud.MostrarMensaje(m); }
}
