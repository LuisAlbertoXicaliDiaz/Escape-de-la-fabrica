using System;
using System.Collections;
using UnityEngine;

// Esta directiva solo se compila si el proyecto usa el Input System nuevo.
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Habilidad principal de R-01: pulso eléctrico.
/// Detecta la tecla configurada, respeta un tiempo de espera (cooldown), muestra un mensaje
/// en la consola, genera una onda eléctrica visual temporal alrededor de R-01 y avisa
/// a los objetos interesados (por ejemplo, las puertas) mediante el evento PulsoEmitido.
/// </summary>
public class ElectricPulse : MonoBehaviour
{
    /// <summary>
    /// Se dispara cada vez que R-01 emite un pulso. Lleva la posición desde donde salió.
    /// Los mecanismos (como PulseDoor) se suscriben a este evento.
    /// </summary>
    public static event Action<Vector3> PulsoEmitido;

    [Header("Entrada")]
    [Tooltip("Tecla que activa el pulso eléctrico.")]
    [SerializeField] private KeyCode teclaPulso = KeyCode.E;

    [Header("Cooldown")]
    [Tooltip("Segundos que deben pasar entre un pulso y el siguiente.")]
    [SerializeField] private float tiempoEspera = 1f;

    [Header("Efecto visual")]
    [Tooltip("Segundos que dura la onda desde que aparece hasta que desaparece.")]
    [SerializeField] private float duracionOnda = 0.5f;

    [Tooltip("Radio (en metros) que alcanza la onda al final de su expansión.")]
    [SerializeField] private float radioMaximo = 4f;

    [Tooltip("Grosor de la línea de la onda.")]
    [SerializeField] private float grosorOnda = 0.15f;

    [Tooltip("Color de la onda. El canal alfa se desvanece solo durante la animación.")]
    [SerializeField] private Color colorOnda = new Color(0.3f, 0.9f, 1f, 1f);

    [Tooltip("Altura de la onda respecto al centro de R-01. Negativo = hacia los pies.")]
    [SerializeField] private float alturaOnda = -0.8f;

    // Número de puntos del círculo y radio con el que empieza la onda.
    private const int SegmentosOnda = 48;
    private const float RadioInicial = 0.5f;

    // Momento (en tiempo de juego) a partir del cual se permite el siguiente pulso.
    private float proximoPulsoPermitido = 0f;

    /// <summary>
    /// 0 justo después de un pulso y 1 cuando el siguiente ya está disponible (lo muestra el HUD).
    /// </summary>
    public float ProgresoRecarga =>
        tiempoEspera <= 0f ? 1f : Mathf.Clamp01(1f - (proximoPulsoPermitido - Time.time) / tiempoEspera);

    // Material compartido por todas las ondas. Se crea una sola vez y se destruye al final.
    private Material materialOnda;

#if ENABLE_INPUT_SYSTEM
    // Equivalente de teclaPulso en el Input System nuevo.
    private Key teclaInputSystem = Key.E;
#endif

    private void Awake()
    {
#if ENABLE_INPUT_SYSTEM
        ConvertirTecla();
#endif
        CrearMaterialOnda();
    }

    private void OnDestroy()
    {
        // Los materiales creados por código no se liberan solos: se destruye el que se creó.
        if (materialOnda != null)
        {
            Destroy(materialOnda);
        }
    }

    private void Update()
    {
        if (!TeclaPulsadaEsteFrame()) return;

        // Si el cooldown no ha terminado, se ignora la pulsación.
        if (Time.time < proximoPulsoPermitido) return;

        EmitirPulso();
        proximoPulsoPermitido = Time.time + tiempoEspera;
    }

    /// <summary>
    /// Acción del pulso: mensaje en consola, onda visual y aviso a los mecanismos.
    /// </summary>
    private void EmitirPulso()
    {
        Debug.Log("R-01 ha emitido un pulso eléctrico");
        CrearOnda();

        // Avisa a los mecanismos suscritos (puertas, etc.) desde dónde salió el pulso.
        PulsoEmitido?.Invoke(transform.position);
    }

