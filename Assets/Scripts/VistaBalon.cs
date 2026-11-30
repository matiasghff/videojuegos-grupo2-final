using TMPro;
using UnityEngine;

public class VistaBalon : MonoBehaviour
{
    [SerializeField] private Transform esfera;
    [SerializeField] private SpriteRenderer sombra;
    [SerializeField] private SpriteRenderer jugador;
    [SerializeField] private Sprite quieto;
    [SerializeField] private Sprite patada;
    [SerializeField] private Canvas prefabAviso;

    private Sprite quietoOriginal;
    private Sprite patadaOriginal;

    private BallInput entrada;
    private BallPhysics fisica;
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
    private float centroEnSuelo;
    private Color colorSombra;

    public Vector2 CentroBalonVisible => esfera.position;

    void Awake()
    {
        entrada = GetComponent<BallInput>();
        if (entrada == null) return;
        if (esfera == null || sombra == null || jugador == null || prefabAviso == null)
        {
            Debug.LogError("Falta asignar la esfera, la sombra, el jugador o el aviso en VistaBalon.", this);
            enabled = false;
            return;
        }
        fisica = GetComponent<BallPhysics>();
        centroEnSuelo = esfera.localPosition.y * Mathf.Abs(transform.lossyScale.y);
        colorSombra = sombra.color;
        offsetJugador = jugador.transform.localPosition;
        escalaJugador = jugador.transform.localScale;
    }

    void OnEnable()
    {
        if (entrada == null) return;
        entradaActiva = false;
        pateo = false;
        mostroResultado = false;
        DibujarBalon(0f);
        ActualizarUbicacionJugador();
        jugador.gameObject.SetActive(!entrada.modoDribbling);
        EventManager.OnGolAnotado += AlGol;
        EventManager.OnBallStolen += AlRobo;
        EventManager.OnAtajada += AlAtajar;
        EventManager.OnBalonPerdido += AlFallo;
        EventManager.OnRegateExitoso += AlRegate;
        EventManager.OnPaseExitoso += AlPase;
    }

    void OnDisable()
    {
        EventManager.OnGolAnotado -= AlGol;
        EventManager.OnBallStolen -= AlRobo;
        EventManager.OnAtajada -= AlAtajar;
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

        DibujarBalon(fisica.AlturaVisual);
        if (entrada.enabled && !entradaActiva)
        {
            mostroResultado = false;
            if (aviso != null) aviso.gameObject.SetActive(false);
        }
        entradaActiva = entrada.enabled;
        jugador.gameObject.SetActive(!entrada.modoDribbling);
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

        jugador.sprite = tiempoPatada > 0f ? patada : quieto;
        tiempoPatada -= Time.deltaTime;

        if (aviso != null && aviso.gameObject.activeSelf)
        {
            tiempoAviso -= Time.deltaTime;
            if (tiempoAviso <= 0f) aviso.gameObject.SetActive(false);
        }
    }

    // en la tanda el que patea puede ser el rival
    public void CambiarPateador(Sprite nuevoQuieto, Sprite nuevaPatada)
    {
        if (quietoOriginal == null)
        {
            quietoOriginal = quieto;
            patadaOriginal = patada;
        }
        if (nuevoQuieto != null) quieto = nuevoQuieto;
        if (nuevaPatada != null) patada = nuevaPatada;
    }

    public void RestaurarPateador()
    {
        if (quietoOriginal == null) return;
        quieto = quietoOriginal;
        patada = patadaOriginal;
        quietoOriginal = null;
        patadaOriginal = null;
    }

    private void DibujarBalon(float altura)
    {
        Vector3 suelo = transform.position;
        sombra.transform.SetPositionAndRotation(suelo, Quaternion.identity);
        esfera.position = suelo + Vector3.up * (centroEnSuelo + altura);
        Color color = colorSombra;
        color.a *= Mathf.Lerp(1f, 0.8f, Mathf.Clamp01(altura));
        sombra.color = color;
    }

    private void ActualizarUbicacionJugador()
    {
        Vector3 pie = transform.position;
        if (fisica.Entrando) pie = new Vector3(fisica.PieEntrada.x, fisica.PieEntrada.y, pie.z);
        ubicacionJugador = pie + offsetJugador;
        tiempoPatada = 0f;
    }

    private void AlGol()
    {
        if (!entrada.modoDribbling && entrada.tipoGolpeo != TipoGolpeo.Pase) Mostrar("¡GOL!");
    }

    private void AlRobo() => Mostrar(entrada.tipoGolpeo == TipoGolpeo.Corner ? "DESPEJE" : "INTERCEPCIÓN");
    private void AlAtajar() => Mostrar("ATAJADA");
    private void AlFallo() => Mostrar("JUGADA PERDIDA");

    private void AlRegate()
    {
        if (entrada.modoDribbling) Mostrar("REGATE COMPLETO");
    }

    private void AlPase()
    {
        if (entrada.tipoGolpeo is TipoGolpeo.Pase or TipoGolpeo.Corner or TipoGolpeo.Ataque) Mostrar("PASE RECIBIDO");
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
