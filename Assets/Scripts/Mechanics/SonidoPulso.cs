using UnityEngine;

/// <summary>
/// Añade sonido al pulso eléctrico sin modificar ElectricPulse: escucha su evento y reproduce
/// una descarga desde R-01.
/// </summary>
public class SonidoPulso : MonoBehaviour
{
    private void OnEnable() { ElectricPulse.PulsoEmitido += AlPulsar; }
    private void OnDisable() { ElectricPulse.PulsoEmitido -= AlPulsar; }
    private void AlPulsar(Vector3 origen) { Sonidos.Reproducir(this, Sonidos.Descarga, 0.5f); }
}
