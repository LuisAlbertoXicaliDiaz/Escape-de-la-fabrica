using UnityEngine;

/// <summary>Movimiento decorativo sin lógica de juego: flota arriba y abajo y gira sobre sí mismo.</summary>
public class AnimacionDecorativa : MonoBehaviour
{
    [SerializeField] private float amplitud = 0.15f;
    [SerializeField] private float frecuencia = 0.8f;
    [SerializeField] private float giroGrados = 0f;
    [SerializeField] private float balanceo = 4f;

    private Vector3 origen;
    private Quaternion rotacionInicial;
    private float fase;

    private void Start()
    {
        origen = transform.localPosition;
        rotacionInicial = transform.localRotation;
        fase = Random.value * 10f;
    }

    private void Update()
    {
        float t = Time.time + fase;
        transform.localPosition = origen + Vector3.up * Mathf.Sin(t * frecuencia * 2f * Mathf.PI) * amplitud;
        transform.localRotation = rotacionInicial * Quaternion.Euler(Mathf.Sin(t * 1.3f) * balanceo, t * giroGrados, Mathf.Cos(t * 1.1f) * balanceo);
    }
}
