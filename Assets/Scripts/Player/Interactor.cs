using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Busca el Interactable más cercano a R-01, muestra "F — ..." en el HUD y lo usa al pulsar F.
/// La E sigue siendo el pulso eléctrico; por eso la interacción usa otra tecla.
/// </summary>
public class Interactor : MonoBehaviour
{
    [SerializeField] private float radio = 2.4f;
    [SerializeField] private float intervaloBusqueda = 0.1f;

    private readonly Collider[] encontrados = new Collider[24];
    private Interactable actual;
    private float proximaBusqueda;
    private GameplayHUD hud;

    private void Start()
    {
        hud = FindAnyObjectByType<GameplayHUD>();
    }

    private void Update()
    {
        if (Time.time >= proximaBusqueda)
        {
            proximaBusqueda = Time.time + intervaloBusqueda;
            actual = BuscarMasCercano();
            if (hud != null) hud.MostrarIndicacion(actual != null ? "F — " + actual.Texto : null);
        }

        if (actual != null && TeclaPulsada() && actual.Visible)
        {
            if (actual.Disponible) actual.Interactuar(gameObject);
            else Sonidos.Reproducir(actual, Sonidos.Error, 0.6f);
            proximaBusqueda = 0f; // refresca la indicación en el siguiente frame
        }
    }

    private void OnDisable()
    {
        actual = null;
        if (hud != null) hud.MostrarIndicacion(null);
    }

    private Interactable BuscarMasCercano()
    {
        int total = Physics.OverlapSphereNonAlloc(transform.position, radio, encontrados, ~0, QueryTriggerInteraction.Collide);
        Interactable mejor = null;
        float mejorDistancia = float.MaxValue;
        for (int i = 0; i < total; i++)
        {
            var candidato = encontrados[i].GetComponentInParent<Interactable>();
            if (candidato == null || !candidato.Visible) continue;
            float d = (candidato.transform.position - transform.position).sqrMagnitude;
            if (d < mejorDistancia) { mejorDistancia = d; mejor = candidato; }
        }
        return mejor;
    }

    private static bool TeclaPulsada()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.F);
#else
        return false;
#endif
    }
}
