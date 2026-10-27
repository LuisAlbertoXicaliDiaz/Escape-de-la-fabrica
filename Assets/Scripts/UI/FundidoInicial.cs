using UnityEngine;

/// <summary>Aclara la pantalla al empezar la escena (si no viene ya de un fundido de Transicion).</summary>
public class FundidoInicial : MonoBehaviour
{
    [SerializeField] private float duracion = 1f;
    private void Start() { Transicion.FundidoEntrada(duracion); }
}
