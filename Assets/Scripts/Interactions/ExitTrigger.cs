using System;
using UnityEngine;

/// <summary>
/// Detecta cuando el jugador llega a la salida del nivel, muestra un mensaje de victoria en la consola
/// y avisa mediante el evento NivelCompletado (lo escucha VictoryScreen para mostrar la interfaz).
/// Debe colocarse en el objeto Exit, cuyo collider tiene activada la opción "Is Trigger".
/// </summary>
public class ExitTrigger : MonoBehaviour
{
    /// <summary>
    /// Se dispara una sola vez cuando R-01 llega a la salida. Lleva el objeto del jugador.
    /// </summary>
    public static event Action<GameObject> NivelCompletado;

    // Evita que la victoria se dispare más de una vez.
    private bool nivelCompletado = false;

    private void Start()
    {
        // Aviso útil si se olvida marcar el collider como trigger.
        Collider colision = GetComponent<Collider>();

        if (colision == null)
        {
            Debug.LogWarning("ExitTrigger: el objeto no tiene ningún Collider. Añade un Box Collider.", this);
        }
        else if (!colision.isTrigger)
        {
            Debug.LogWarning("ExitTrigger: el Collider no tiene activada la opción 'Is Trigger'. " +
                             "Actívala para que la salida funcione.", this);
        }
    }

    // Unity llama a este método cuando otro collider entra en este trigger.
    private void OnTriggerEnter(Collider otro)
    {
        // Si el nivel ya se completó, se ignora cualquier nueva entrada.
        if (nivelCompletado) return;

        // Solo reacciona ante el jugador (el objeto que tiene PlayerController).
        if (otro.GetComponent<PlayerController>() == null) return;

        nivelCompletado = true;
        Debug.Log("¡VICTORIA! R-01 ha llegado a la salida y escapó de la fábrica.");

        NivelCompletado?.Invoke(otro.gameObject);
    }
}