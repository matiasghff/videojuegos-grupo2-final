using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// IA de DEFENSOR y ARQUERO (Issue #6)
// Modelo de IA de la Sesión 12/13, separado en capas:
//   1. Percepción      -> Percibir(): lee balón, distancias y estado de la jugada
//   2. Decisión        -> árbol de decisión (ArbolDecision.cs), uno por rol
//   3. Navegación      -> componente NavegacionIA (opcional): directo o A* si hay obstáculos
//   4. Velocidad       -> Steering (Seek / Arrival / Separation)
// Todo se actualiza en FixedUpdate (paso de física, Update Method - Sesión 9).
//
// Contrato con MatchCore (NO cambiar nombres): esArquero, velocidadBase, enabled.
// Un DefenderAI apagado (enabled = false) es una "barrera": no decide ni se mueve,
// pero bloquea el balón raso y los demás agentes lo rodean como obstáculo.
// =====================================================================

[RequireComponent(typeof(Rigidbody2D))]
public class DefenderAI : MonoBehaviour
{
    public const string Esperar = "Esperar";
    public const string Presionar = "Presionar";
    public const string Perseguir = "Perseguir";
    public const string Cubrir = "Cubrir";
    public const string CubrirAngulo = "Cubrir ángulo";
    public const string LeerTiro = "Leer tiro";
    public const string AtajarTiro = "Atajar tiro";
    public const string SalirAlCentro = "Salir al centro";
    public const string Estirarse = "Estirarse";

    // Registro de agentes (lo usan la percepción y el proveedor de obstáculos)
    public static readonly List<DefenderAI> Todos = new List<DefenderAI>();    // activos en escena (con o sin IA)
    public static readonly List<DefenderAI> ConIA = new List<DefenderAI>();    // con la IA encendida

    [Header("Rol (MatchCore los asigna al clonar)")]
    public bool esArquero = false;
    public float velocidadBase = 3f;

    [Header("Defensor de campo")]
    [Tooltip("Si el balón está a esta distancia o menos, va directo a quitarlo.")]
    public float radioPresion = 1.2f;
    [Tooltip("Cuánto se adelanta al balón el defensor que cubre (hacia el arco/meta que defiende, +Y).")]
    public float distanciaCobertura = 1.0f;
    public float radioLlegada = 0.4f;
    public float radioSeparacion = 0.6f;
    public float pesoSeparacion = 0.6f;
    [SerializeField] private Vector2 ajustePrevio;
    [SerializeField, Min(0f)] private float reaccionAPase = 0.18f;

    [Header("Arquero")]
    public float centroArcoX = 0f;
    public float mitadAnchoArco = 1.0f;
    [Tooltip("Segundos que tarda en reaccionar a un tiro (respuesta no instantánea).")]
    public float tiempoReaccion = 0.25f;
    [Tooltip("Multiplicador de velocidad al lanzarse a atajar.")]
    public float multiplicadorReaccion = 1.6f;
    [Tooltip("0 = se queda al centro, 1 = sigue la X del balón. Cierra el ángulo de tiro.")]
    [Range(0f, 1f)] public float factorCierreAngulo = 0.6f;
    [Tooltip("Velocidad en Y a partir de la cual el balón se considera un tiro al arco.")]
    public float umbralTiro = 1.0f;
    [SerializeField, Min(0f)] private float salidaEnCentros = 0.85f;

    [Header("Penal")]
    [Tooltip("Probabilidad de quedarse al centro; el resto se reparte entre izquierda y derecha.")]
    [SerializeField, Range(0f, 1f)] private float probabilidadCentroPenal = 0.24f;
    [SerializeField] private Vector2 alcanceEstirada = new Vector2(0.2f, 0.45f);
    [SerializeField, Min(0f)] private float velocidadEstirada = 6f;

    [Header("Barrera (IA apagada)")]
    [Tooltip("Si está apagado (barrera) y el balón raso lo toca, la jugada se pierde. Un globo lo supera.")]
    public bool bloqueaComoBarrera = true;

    [Header("Depuración")]
    [Tooltip("Pinta al agente según la acción elegida (útil en la escena de prueba).")]
    public bool colorearSegunAccion = false;

    public string AccionActual { get; private set; } = Esperar;
    public NavegacionIA Navegacion => navegacion;

    private Transform pelota;
    private Rigidbody2D pelotaRb;
    private BallInput ballInput;
    private bool registroIntercepcion;
    private Rigidbody2D rb;
    private SpriteRenderer sprite;
    private Color colorOriginal;
    private float radioCuerpo = 0.15f;

