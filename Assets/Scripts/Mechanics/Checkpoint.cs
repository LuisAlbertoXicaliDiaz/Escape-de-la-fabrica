using UnityEngine;

/// <summary>
/// Punto de control: al pisarlo, R-01 reaparecerá aquí si se desactiva o cae.
/// La luz pasa de ámbar a verde al activarse.
/// </summary>
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private Light luz;

    public bool Activado { get; private set; }

    private void Start()
    {
        if (luz != null) luz.color = new Color(1f, 0.7f, 0.25f);
    }

    private void OnTriggerEnter(Collider otro)
    {
        var jugador = otro.GetComponent<PlayerController>();
        if (jugador == null) return;

        // La reaparición usa la posición del checkpoint (a la altura del jugador) y mira en su dirección.
        Vector3 punto = new Vector3(transform.position.x, jugador.transform.position.y, transform.position.z);
        jugador.EstablecerPuntoDeAparicion(punto, transform.rotation);
        if (Activado) return;

        Activado = true;
        if (luz != null) luz.color = new Color(0.3f, 1f, 0.45f);
        Sonidos.Reproducir(this, Sonidos.Pitido);
        var hud = FindAnyObjectByType<GameplayHUD>();
        if (hud != null) hud.MostrarMensaje("Punto de control");
    }
}
