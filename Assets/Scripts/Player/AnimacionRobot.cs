using UnityEngine;

/// <summary>
/// Conecta el movimiento de R-01 con el Animator del modelo robotSphere (controlador robotSphereAnmCont):
///   quieto  -> Idle
///   andando -> Walk_Anim
///   Shift   -> Roll_Anim: se abre, se cierra en bola (anim_open_GoToRoll) y rueda (closed_Roll_Loop);
///              al soltar Shift reproduce closed_StopRoll y vuelve a abrirse.
/// La velocidad de sprint solo se permite cuando el modelo ya está cerrado en bola, así la aceleración
/// coincide con la animación. El script de demostración del paquete (RobotFreeAnim) leía el teclado y
/// forzaba la rotación del modelo, por eso se desactiva en la escena y este componente lo sustituye.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class AnimacionRobot : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("Parte de anim_open_GoToRoll a partir de la cual el robot ya se ve cerrado y puede acelerar.")]
    [Range(0f, 1f)] [SerializeField] private float cierreParaAcelerar = 0.65f;
    [Tooltip("Velocidad de reproducción de las transiciones de cerrarse y abrirse (1 = la original, que dura unos 2.4 s).")]
    [SerializeField] private float velocidadTransformacion = 2.2f;

    private static readonly int Walk = Animator.StringToHash("Walk_Anim");
    private static readonly int Roll = Animator.StringToHash("Roll_Anim");
    private static readonly int Open = Animator.StringToHash("Open_Anim");
    private static readonly int EstadoRodar = Animator.StringToHash("closed_Roll_Loop");
    private static readonly int EstadoCerrarse = Animator.StringToHash("anim_open_GoToRoll");
    private static readonly int EstadoAbrirse = Animator.StringToHash("anim_closed_StopRoll");
    private static readonly int EstadoAndar = Animator.StringToHash("anim_Walk_Loop");
    private static readonly int EstadoReposo = Animator.StringToHash("anim_Idle_Loop_S");

    private PlayerController movimiento;
    private bool rodandoAntes;

    /// <summary>True cuando el modelo está cerrado en bola (o terminando de cerrarse).</summary>
    public bool EnBola { get; private set; }

    private void Awake()
    {
        movimiento = GetComponent<PlayerController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        // El CharacterController mueve a R-01: el movimiento raíz de las animaciones se descarta.
        if (animator != null && animator.GetComponent<IgnorarMovimientoRaiz>() == null)
            animator.gameObject.AddComponent<IgnorarMovimientoRaiz>();
    }

    private void Update()
    {
        if (animator == null) return;
        bool activo = movimiento.enabled;
        bool rodando = activo && movimiento.Corriendo;
        animator.SetBool(Open, true);
        animator.SetBool(Roll, rodando);
        animator.SetBool(Walk, activo && movimiento.Moviendose && !rodando);

        AnimatorStateInfo estado = animator.GetCurrentAnimatorStateInfo(0);

        // En el controlador original, pasar de andar a rodar obliga a volver antes al reposo
        // (andar -> reposo -> cerrarse), lo que retrasaba la bola casi 2 s. Al pulsar Shift se salta
        // directamente al clip de cerrarse con un fundido corto.
        if (rodando && !rodandoAntes && (estado.shortNameHash == EstadoAndar || estado.shortNameHash == EstadoReposo))
            animator.CrossFadeInFixedTime(EstadoCerrarse, 0.1f);
        rodandoAntes = rodando;

        bool transformandose = estado.shortNameHash == EstadoCerrarse || estado.shortNameHash == EstadoAbrirse;
        animator.speed = transformandose ? velocidadTransformacion : 1f;

        EnBola = estado.shortNameHash == EstadoRodar ||
                 (estado.shortNameHash == EstadoCerrarse && estado.normalizedTime >= cierreParaAcelerar);
        movimiento.SprintPermitido = EnBola;
    }

    private void OnDisable()
    {
        if (movimiento != null) movimiento.SprintPermitido = true;
    }
}