    /// <summary>
    /// Crea el material unlit que usarán las ondas.
    /// "Sprites/Default" funciona tanto en el pipeline Built-in como en URP.
    /// </summary>
    private void CrearMaterialOnda()
    {
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            Debug.LogWarning("ElectricPulse: no se encontró el shader 'Sprites/Default'. " +
                             "El efecto visual no se mostrará.", this);
            return;
        }

        materialOnda = new Material(shader);
    }

    /// <summary>
    /// Crea un objeto temporal con un LineRenderer circular y lanza su animación.
    /// </summary>
    private void CrearOnda()
    {
        if (materialOnda == null) return;

        // El objeto es hijo de Player: si Player se destruye, la onda también.
        GameObject onda = new GameObject("OndaPulso");
        onda.transform.SetParent(transform, false);
        onda.transform.localPosition = new Vector3(0f, alturaOnda, 0f);

        LineRenderer linea = onda.AddComponent<LineRenderer>();
        linea.useWorldSpace = false;          // los puntos se definen respecto al objeto
        linea.loop = true;                    // cierra el círculo
        linea.positionCount = SegmentosOnda;
        linea.widthMultiplier = grosorOnda;
        linea.sharedMaterial = materialOnda;  // material compartido, no se crea uno nuevo
        linea.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        linea.receiveShadows = false;

        StartCoroutine(AnimarOnda(onda, linea));
    }

    /// <summary>
    /// Agranda el círculo y reduce su opacidad hasta que termina; después destruye el objeto.
    /// </summary>
    private IEnumerator AnimarOnda(GameObject onda, LineRenderer linea)
    {
        float duracion = Mathf.Max(0.05f, duracionOnda);
        Vector3[] puntos = new Vector3[SegmentosOnda];
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            // Si el objeto fue destruido por otro motivo, se termina la animación.
            if (onda == null) yield break;

            float progreso = tiempo / duracion;

            // Expansión rápida al principio y más lenta al final.
            float suavizado = 1f - (1f - progreso) * (1f - progreso);
            float radio = Mathf.Lerp(RadioInicial, radioMaximo, suavizado);

            ActualizarCirculo(linea, puntos, radio);

            // Desvanecimiento progresivo.
            Color color = colorOnda;
            color.a = colorOnda.a * (1f - progreso);
            linea.startColor = color;
            linea.endColor = color;

            tiempo += Time.deltaTime;
            yield return null;
        }

        // Fin del efecto: se elimina el objeto para que no se acumule en la escena.
        if (onda != null)
        {
            Destroy(onda);
        }
    }

    /// <summary>
    /// Coloca los puntos del LineRenderer formando un círculo horizontal del radio indicado.
    /// </summary>
    private void ActualizarCirculo(LineRenderer linea, Vector3[] puntos, float radio)
    {
        for (int i = 0; i < SegmentosOnda; i++)
        {
            float angulo = (i / (float)SegmentosOnda) * Mathf.PI * 2f;
            puntos[i] = new Vector3(Mathf.Cos(angulo) * radio, 0f, Mathf.Sin(angulo) * radio);
        }

        linea.SetPositions(puntos);
    }

    /// <summary>
    /// Devuelve true solo en el frame en que se pulsa la tecla (no mientras se mantiene).
    /// </summary>
    private bool TeclaPulsadaEsteFrame()
    {
#if ENABLE_INPUT_SYSTEM
        // Input System nuevo.
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return false;

        return teclado[teclaInputSystem].wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        // Input Manager clásico.
        return Input.GetKeyDown(teclaPulso);
#else
        return false;
#endif
    }

#if ENABLE_INPUT_SYSTEM
    /// <summary>
    /// Convierte el KeyCode del Inspector en la tecla equivalente del Input System nuevo.
    /// Funciona cuando ambos enums comparten nombre (letras, Space, LeftShift...).
    /// </summary>
    private void ConvertirTecla()
    {
        if (Enum.TryParse(teclaPulso.ToString(), true, out Key resultado))
        {
            teclaInputSystem = resultado;
        }
        else
        {
            Debug.LogWarning("ElectricPulse: la tecla " + teclaPulso +
                             " no tiene equivalente directo en el Input System nuevo. Se usará la tecla E.", this);
            teclaInputSystem = Key.E;
        }
    }
#endif
}