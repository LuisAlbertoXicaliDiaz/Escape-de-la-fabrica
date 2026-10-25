using UnityEngine;

/// <summary>
/// Va en el mismo objeto que el Animator del modelo. Al definir OnAnimatorMove, Unity deja de aplicar
/// el movimiento raíz de las animaciones (por ejemplo, el paso de la animación de andar) y el modelo
/// se queda pegado al jugador, que ya mueve el CharacterController.
/// </summary>
[RequireComponent(typeof(Animator))]
public class IgnorarMovimientoRaiz : MonoBehaviour
{
    private void OnAnimatorMove() { }
}
