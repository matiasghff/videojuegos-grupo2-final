using UnityEngine;
using UnityEngine.EventSystems;

public enum LlegadaBalon { Quieto, Rodando, Rebotando }

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(BallPhysics))]
[RequireComponent(typeof(VistaBalon))]
public class BallInput : MonoBehaviour
{
    [Header("UI y Flujo")]
    public GameObject widgetImpactoPanel;

    [Header("Modo de Juego")]
    public bool modoDribbling = false;
    public LlegadaBalon Llegada { get; set; }
    public Vector2 DesplazamientoEntrada { get; set; }
    public bool BalonEntrando => ballPhysics.Entrando;
    [Tooltip("Lo asigna la jugada (JugadaPreparada) o el partido. Define qué cuenta como éxito.")]
    public TipoGolpeo tipoGolpeo = TipoGolpeo.Tiro;

    [Header("Físicas de Tiro")]
    public float potenciaMultiplicador = 3f;
    public float fuerzaMaxima = 15f;

    [Header("Físicas de Regate")]
    public float velocidadDribbling = 5f;

    [Header("Precisión del golpeo")]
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
    // en false el jugador no puede apuntar (ej: cuando patea el rival en la tanda)
    [HideInInspector]
    public bool controlJugador = true;

    // avisa cuando se patea (sonido, animaciones)
    public static event System.Action AlPatear;

    public float UltimaCalidad { get; private set; } = 1f;
    public Vector2 UltimoImpacto { get; private set; }
    public bool EsperandoPrecision => esperandoImpacto;
    public bool EstaApuntando => estaArrastrando;
    public bool PermiteAjusteAntesDelGolpe => isActiveAndEnabled && !modoDribbling &&
        !jugadaIniciada && !estaArrastrando && !esperandoImpacto && !yaPateo;
    public Vector2 FuerzaApuntada { get; private set; }