    private NodoArbol arbolDefensor;
    private NodoArbol arbolArquero;
    private NavegacionIA navegacion;

    // ---- Percepción (se recalcula cada paso de física) ----
    private float distanciaBalon;
    private bool soyElMasCercano;
    private bool balonHaciaArco;
    private float tiempoViendoTiro;
    private float tiempoDesdeGolpe;
    private Vector2 posicionInicial;
    private Vector2 puntoCentro;
    private bool centroDisputable;
    private bool ladoPenalElegido;
    private float destinoPenalX;

    private readonly List<Vector2> vecinos = new List<Vector2>();
    private readonly List<ObstaculoCircular> obstaculos = new List<ObstaculoCircular>();
    private Vector2 ultimoObjetivo;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) colorOriginal = sprite.color;

        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null) radioCuerpo = col.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);

        Todos.Add(this);
    }

    void OnDestroy()
    {
        Todos.Remove(this);
        ConIA.Remove(this);
    }

    void OnEnable()
    {
        registroIntercepcion = false;
        tiempoViendoTiro = 0f;
        tiempoDesdeGolpe = 0f;
        if (sprite != null && colorearSegunAccion) sprite.color = colorOriginal;
        if (!ConIA.Contains(this)) ConIA.Add(this);
        if (navegacion != null) navegacion.Reiniciar();
    }

    void OnDisable()
    {
        ConIA.Remove(this);
        AccionActual = "Barrera";
        if (sprite != null && colorearSegunAccion) sprite.color = Color.gray;
    }

    void Start()
    {
        posicionInicial = rb.position;
        BuscarPelota();
        navegacion = GetComponent<NavegacionIA>();   // componente agregado en el Inspector
        if (navegacion != null) navegacion.Inicializar(radioCuerpo, ObtenerObstaculos);
        ConstruirArboles();
    }

    // ------------------------------------------------------------------
    // Construcción de los árboles (igual que ControllerComponent.InitializeTree() de la clase)
    // ------------------------------------------------------------------
    private void ConstruirArboles()
    {
        // ----- Defensor de campo -----
        //  ¿Balón a menos de radioPresion?
        //    Sí -> Presionar
        //    No -> Perseguir si soy el más cercano; si no, cubrir la zona.
        NodoAccion presionar = new NodoAccion(Presionar);
        NodoAccion perseguir = new NodoAccion(Perseguir);
        NodoAccion cubrir = new NodoAccion(Cubrir);

        DecisionBool masCercano = new DecisionBool("¿Soy el defensor más cercano?", () => soyElMasCercano);
        masCercano.nodoSi = perseguir;
        masCercano.nodoNo = cubrir;

        DecisionRango balonCerca = new DecisionRango("¿Balón cerca?", () => distanciaBalon, 0f, radioPresion);
        balonCerca.nodoSi = presionar;
        balonCerca.nodoNo = masCercano;

        arbolDefensor = balonCerca;

        // ----- Arquero -----
        //  ¿Hay un centro a su alcance?
        //    Sí -> Salir al centro
        //    No -> Cubrir ángulo o leer el tiro antes de intentar atajarlo.
        NodoAccion cubrirAngulo = new NodoAccion(CubrirAngulo);
        NodoAccion leerTiro = new NodoAccion(LeerTiro);
        NodoAccion atajar = new NodoAccion(AtajarTiro);

        DecisionRango reaccion = new DecisionRango("¿Pasó el tiempo de reacción?", () => tiempoViendoTiro, tiempoReaccion, float.PositiveInfinity);
        reaccion.nodoSi = atajar;
        reaccion.nodoNo = leerTiro;

        DecisionBool haciaArco = new DecisionBool("¿El balón va hacia el arco?", () => balonHaciaArco);
        haciaArco.nodoSi = reaccion;
        haciaArco.nodoNo = cubrirAngulo;

        DecisionBool centro = new DecisionBool("¿Puedo salir al centro?", () => centroDisputable);
        centro.nodoSi = new NodoAccion(SalirAlCentro);
        centro.nodoNo = haciaArco;

        // en un penal no alcanza a reaccionar: elige un lado al momento del golpe
        DecisionBool penal = new DecisionBool("¿Es penal?", () => ballInput.tipoGolpeo == TipoGolpeo.Penal);
        penal.nodoSi = new NodoAccion(Estirarse);
        penal.nodoNo = centro;

        arbolArquero = penal;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        if (pelota == null) BuscarPelota();
        if (pelota == null || ballInput == null) return;

        if (!ballInput.jugadaIniciada || !ballInput.isActiveAndEnabled)
        {
            tiempoDesdeGolpe = 0f;
            tiempoViendoTiro = 0f;
            ladoPenalElegido = false;
            bool ajusta = ballInput.PermiteAjusteAntesDelGolpe && ajustePrevio != Vector2.zero;
            AccionActual = ajusta ? Cubrir : Esperar;
            if (ajusta)
            {
                ultimoObjetivo = posicionInicial + ajustePrevio;
                rb.MovePosition(rb.position + Steering.Arrival(rb.position, ultimoObjetivo, velocidadBase, radioLlegada) * dt);
            }
            else rb.linearVelocity = Vector2.zero;
            return;
        }

        tiempoDesdeGolpe += dt;
        if ((!esArquero && EsPaseOCentro && tiempoDesdeGolpe < reaccionAPase) ||
            (esArquero && ballInput.tipoGolpeo == TipoGolpeo.Corner && tiempoDesdeGolpe < tiempoReaccion))
        {
            AccionActual = Esperar;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // 1. Percepción
        Percibir(dt);

        // 2. Decisión (Root.Decide())
        NodoAccion accion = (esArquero ? arbolArquero : arbolDefensor).Decidir();
        AccionActual = accion.Nombre;

        // 3 y 4. Navegación + velocidad
        Vector2 velocidad = esArquero ? VelocidadArquero(accion.Nombre) : VelocidadDefensor(accion.Nombre, dt);

        Vector2 nuevaPos = rb.position + velocidad * dt;
        if (esArquero)
        {
            nuevaPos.y = Mathf.Clamp(nuevaPos.y, posicionInicial.y - salidaEnCentros, posicionInicial.y);
            nuevaPos.x = Mathf.Clamp(nuevaPos.x, centroArcoX - mitadAnchoArco, centroArcoX + mitadAnchoArco);
        }
        rb.MovePosition(nuevaPos);

        if (colorearSegunAccion && sprite != null)
            sprite.color = Color.Lerp(colorOriginal, ColorDeAccion(accion.Nombre), 0.35f);
    }

    // ------------------------------------------------------------------
    // 1. PERCEPCIÓN
    // ------------------------------------------------------------------
    private void Percibir(float dt)
    {
        Vector2 pos = rb.position;
        Vector2 posBalon = pelota.position;
        Vector2 velBalon = pelotaRb != null ? pelotaRb.linearVelocity : Vector2.zero;

        distanciaBalon = Vector2.Distance(pos, posBalon);
        puntoCentro = posBalon + velBalon * 0.16f;
        centroDisputable = esArquero && ballInput.tipoGolpeo == TipoGolpeo.Corner && velBalon.sqrMagnitude > 0.16f
            && Mathf.Abs(puntoCentro.x - centroArcoX) <= mitadAnchoArco + 0.25f
            && puntoCentro.y >= posicionInicial.y - salidaEnCentros - 0.22f && puntoCentro.y <= posicionInicial.y + 0.2f;

        // ¿Soy el defensor de campo (con IA) más cercano al balón?
        soyElMasCercano = true;
        foreach (DefenderAI otro in ConIA)
        {
            if (otro == this || otro.esArquero) continue;
            if (Vector2.Distance(otro.transform.position, posBalon) < distanciaBalon - 0.001f)
            {
                soyElMasCercano = false;
                break;
            }
        }

        balonHaciaArco = velBalon.y > umbralTiro && posBalon.y < pos.y;
        tiempoViendoTiro = balonHaciaArco ? tiempoViendoTiro + dt : 0f;

        vecinos.Clear();
        foreach (DefenderAI otro in ConIA)
        {
            if (otro != this && !otro.esArquero) vecinos.Add(otro.transform.position);
        }
    }

    // ------------------------------------------------------------------
    // 3-4. NAVEGACIÓN Y VELOCIDAD - Defensor de campo
    // ------------------------------------------------------------------
    private Vector2 VelocidadDefensor(string accion, float dt)
    {
        Vector2 pos = rb.position;
        Vector2 posBalon = pelota.position;
        Vector2 deseada;

        switch (accion)
        {
            case Presionar:
            {
                // Muy cerca: Seek al balón. Si la recta está libre la navegación devuelve el
                // mismo balón (sin búsqueda); si hay conos o barrera en medio, los rodea.
                ultimoObjetivo = posBalon;
                Vector2 punto = PuntoDeRuta(pos, posBalon, dt, out _);
                deseada = Steering.Seek(pos, punto, velocidadBase);
                break;
            }

            case Perseguir:
            {
                ultimoObjetivo = posBalon;
                Vector2 punto = PuntoDeRuta(pos, posBalon, dt, out _);
                deseada = Steering.Seek(pos, punto, velocidadBase);
                break;
            }

            case Cubrir:
            {
                // Marca zonal: se para delante del balón, entre el balón y lo que defiende (+Y)
                Vector2 zona = EsPaseOCentro
                    ? posicionInicial + Vector2.ClampMagnitude(posBalon - posicionInicial, distanciaCobertura)
                    : posBalon + Vector2.up * distanciaCobertura;
                ultimoObjetivo = zona;
                Vector2 punto = PuntoDeRuta(pos, zona, dt, out bool tramoFinal);
                deseada = tramoFinal
                    ? Steering.Arrival(pos, punto, velocidadBase, radioLlegada)
                    : Steering.Seek(pos, punto, velocidadBase);
                break;
            }

            default: // Esperar
                ultimoObjetivo = pos;
                return Vector2.zero;
        }

        // Comportamiento de grupo: separación para que no se amontonen.
        // Mientras sigue una ruta A* no se aplica, para que no lo empuje contra un obstáculo.
        bool siguiendoRuta = navegacion != null && navegacion.enabled && navegacion.UsandoAStar;
        if (!siguiendoRuta)
        {
            deseada += Steering.Separacion(pos, vecinos, radioSeparacion) * velocidadBase * pesoSeparacion;
        }
        return Vector2.ClampMagnitude(deseada, velocidadBase);
    }

    // ------------------------------------------------------------------
    // 3-4. VELOCIDAD - Arquero (sin A*)
    // ------------------------------------------------------------------
    private Vector2 VelocidadArquero(string accion)
    {
        Vector2 pos = rb.position;
        Vector2 posBalon = pelota.position;
        float objetivoX;
        float velocidad = velocidadBase;

        switch (accion)
        {
            case Estirarse:
                if (!ladoPenalElegido) ElegirLadoPenal();
                ultimoObjetivo = new Vector2(destinoPenalX, posicionInicial.y);
                return Steering.Arrival(pos, ultimoObjetivo, velocidadEstirada, 0.05f);

            case SalirAlCentro:
                ultimoObjetivo = new Vector2(
                    Mathf.Clamp(puntoCentro.x, centroArcoX - mitadAnchoArco, centroArcoX + mitadAnchoArco),
                    Mathf.Clamp(puntoCentro.y, posicionInicial.y - salidaEnCentros, posicionInicial.y));
                return Steering.Arrival(pos, ultimoObjetivo, velocidadBase * multiplicadorReaccion, radioLlegada);

            case CubrirAngulo:
                objetivoX = centroArcoX + (posBalon.x - centroArcoX) * factorCierreAngulo;
                break;

            case AtajarTiro:
            {
                // Predicción lineal: dónde cruza el balón la línea del arquero
                Vector2 velBalon = pelotaRb != null ? pelotaRb.linearVelocity : Vector2.zero;
                objetivoX = posBalon.x;
                if (velBalon.y > 0.01f)
                {
                    float t = (pos.y - posBalon.y) / velBalon.y;
                    objetivoX = posBalon.x + velBalon.x * t;
                }
                velocidad = velocidadBase * multiplicadorReaccion;
                break;
            }

            default: // Esperar / Leer tiro: se queda donde está
                ultimoObjetivo = pos;
                return Vector2.zero;
        }

        objetivoX = Mathf.Clamp(objetivoX, centroArcoX - mitadAnchoArco, centroArcoX + mitadAnchoArco);
        ultimoObjetivo = new Vector2(objetivoX, posicionInicial.y);
        return Steering.Arrival(pos, ultimoObjetivo, velocidad, radioLlegada);
    }

    private void ElegirLadoPenal()
    {
        ladoPenalElegido = true;
        float r = Random.value;
        if (r < probabilidadCentroPenal)
        {
            destinoPenalX = centroArcoX;
            return;
        }
        float lado = r < probabilidadCentroPenal + (1f - probabilidadCentroPenal) * 0.5f ? -1f : 1f;
        destinoPenalX = centroArcoX + lado * Random.Range(alcanceEstirada.x, alcanceEstirada.y);
    }

    // la llama el partido segun la ronda (cuartos, semi, final)
    public void AplicarDificultad(float factorVelocidad, float reaccionArquero, float velocidadMaxima)
    {
        velocidadBase = Mathf.Min(velocidadBase * factorVelocidad, velocidadMaxima);
        if (esArquero) tiempoReaccion = reaccionArquero;
    }

    private bool EsPaseOCentro => ballInput.tipoGolpeo is TipoGolpeo.Pase or TipoGolpeo.Corner or TipoGolpeo.Ataque;

    // Navegación: si hay componente NavegacionIA lo usa (directo o A*); si no, va directo
    private Vector2 PuntoDeRuta(Vector2 pos, Vector2 objetivo, float dt, out bool tramoFinal)
    {
        if (navegacion == null || !navegacion.enabled)
        {
            tramoFinal = true;
            return objetivo;
        }
        Vector2 punto = navegacion.SiguientePunto(pos, objetivo, dt);
        tramoFinal = navegacion.EnTramoFinal;
        return punto;
    }

    // ------------------------------------------------------------------
    // Obstáculos para A*: barreras (defensores sin IA) + objetos con AIObstacle
    // ------------------------------------------------------------------
    private List<ObstaculoCircular> ObtenerObstaculos()
    {
        obstaculos.Clear();
        foreach (DefenderAI d in Todos)
        {
            if (d == this || d.enabled || !d.gameObject.activeInHierarchy) continue;
            obstaculos.Add(new ObstaculoCircular(d.transform.position, d.radioCuerpo));
        }
        foreach (AIObstacle o in AIObstacle.Todos)
        {
            obstaculos.Add(new ObstaculoCircular(o.transform.position, o.RadioMundo));
        }
        return obstaculos;
    }

    private void BuscarPelota()
    {
        GameObject pelotaObj = GameObject.FindGameObjectWithTag("Pelota");
        if (pelotaObj == null) return;
        pelota = pelotaObj.transform;
        pelotaRb = pelotaObj.GetComponent<Rigidbody2D>();
        ballInput = pelotaObj.GetComponent<BallInput>();
    }

    // ------------------------------------------------------------------
    // Stay permite interceptar si el balón baja mientras aún cruza el cuerpo.
    // ------------------------------------------------------------------
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Pelota")) return;
        registroIntercepcion = false;
        IntentarIntercepcion(collision);
    }

    private void OnTriggerStay2D(Collider2D collision) => IntentarIntercepcion(collision);

    private void IntentarIntercepcion(Collider2D collision)
    {
        if (!collision.gameObject.CompareTag("Pelota")) return;
        if (!collision.TryGetComponent(out BallInput entrada) || !entrada.jugadaIniciada)
        {
            registroIntercepcion = false;
            return;
        }
        if (!entrada.enabled || registroIntercepcion || (!enabled && !bloqueaComoBarrera)) return;
        if (collision.TryGetComponent(out BallPhysics fisica) && fisica.EstaElevadaSobreDefensor(esArquero)) return;
        registroIntercepcion = true;
        if (!esArquero && entrada.tipoGolpeo == TipoGolpeo.Corner && collision.attachedRigidbody != null)
            collision.attachedRigidbody.linearVelocity = new Vector2(rb.position.x < centroArcoX ? -1.7f : 1.7f, -2.8f);
        if (MatchCore.Instancia != null) MatchCore.Instancia.AgitarCamara();
        EventManager.TriggerOnBallStolen(esArquero);
    }

    private static Color ColorDeAccion(string accion)
    {
        switch (accion)
        {
            case Presionar: return new Color(1f, 0.1f, 0.1f);
            case Perseguir: return new Color(1f, 0.5f, 0f);
            case Cubrir: return new Color(0.9f, 0.9f, 0.1f);
            case CubrirAngulo: return new Color(0.2f, 0.8f, 1f);
            case LeerTiro: return new Color(0.6f, 0.4f, 1f);
            case AtajarTiro: return new Color(1f, 0.2f, 0.8f);
            case SalirAlCentro: return new Color(1f, 0.2f, 0.8f);
            default: return new Color(0.55f, 0.55f, 0.55f);
        }
    }

    void OnDrawGizmos()
    {
        if (!Application.isPlaying || !enabled) return;

        // La ruta A* la dibuja el componente NavegacionIA
        Gizmos.color = Color.white;
        Gizmos.DrawLine(transform.position, ultimoObjetivo);
    }
}
