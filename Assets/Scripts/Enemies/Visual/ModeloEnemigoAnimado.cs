using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Conecta un modelo animado (componente Animation, clips Legacy) con la IA de EnemigoPatrulla.
/// Solo lee el estado: no mueve el NavMeshAgent ni cambia la lógica.
///   Patrulla       -> andar (o reposo si está parado)
///   Alerta / Investigación -> mirar alrededor
///   Persecución    -> correr
///   Ataque         -> carga en bucle (aviso) y golpe cuando se lanza el ataque
///   Aturdido       -> impacto y apagado
/// Además tiñe la emisión del modelo (ojos, luces) con el color del estado: cian en patrulla, ámbar alerta,
/// rojo persecución, blanco parpadeante preparando un golpe y cian intermitente aturdido.
/// Si un clip no existe en el modelo se usa el de reposo.
/// </summary>
[RequireComponent(typeof(EnemigoPatrulla))]
public class ModeloEnemigoAnimado : MonoBehaviour
{
    [SerializeField] private Animation animacion;
    [SerializeField] private Renderer[] emisivos;
    [SerializeField] private ParticleSystem chispas;
    [SerializeField] private Transform cuerpo;          // se inclina un poco al moverse (opcional)

    [Header("Clips")]
    [SerializeField] private string reposo = "Rig|Idle";
    [SerializeField] private string andar = "Rig|Walk";
    [SerializeField] private string correr = "Rig|Run";
    [SerializeField] private string mirar = "Rig|Look";
    [SerializeField] private string cargar = "Rig|Charge";
    [SerializeField] private string golpear = "Rig|Attack";
    [SerializeField] private string impacto = "Rig|Hit";
    [SerializeField] private string apagado = "Rig|TurnOff";
    [Tooltip("Velocidad (m/s) a la que los clips de andar/correr se reproducen a ritmo 1.")]
    [SerializeField] private float velocidadAndar = 2.2f;
    [SerializeField] private float velocidadCorrer = 4.5f;

    private EnemigoPatrulla ia;
    private NavMeshAgent agente;
    private EnemigoPatrulla.Estado anterior = (EnemigoPatrulla.Estado)(-1);
    private int ataquesVistos;
    private float golpeHasta, inclinacion;

    private void Awake()
    {
        ia = GetComponent<EnemigoPatrulla>();
        agente = GetComponent<NavMeshAgent>();
        if (animacion == null) animacion = GetComponentInChildren<Animation>();
        if (animacion == null) return;
        animacion.playAutomatically = false;
        foreach (AnimationState s in animacion)
        {
            bool unaVez = s.name == golpear || s.name == impacto || s.name == apagado;
            s.wrapMode = s.name == apagado ? WrapMode.ClampForever : unaVez ? WrapMode.Once : WrapMode.Loop;
        }
        Reproducir(reposo, 0f);
    }

    private void Update()
    {
        if (animacion == null) return;
        var estado = ia.EstadoActual;
        float velocidad = agente != null ? agente.velocity.magnitude : 0f;
        float t = Time.time;

        if (estado != anterior)
        {
            if (estado == EnemigoPatrulla.Estado.Aturdido)
            {
                if (chispas != null) chispas.Play();
                Reproducir(impacto, 0.05f);
                if (Tiene(apagado)) animacion.CrossFadeQueued(apagado, 0.1f, QueueMode.CompleteOthers);
                golpeHasta = float.MaxValue;
            }
            else golpeHasta = 0f;
            anterior = estado;
        }

        // Golpe: el clip de ataque suena una vez cada vez que la IA lanza un ataque.
        if (ia.AtaquesLanzados != ataquesVistos)
        {
            ataquesVistos = ia.AtaquesLanzados;
            if (Tiene(golpear)) { Reproducir(golpear, 0.05f, true); golpeHasta = t + animacion[golpear].length; }
        }

        if (estado != EnemigoPatrulla.Estado.Aturdido && t >= golpeHasta)
        {
            switch (estado)
            {
                case EnemigoPatrulla.Estado.Persecucion:
                    Reproducir(Tiene(correr) ? correr : andar, 0.2f);
                    Ritmo(velocidad / velocidadCorrer);
                    break;
                case EnemigoPatrulla.Estado.Ataque:
                case EnemigoPatrulla.Estado.Disparo:
                    Reproducir(cargar, 0.1f);
                    break;
                case EnemigoPatrulla.Estado.Alerta:
                case EnemigoPatrulla.Estado.Investigacion:
                    Reproducir(velocidad > 0.4f ? andar : mirar, 0.25f);
                    Ritmo(velocidad > 0.4f ? velocidad / velocidadAndar : 1f);
                    break;
                default:
                    Reproducir(velocidad > 0.3f ? andar : reposo, 0.3f);
                    Ritmo(velocidad > 0.3f ? velocidad / velocidadAndar : 1f);
                    break;
            }
        }

        if (cuerpo != null)
        {
            float avance = agente != null ? Vector3.Dot(agente.velocity, transform.forward) : 0f;
            inclinacion = Mathf.Lerp(inclinacion, Mathf.Clamp(avance * 2f, -6f, 10f), 5f * Time.deltaTime);
            cuerpo.localRotation = Quaternion.Euler(inclinacion, 0f, 0f);
        }

        // Emisión según el estado.
        bool aturdido = estado == EnemigoPatrulla.Estado.Aturdido;
        Color color = estado == EnemigoPatrulla.Estado.Persecucion ? PintorEmisivo.Rojo
                    : estado == EnemigoPatrulla.Estado.Ataque ? Color.white
                    : estado == EnemigoPatrulla.Estado.Disparo ? PintorEmisivo.Ambar
                    : estado == EnemigoPatrulla.Estado.Alerta || estado == EnemigoPatrulla.Estado.Investigacion ? PintorEmisivo.Ambar
                    : PintorEmisivo.Cian;
        float intensidad = aturdido ? (Mathf.Repeat(t, 0.25f) < 0.06f ? 3f : 0.15f)
                         : estado == EnemigoPatrulla.Estado.Ataque || estado == EnemigoPatrulla.Estado.Disparo ? (Mathf.Repeat(t, 0.16f) < 0.1f ? 7f : 1.5f)
                         : estado == EnemigoPatrulla.Estado.Persecucion ? 4f + Mathf.Sin(t * 12f) * 1.5f
                         : 2.5f;
        PintorEmisivo.AplicarEmision(emisivos, color, intensidad);
    }

    private bool Tiene(string clip) => !string.IsNullOrEmpty(clip) && animacion[clip] != null;

    private void Reproducir(string clip, float fundido, bool reiniciar = false)
    {
        if (!Tiene(clip)) clip = reposo;
        if (!Tiene(clip)) return;
        if (reiniciar) animacion.Stop(clip);
        if (!reiniciar && animacion.IsPlaying(clip)) return;
        if (fundido <= 0f) animacion.Play(clip); else animacion.CrossFade(clip, fundido);
    }

    private void Ritmo(float k)
    {
        foreach (AnimationState s in animacion)
            if (s.name == andar || s.name == correr) s.speed = Mathf.Clamp(k, 0.4f, 1.8f);
    }
}
