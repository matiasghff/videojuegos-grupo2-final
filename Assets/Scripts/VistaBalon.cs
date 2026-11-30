using TMPro;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class VistaBalon : MonoBehaviour
{
    [SerializeField] private SpriteRenderer jugador;
    [SerializeField] private Sprite quieto;
    [SerializeField] private Sprite pasoA;
    [SerializeField] private Sprite pasoB;
    [SerializeField] private Sprite patada;
    [SerializeField] private Canvas prefabAviso;

    private BallInput entrada;
    private Rigidbody2D cuerpo;
    private Canvas aviso;
    private TextMeshProUGUI textoAviso;
    private Vector3 offsetJugador;
    private Vector3 escalaJugador;
    private Vector3 ubicacionJugador;
    private float tiempoPatada;
    private float tiempoAviso;
    private bool pateo;
    private bool entradaActiva;
    private bool mostroResultado;

    void Awake()
    {
        entrada = GetComponent<BallInput>();
        cuerpo = GetComponent<Rigidbody2D>();
        if (entrada == null) return;
        if (jugador == null || prefabAviso == null)
        {
            Debug.LogError("Falta asignar el jugador o el aviso en VistaBalon.", this);
            enabled = false;
            return;
        }
        offsetJugador = jugador.transform.localPosition;
        escalaJugador = jugador.transform.localScale;
    }

    void OnEnable()
    {
        if (entrada == null) return;
        entradaActiva = false;
        pateo = false;
        mostroResultado = false;
        ActualizarUbicacionJugador();
        jugador.gameObject.SetActive(true);
        EventManager.OnGolAnotado += AlGol;
        EventManager.OnBallStolen += AlRobo;
        EventManager.OnBalonPerdido += AlFallo;
        EventManager.OnRegateExitoso += AlRegate;
        EventManager.OnPaseExitoso += AlPase;
    }

    void OnDisable()
    {
        EventManager.OnGolAnotado -= AlGol;
        EventManager.OnBallStolen -= AlRobo;
        EventManager.OnBalonPerdido -= AlFallo;
        EventManager.OnRegateExitoso -= AlRegate;
        EventManager.OnPaseExitoso -= AlPase;
        if (jugador != null) jugador.gameObject.SetActive(false);
        if (aviso != null) aviso.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (aviso != null) Destroy(aviso.gameObject);
    }

    void LateUpdate()
    {
        if (entrada == null) return;

        if (entrada.enabled && !entradaActiva)
        {
            mostroResultado = false;
            if (aviso != null) aviso.gameObject.SetActive(false);
        }
        entradaActiva = entrada.enabled;
        bool golpeando = !entrada.modoDribbling && entrada.jugadaIniciada;
        // En la tanda se reinicia el input tras el resultado, antes de ocultar el balón.
        if (pateo && !entradaActiva) golpeando = true;
        if (!golpeando) ActualizarUbicacionJugador();
        if (golpeando && !pateo) tiempoPatada = 0.24f;
        pateo = golpeando;

        // El futbolista no gira ni crece junto con el balón.
        jugador.transform.SetPositionAndRotation(ubicacionJugador, Quaternion.identity);
        Vector3 escalaBalon = transform.lossyScale;
        jugador.transform.localScale = new Vector3(
            escalaJugador.x / escalaBalon.x, escalaJugador.y / escalaBalon.y, escalaJugador.z);

        bool corriendo = entrada.modoDribbling && cuerpo.linearVelocity.sqrMagnitude > 0.01f;
        jugador.sprite = tiempoPatada > 0f ? patada :
            corriendo ? VistaFutbolista.CuadroDeCarrera(pasoA, pasoB) : quieto;
        tiempoPatada -= Time.deltaTime;

        if (aviso != null && aviso.gameObject.activeSelf)
        {
            tiempoAviso -= Time.deltaTime;
            if (tiempoAviso <= 0f) aviso.gameObject.SetActive(false);
        }
    }

    private void ActualizarUbicacionJugador()
    {
        ubicacionJugador = transform.position + offsetJugador;
        tiempoPatada = 0f;
    }

    private void AlGol()
    {
        if (!entrada.modoDribbling && entrada.tipoGolpeo != TipoGolpeo.Pase) Mostrar("¡GOL!");
    }

    private void AlRobo() => Mostrar("INTERCEPCIÓN");
    private void AlFallo() => Mostrar("JUGADA PERDIDA");

    private void AlRegate()
    {
        if (entrada.modoDribbling) Mostrar("REGATE COMPLETO");
    }

    private void AlPase()
    {
        if (entrada.tipoGolpeo == TipoGolpeo.Pase || entrada.tipoGolpeo == TipoGolpeo.Corner) Mostrar("PASE RECIBIDO");
    }

    private void Mostrar(string mensaje)
    {
        if (mostroResultado || (!entrada.enabled && !entradaActiva && !entrada.jugadaIniciada)) return;
        mostroResultado = true;
        if (aviso == null)
        {
            aviso = Instantiate(prefabAviso);
            textoAviso = aviso.GetComponentInChildren<TextMeshProUGUI>();
        }
        textoAviso.text = mensaje;
        aviso.gameObject.SetActive(true);
        tiempoAviso = 0.85f;
    }
}
