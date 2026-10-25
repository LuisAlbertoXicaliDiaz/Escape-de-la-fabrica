using UnityEngine;

/// <summary>
/// Zona de caída: si R-01 entra en ella (por ejemplo, al caer fuera del nivel),
/// vuelve al punto de aparición.
/// Debe colocarse en un objeto con un collider grande y "Is Trigger" activado, por debajo del suelo.
/// </summary>
public class FallZone : MonoBehaviour
{
    private void Start()
    {
        // Aviso útil si se olvida marcar el collider como trigger.
        Collider colision = GetComponent<Collider>();

        if (colision == null)
        {
            Debug.LogWarning("FallZone: el objeto no tiene ningún Collider. Añade un Box Collider.", this);
        }
        else if (!colision.isTrigger)
        {
            Debug.LogWarning("FallZone: el Collider no tiene activada la opción 'Is Trigger'. " +
                             "Actívala para que la zona de caída funcione.", this);
        }
    }

    // Unity llama a este método cuando otro collider entra en este trigger.
    private void OnTriggerEnter(Collider otro)
    {
        PlayerController jugador = otro.GetComponent<PlayerController>();
        if (jugador == null) return;

        Debug.Log("FallZone: R-01 ha caído fuera del nivel. Vuelve al punto de aparición.");
        jugador.VolverAlPuntoDeAparicion();
    }
}
