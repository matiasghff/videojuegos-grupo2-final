using UnityEngine;

// =====================================================================
// ENTRADA DEL BALÓN (Issue #5)
// Golpeo en dos pasos (Update Method / entrada en Update, física en FixedUpdate):
//   1. Arrastrar y soltar: define dirección y potencia (resortera).
//   2. Clic de precisión en el selector (ImpactSelectorWidget) dentro de un tiempo límite:
//      mientras más cerca del centro, mejor "calidad" (menos desvío y menos pérdida de fuerza).
//      Si se acaba el tiempo, la jugada se pierde (un solo evento de fallo).
// Regate: WASD / flechas.
// Los atributos del jugador (#3) entran por multiplicadorFuerza / Precision / Velocidad.
// Los campos de la Beta se mantienen con el mismo nombre para no romper SampleScene.
// =====================================================================

public class BallInput : MonoBehaviour
{
    [Header("UI y Flujo")]
    public GameObject widgetImpactoPanel;

    [Header("Modo de Juego")]
    public bool modoDribbling = false;
    [Tooltip("Lo asigna la jugada (JugadaPreparada) o el partido. Define qué cuenta como éxito.")]
    public TipoGolpeo tipoGolpeo = TipoGolpeo.Tiro;

    [Header("Físicas de Tiro")]
    public float potenciaMultiplicador = 3f;
    public float fuerzaMaxima = 15f;

    [Header("Físicas de Regate")]
    public float velocidadDribbling = 5f;

    [Header("Precisión del golpeo")]
    [Tooltip("Desvío máximo del ángulo (grados) con el peor clic posible.")]
    public float desvioMaximoGrados = 18f;
    [Tooltip("Fracción de fuerza que se pierde con el peor clic (0.25 = 25%).")]
    [Range(0f, 0.9f)] public float perdidaFuerzaMaxima = 0.25f;

    [Header("Atributos efectivos (los entrega el partido, #3)")]
    public float multiplicadorFuerza = 1f;
    public float multiplicadorPrecision = 1f;
    public float multiplicadorVelocidad = 1f;

    [Header("Visuales de Apuntado")]
    public GameObject flechaVisual;
    public float grosorFlecha = 0.3f;
    public float multiplicadorLargoFlecha = 0.5f;

    [HideInInspector]
    public bool jugadaIniciada = false;

    // avisa cuando se patea (sonido, animaciones)
    public static event System.Action AlPatear;

    // Última calidad del clic (0 a 1) y desvío aplicado: útil para feedback y pruebas
    public float UltimaCalidad { get; private set; } = 1f;
    public float UltimoDesvioGrados { get; private set; } = 0f;
    public bool EsperandoPrecision => esperandoImpacto;
    public bool EstaApuntando => estaArrastrando;
    public Vector2 FuerzaApuntada { get; private set; }

    private Rigidbody2D rb;
    private BallPhysics ballPhysics;
    private Vector2 posInicialMouse;
    private bool estaArrastrando = false;
    private Vector2 fuerzaPendiente;
    private bool esperandoImpacto = false;
    private bool yaPateo = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ballPhysics = GetComponent<BallPhysics>();
    }

    void Start()
    {
        if (flechaVisual != null) flechaVisual.SetActive(false);
        if (widgetImpactoPanel != null) widgetImpactoPanel.SetActive(false);
    }

    public void ResetearEstadoInput()
    {
        estaArrastrando = false;
        esperandoImpacto = false;
        yaPateo = false;
        FuerzaApuntada = Vector2.zero;
        jugadaIniciada = false; // ESTO CONGELA A LOS DEFENSAS

        if (flechaVisual != null) flechaVisual.SetActive(false);
        if (widgetImpactoPanel != null) widgetImpactoPanel.SetActive(false);
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    void Update()
    {
        if (modoDribbling) ProcesarMovimientoWASD();
        else ProcesarMecanicaResortera();
    }

    private void ProcesarMovimientoWASD()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");

        if (moveX != 0 || moveY != 0) jugadaIniciada = true;

        rb.linearVelocity = new Vector2(moveX, moveY).normalized * velocidadDribbling * multiplicadorVelocidad;
    }

    private void ProcesarMecanicaResortera()
    {
        if (esperandoImpacto || yaPateo) return;

        if (Input.GetMouseButtonDown(0))
        {
            posInicialMouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            estaArrastrando = true;
            if (flechaVisual != null) flechaVisual.SetActive(true);
            EventManager.TriggerPlayerStartedAiming(); // el receptor empieza a moverse
        }

        if (Input.GetMouseButton(0) && estaArrastrando)
        {
            Vector2 posActualMouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2 direccionVector = posInicialMouse - posActualMouse;
            FuerzaApuntada = Vector2.ClampMagnitude(direccionVector * potenciaMultiplicador, fuerzaMaxima);

            if (flechaVisual != null)
            {
                float angulo = Mathf.Atan2(direccionVector.y, direccionVector.x) * Mathf.Rad2Deg;
                flechaVisual.transform.rotation = Quaternion.Euler(0, 0, angulo - 90f);

                float distancia = Mathf.Clamp(direccionVector.magnitude, 0f, fuerzaMaxima / potenciaMultiplicador);
                flechaVisual.transform.localScale = new Vector3(grosorFlecha, distancia * multiplicadorLargoFlecha, 1f);
            }
        }

        if (Input.GetMouseButtonUp(0) && estaArrastrando)
        {
            estaArrastrando = false;
            FuerzaApuntada = Vector2.zero;
            if (flechaVisual != null) flechaVisual.SetActive(false);

            Vector2 posFinalMouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            fuerzaPendiente = Vector2.ClampMagnitude((posInicialMouse - posFinalMouse) * potenciaMultiplicador, fuerzaMaxima);

            if (fuerzaPendiente.magnitude < 0.05f) return; // clic sin arrastrar: no cuenta

            if (widgetImpactoPanel != null)
            {
                esperandoImpacto = true;
                widgetImpactoPanel.SetActive(true); // el selector controla el tiempo límite
            }
            else
            {
                EjecutarDisparo(1f);
            }
        }
    }

    // Compatibilidad con la Beta: disparo perfecto
    public void EjecutarDisparo()
    {
        EjecutarDisparo(1f);
    }

    // calidad: 1 = clic al centro, 0 = clic en el borde
    public void EjecutarDisparo(float calidad)
    {
        if (yaPateo) return;
        yaPateo = true;
        esperandoImpacto = false;
        jugadaIniciada = true; // al patear, se activa la IA del arquero y defensas

        UltimaCalidad = Mathf.Clamp01(calidad);

        // Error del golpeo: depende del clic y del atributo de precisión
        float error = (1f - UltimaCalidad) / Mathf.Max(0.1f, multiplicadorPrecision);
        error = Mathf.Clamp01(error);

        UltimoDesvioGrados = Random.Range(-1f, 1f) * desvioMaximoGrados * error;
        Vector2 impulso = Quaternion.Euler(0f, 0f, UltimoDesvioGrados) * fuerzaPendiente;
        impulso *= (1f - perdidaFuerzaMaxima * error) * multiplicadorFuerza;

        if (ballPhysics != null) ballPhysics.IniciarVuelo(impulso); // aplica también elevación y comba
        else rb.AddForce(impulso, ForceMode2D.Impulse);

        AlPatear?.Invoke();
    }

    // La llama el selector cuando se acaba el tiempo del clic de precisión
    public void FallarPorTiempo()
    {
        if (!esperandoImpacto || yaPateo) return;
        esperandoImpacto = false;
        yaPateo = true;
        EventManager.TriggerOnBalonPerdido();
    }
}
