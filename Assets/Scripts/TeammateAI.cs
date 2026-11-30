using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// IA del COMPAÑERO RECEPTOR (Issue #6)
// Percepción -> Árbol de decisión -> Navegación (componente NavegacionIA: A* si hay rivales en medio) -> Velocidad
//
//  ¿Está activado? (el jugador empezó a apuntar o la jugada lo activó)
//    No -> Esperar
//    Sí -> Antes del golpe: ajuste corto de posición hasta iniciar el arrastre.
//          Después del golpe: ¿El balón viene hacia mí?
//            Sí -> Recibir (Arrival al punto donde pasa el balón)
//            No -> ¿Tengo un rival a menos de radioMarca?
//                    Sí -> Desmarcarse (Flee del rival, rodeando obstáculos con A*)
//                    No -> Esperar (ya está libre)
//
// Contrato: targetBall y speed se mantienen. Si puede controlar el balón, emite
// EventManager.TriggerPaseExitoso() una sola vez.
// =====================================================================

[RequireComponent(typeof(Rigidbody2D))]
public class TeammateAI : MonoBehaviour
{
    public const string Esperar = "Esperar";
    public const string Recibir = "Recibir";
    public const string Desmarcarse = "Desmarcarse";

    public Transform targetBall;
    public float speed = 1.5f;

    [Header("Percepción")]
    [Tooltip("Si un rival está a esta distancia o menos, el receptor se desmarca.")]
    public float radioMarca = 1.0f;
    [Tooltip("Distancia máxima a la que reconoce un pase dirigido a él.")]
    public float rangoRecepcion = 6f;
    [Tooltip("Coseno mínimo entre la velocidad del balón y la dirección hacia el receptor (0.9 ≈ 25°).")]
    public float precisionPase = 0.9f;
    public float velocidadMinimaPase = 0.8f;
    [SerializeField, Min(0f)] private float velocidadMaximaControl = 5.2f;

    [Header("Desmarque")]
    [SerializeField] private Vector2 ajustePrevio;
    public float distanciaDesmarque = 1.2f;
    [Tooltip("Radio máximo que se aleja de su posición inicial.")]
    public float radioZona = 1.8f;
    public float radioLlegada = 0.3f;

    [Header("Depuración")]
    public bool colorearSegunAccion = false;

    public string AccionActual { get; private set; } = Esperar;
    public NavegacionIA Navegacion => navegacion;
    public bool Activado => canMove;

    private Rigidbody2D rb;
    private Rigidbody2D pelotaRb;
    private BallInput entrada;
    private SpriteRenderer sprite;
    private Color colorOriginal;
    private bool canMove = false;
    private float radioCuerpo = 0.15f;
    private Vector2 posicionInicial;
    private Vector2 ultimoObjetivo;

    private NodoArbol arbol;
    private NavegacionIA navegacion;
    private readonly List<ObstaculoCircular> obstaculos = new List<ObstaculoCircular>();