    private Rigidbody2D rb;
    private BallPhysics ballPhysics;
    private VistaBalon vistaBalon;
    private CircleCollider2D circulo;
    private Vector2 posInicialMouse;
    private int dedo = -1;
    private bool estaArrastrando = false;
    private Vector2 fuerzaPendiente;
    private bool esperandoImpacto = false;
    private bool yaPateo = false;
    private Vector2 movimientoRegate;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ballPhysics = GetComponent<BallPhysics>();
        vistaBalon = GetComponent<VistaBalon>();
        circulo = GetComponent<CircleCollider2D>();
    }

    void Start()
    {
        if (flechaVisual != null) flechaVisual.SetActive(false);
        if (widgetImpactoPanel != null) widgetImpactoPanel.SetActive(false);
    }

    public void ResetearEstadoInput()
    {
        estaArrastrando = false;
        dedo = -1;
        esperandoImpacto = false;
        yaPateo = false;
        movimientoRegate = Vector2.zero;
        FuerzaApuntada = Vector2.zero;
        UltimoImpacto = Vector2.zero;
        UltimaCalidad = 1f;
        jugadaIniciada = false; // ESTO CONGELA A LOS DEFENSAS

        if (flechaVisual != null) flechaVisual.SetActive(false);
        if (widgetImpactoPanel != null) widgetImpactoPanel.SetActive(false);
        if (TryGetComponent(out TrailRenderer estela)) estela.Clear();
        if (ballPhysics != null) ballPhysics.ResetearVuelo();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    public void IniciarLlegada()
    {
        if (Llegada == LlegadaBalon.Quieto || DesplazamientoEntrada == Vector2.zero) return;
        ballPhysics.IniciarLlegada(Llegada, DesplazamientoEntrada);
        if (TryGetComponent(out TrailRenderer estela)) estela.Clear();
    }

    void Update()
    {
        if (BalonEntrando || !controlJugador) return;
        if (modoDribbling) ProcesarMovimientoWASD();
        else ProcesarMecanicaResortera();
    }

    private void ProcesarMovimientoWASD()
    {
        movimientoRegate = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
        if (movimientoRegate != Vector2.zero) jugadaIniciada = true;
    }

    void FixedUpdate()
    {
        if (modoDribbling)
            rb.linearVelocity = movimientoRegate * velocidadDribbling * multiplicadorVelocidad;
    }

    public static bool LeerToqueNuevo(out Vector2 posicion, out int id)
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch toque = Input.GetTouch(i);
            if (toque.phase != TouchPhase.Began) continue;
            posicion = toque.position;
            id = toque.fingerId;
            return true;
        }

        id = -1;
        posicion = Input.mousePosition;
        return Input.touchCount == 0 && Input.GetMouseButtonDown(0);
    }

    private bool LeerArrastre(out Vector2 posicion, out bool solto)
    {
        if (dedo == -1)
        {
            posicion = Input.mousePosition;
            solto = Input.GetMouseButtonUp(0);
            return solto || Input.GetMouseButton(0);
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch toque = Input.GetTouch(i);
            if (toque.fingerId != dedo) continue;
            posicion = toque.position;
            solto = toque.phase == TouchPhase.Ended;
            return toque.phase != TouchPhase.Canceled;
        }

        posicion = default;
        solto = false;
        return false;
    }

    private void ProcesarMecanicaResortera()
    {
        if (esperandoImpacto || yaPateo) return;
        Camera camara = Camera.main;
        if (camara == null) return;

        if (!estaArrastrando)
        {
            if (!vistaBalon.isActiveAndEnabled) return;
            if (!LeerToqueNuevo(out Vector2 inicio, out int id)) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(id)) return;
            posInicialMouse = camara.ScreenToWorldPoint(inicio);
            float radio = circulo.bounds.extents.x;
            if ((posInicialMouse - vistaBalon.CentroBalonVisible).sqrMagnitude > radio * radio) return;
            dedo = id;
            estaArrastrando = true;
            if (flechaVisual != null) flechaVisual.SetActive(true);
            EventManager.TriggerPlayerStartedAiming();
        }

        if (!LeerArrastre(out Vector2 puntero, out bool solto))
        {
            TerminarArrastre();
            return;
        }

        Vector2 direccion = posInicialMouse - (Vector2)camara.ScreenToWorldPoint(puntero);
        FuerzaApuntada = Vector2.ClampMagnitude(direccion * potenciaMultiplicador, fuerzaMaxima);
        if (flechaVisual != null && FuerzaApuntada.sqrMagnitude > 0f)
        {
            float angulo = Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg;
            flechaVisual.transform.rotation = Quaternion.Euler(0, 0, angulo - 90f);
            flechaVisual.transform.localScale = new Vector3(
                grosorFlecha, FuerzaApuntada.magnitude / potenciaMultiplicador * multiplicadorLargoFlecha, 1f);
        }

        if (!solto) return;
        Vector2 fuerza = FuerzaApuntada;
        TerminarArrastre();
        if (fuerza.sqrMagnitude >= 0.0025f) AbrirSelector(fuerza);
    }

    private void AbrirSelector(Vector2 fuerza)
    {
        fuerzaPendiente = fuerza;
        esperandoImpacto = true;
        if (widgetImpactoPanel == null)
        {
            Debug.LogError("Falta asignar el selector de golpeo al balón.", this);
            FallarGolpeo();
            return;
        }
        widgetImpactoPanel.SetActive(true);
    }

    private void TerminarArrastre()
    {
        estaArrastrando = false;
        dedo = -1;
        FuerzaApuntada = Vector2.zero;
        if (flechaVisual != null) flechaVisual.SetActive(false);
    }

    public void EjecutarDisparo(Vector2 impacto, float calidad)
    {
        if (!esperandoImpacto || yaPateo) return;
        yaPateo = true;
        esperandoImpacto = false;
        jugadaIniciada = true;

        UltimoImpacto = Vector2.ClampMagnitude(impacto, 1f);
        UltimaCalidad = Mathf.Clamp01(calidad);
        float error = Mathf.Clamp01((1f - UltimaCalidad) / Mathf.Max(0.1f, multiplicadorPrecision));
        Vector2 impulso = fuerzaPendiente * ((1f - perdidaFuerzaMaxima * error) * multiplicadorFuerza);
        ballPhysics.IniciarVuelo(impulso, -UltimoImpacto.y, -UltimoImpacto.x, tipoGolpeo);

        AlPatear?.Invoke();
    }

    // patada sin jugador (el rival en la tanda)
    public void PatearAutomatico(Vector2 impulso)
    {
        if (yaPateo) return;
        yaPateo = true;
        esperandoImpacto = false;
        jugadaIniciada = true;
        UltimoImpacto = Vector2.zero;
        UltimaCalidad = 1f;
        ballPhysics.IniciarVuelo(impulso, 0f, 0f, tipoGolpeo);
        AlPatear?.Invoke();
    }

    public void FallarGolpeo()
    {
        if (!esperandoImpacto || yaPateo) return;
        esperandoImpacto = false;
        yaPateo = true;
        EventManager.TriggerOnBalonPerdido();
    }
}
