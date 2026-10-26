using UnityEngine;

/// <summary>
/// Luces de estado del módulo de energía que hace de interruptor (solo aspecto: la lógica sigue en PulseSwitch).
///   Sin energía (PulseSwitch desactivado hasta reactivar los nodos): rojo tenue y parpadeo lento.
///   Con energía, esperando el pulso: ámbar con latido.
///   Activado: cian fijo.
/// </summary>
public class IndicadorInterruptor : MonoBehaviour
{
    [SerializeField] private PulseSwitch interruptor;
    [SerializeField] private Renderer[] luces;

    private void Update()
    {
        if (interruptor == null) return;
        float t = Time.time;
        if (interruptor.EstaActivado)
            PintorEmisivo.Aplicar(luces, PintorEmisivo.Cian, 3.5f);
        else if (!interruptor.enabled)
            PintorEmisivo.Aplicar(luces, PintorEmisivo.Rojo, Mathf.Repeat(t, 1.6f) < 0.2f ? 2f : 0.4f);
        else
            PintorEmisivo.Aplicar(luces, PintorEmisivo.Ambar, 2.5f + Mathf.Sin(t * 5f) * 1.5f);
    }
}