    // Percepción
    private bool balonVieneHaciaMi;
    private float distanciaRivalMasCercano;
    private Vector2 posRivalMasCercano;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) colorOriginal = sprite.color;
        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null) radioCuerpo = col.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);
    }

    void OnEnable()
    {
        EventManager.OnPlayerStartedAiming += StartMoving;
    }

    void OnDisable()
    {
        EventManager.OnPlayerStartedAiming -= StartMoving;
    }

    void Start()
    {
        posicionInicial = rb.position;
        navegacion = GetComponent<NavegacionIA>();   // componente agregado en el Inspector
        if (navegacion != null) navegacion.Inicializar(radioCuerpo, ObtenerObstaculos);
        ConstruirArbol();
    }

    private void ConstruirArbol()
    {
        NodoAccion esperar = new NodoAccion(Esperar);
        NodoAccion recibir = new NodoAccion(Recibir);
        NodoAccion desmarcarse = new NodoAccion(Desmarcarse);

        DecisionRango marcado = new DecisionRango("¿Rival cerca?", () => distanciaRivalMasCercano, 0f, radioMarca);
        marcado.nodoSi = desmarcarse;
        marcado.nodoNo = esperar;

        DecisionBool viene = new DecisionBool("¿El balón viene hacia mí?", () => balonVieneHaciaMi);
        viene.nodoSi = recibir;
        viene.nodoNo = marcado;

        DecisionBool activado = new DecisionBool("¿Activado?", () => canMove);
        activado.nodoSi = viene;
        activado.nodoNo = esperar;

        arbol = activado;
    }

    // Se mantiene el nombre original (lo llama el evento OnPlayerStartedAiming)
    private void StartMoving()
    {
        if (!canMove) Activar();
    }

    // Activa al receptor desde la jugada de pase (o la escena de prueba)
    public void Activar()
    {
        BuscarPelota();
        posicionInicial = rb != null ? rb.position : (Vector2)transform.position;
        if (navegacion != null) navegacion.Reiniciar();
        canMove = true;
    }

    public void Desactivar()
    {
        canMove = false;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (targetBall == null) BuscarPelota();
        if (targetBall == null || entrada == null || arbol == null) return;

        if (!entrada.jugadaIniciada || !entrada.isActiveAndEnabled)
        {
            bool ajusta = canMove && entrada.PermiteAjusteAntesDelGolpe && ajustePrevio != Vector2.zero;
            AccionActual = ajusta ? Desmarcarse : Esperar;
            if (ajusta)
            {
                ultimoObjetivo = posicionInicial + ajustePrevio;
                rb.MovePosition(rb.position + Steering.Arrival(rb.position, ultimoObjetivo, speed, radioLlegada) * dt);
            }
            else rb.linearVelocity = Vector2.zero;
            return;
        }

        Percibir();

        NodoAccion accion = arbol.Decidir();
        AccionActual = accion.Nombre;

        Vector2 velocidad = CalcularVelocidad(accion.Nombre, dt);
        rb.MovePosition(rb.position + velocidad * dt);

        if (colorearSegunAccion && sprite != null)
        {
            sprite.color = accion.Nombre == Recibir ? new Color(0.2f, 1f, 0.4f)
                         : accion.Nombre == Desmarcarse ? new Color(0.2f, 0.6f, 1f)
                         : colorOriginal;
        }
    }

    private void Percibir()
    {
        Vector2 pos = rb.position;
        Vector2 posBalon = targetBall.position;
        Vector2 velBalon = pelotaRb != null ? pelotaRb.linearVelocity : Vector2.zero;

        Vector2 haciaMi = pos - posBalon;
        balonVieneHaciaMi = velBalon.magnitude > velocidadMinimaPase
                            && haciaMi.magnitude < rangoRecepcion
                            && Vector2.Dot(velBalon.normalized, haciaMi.normalized) > precisionPase;

        distanciaRivalMasCercano = float.PositiveInfinity;
        foreach (DefenderAI rival in DefenderAI.Todos)
        {
            if (!rival.gameObject.activeInHierarchy || rival.esArquero) continue;
            float d = Vector2.Distance(pos, rival.transform.position);
            if (d < distanciaRivalMasCercano)
            {
                distanciaRivalMasCercano = d;
                posRivalMasCercano = rival.transform.position;
            }
        }
    }

    private Vector2 CalcularVelocidad(string accion, float dt)
    {
        Vector2 pos = rb.position;

        switch (accion)
        {
            case Recibir:
            {
                // Punto de la trayectoria del balón más cercano a mí (proyección sobre su recta)
                Vector2 posBalon = targetBall.position;
                Vector2 dir = pelotaRb.linearVelocity.normalized;
                float t = Mathf.Max(0f, Vector2.Dot(pos - posBalon, dir));
                Vector2 puntoRecepcion = posBalon + dir * t;
                ultimoObjetivo = posicionInicial + Vector2.ClampMagnitude(puntoRecepcion - posicionInicial, radioZona);
                return Steering.Arrival(pos, ultimoObjetivo, speed, radioLlegada);
            }

            case Desmarcarse:
            {
                // Flee del rival más cercano, pero sin salir de su zona
                Vector2 huida = Steering.Flee(pos, posRivalMasCercano, 1f);
                Vector2 destino = pos + huida * distanciaDesmarque;
                Vector2 desdeCasa = destino - posicionInicial;
                if (desdeCasa.magnitude > radioZona) destino = posicionInicial + desdeCasa.normalized * radioZona;

                ultimoObjetivo = destino;
                if (navegacion == null || !navegacion.enabled)
                    return Steering.Arrival(pos, destino, speed, radioLlegada);

                Vector2 punto = navegacion.SiguientePunto(pos, destino, dt);
                return navegacion.EnTramoFinal
                    ? Steering.Arrival(pos, punto, speed, radioLlegada)
                    : Steering.Seek(pos, punto, speed);
            }

            default:
                ultimoObjetivo = pos;
                return Vector2.zero;
        }
    }

    // Para el receptor todos los rivales son obstáculos (con o sin IA)
    private List<ObstaculoCircular> ObtenerObstaculos()
    {
        obstaculos.Clear();
        foreach (DefenderAI d in DefenderAI.Todos)
        {
            if (!d.gameObject.activeInHierarchy) continue;
            CircleCollider2D col = d.GetComponent<CircleCollider2D>();
            float r = col != null ? col.radius * Mathf.Max(d.transform.lossyScale.x, d.transform.lossyScale.y) : 0.15f;
            obstaculos.Add(new ObstaculoCircular(d.transform.position, r));
        }
        foreach (AIObstacle o in AIObstacle.Todos)
        {
            obstaculos.Add(new ObstaculoCircular(o.transform.position, o.RadioMundo));
        }
        return obstaculos;
    }

    private void BuscarPelota()
    {
        if (targetBall == null)
        {
            GameObject ball = GameObject.FindGameObjectWithTag("Pelota");
            if (ball != null) targetBall = ball.transform;
        }
        if (targetBall != null)
        {
            pelotaRb = targetBall.GetComponent<Rigidbody2D>();
            entrada = targetBall.GetComponent<BallInput>();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision) => IntentarRecepcion(collision);

    private void OnTriggerStay2D(Collider2D collision) => IntentarRecepcion(collision);

    private void IntentarRecepcion(Collider2D collision)
    {
        if (!canMove || collision.transform != targetBall || entrada == null ||
            !entrada.isActiveAndEnabled || !entrada.jugadaIniciada ||
            entrada.tipoGolpeo is not (TipoGolpeo.Pase or TipoGolpeo.Corner or TipoGolpeo.Ataque)) return;
        if (collision.TryGetComponent(out BallPhysics fisica) && fisica.EstaElevadaSobreDefensor()) return;
        if (pelotaRb.linearVelocity.sqrMagnitude > velocidadMaximaControl * velocidadMaximaControl) return;

        canMove = false;
        pelotaRb.linearVelocity = Vector2.zero;
        pelotaRb.angularVelocity = 0f;

        EventManager.TriggerPaseExitoso();
    }

    void OnDrawGizmos()
    {
        if (!Application.isPlaying || !canMove) return;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position, ultimoObjetivo);
    }
}
