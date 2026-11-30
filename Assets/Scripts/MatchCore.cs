using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(AudioSource))]
public class MatchCore : MonoBehaviour
{
    public static MatchCore Instancia;

    private enum Fase { Inicio, Simulacion, PreviaJugada, Jugada, ResolviendoJugada, Entretiempo, Desempate, Resultado, Reiniciando }
    private enum TipoJugada { Tiro, Regate, Pase, TiroLibre, Corner }
    private enum ResultadoJugada { Gol, Regate, Pase, Fallo }

    private static readonly string[] rondas = { "Cuartos de final", "Semifinal", "Final" };
    private const float SegundosPorMinuto = 0.5f;
    private const int ProbabilidadMinima = 40;
    private const int PenalizacionPorFallo = 15;
    private const int ProbabilidadRemateTrasExito = 85;

    [Header("UI General")]
    public TextMeshProUGUI textoNarrativo;
    public TextMeshProUGUI textoMarcadorHUD;
    public ScrollRect scrollRelatoRect;
    [SerializeField] private CanvasGroup visibilidadRelato;
    public GameObject panelDecision;
    public TextMeshProUGUI tituloPausa;
    [SerializeField] private TextMeshProUGUI textoRitmo;

    [SerializeField] private MatchPhaseUI gestorFasesUI;

    [Header("Formaciones Visuales")]
    public FormationVisualizer formacionesVisuales;

    [Header("Cámaras")]
    public GameObject camaraGeneral;
    public GameObject camaraAreaRival;
    public GameObject camaraMedioCampo;

    [Header("Escenario y Físicas")]
    public BallInput ballInput;
    [SerializeField] private DefenderAI defensorPrefab;
    [SerializeField] private DefenderAI arqueroPrefab;
    [SerializeField] private DefenderAI barreraPrefab;
    public GameObject checkpointRegate; 
    [SerializeField] private VistaMetaRegate vistaMetaRegate;
    [SerializeField] private JugadaEspecial[] variantesPase;
    [SerializeField] private JugadaEspecial prefabPelotaParada;
    [SerializeField] private JugadaEspecial[] variantesCorner;

    [Header("Zona de tiro (desde el centro de la cancha; el arco esta en +4.5)")]
    [SerializeField] private Vector2 zonaTiroY = new Vector2(2.2f, 3.3f);
    [SerializeField] private float zonaTiroAncho = 1.8f;
    [SerializeField] private Vector2 metaRegateY = new Vector2(2.0f, 3.0f);
    [Tooltip("Distancia entre el balon y los defensores que tapan el tiro.")]
    [SerializeField] private Vector2 distanciaBarrera = new Vector2(0.95f, 1.35f);

    [Header("Dificultad por ronda (cuartos, semifinal, final)")]
    [SerializeField] private float[] velocidadRivalPorRonda = { 1f, 1.08f, 1.16f };
    [SerializeField] private float[] reaccionArqueroPorRonda = { 0.3f, 0.22f, 0.15f };
    [Tooltip("Tope de velocidad de los defensores respecto al regate del jugador.")]
    [SerializeField, Range(0.5f, 1f)] private float topeVelocidadRegate = 0.92f;

    [Header("Anclas de Posición")]
    public Transform anclaCanchaCronologia; 
    public Transform anclaCanchaJugada;     

    [Header("Límites Exactos de Cancha")]
    public float limiteAncho = 3.0f; 
    public float limiteAlto = 4.5f;  

    [Header("Pantalla de Inicio")]
    public GameObject panelInicio;
    public TMP_InputField inputNombreEquipo;
    
    [Header("Nombres de Equipos")]
    public string nombreMiEquipo = "CHILE";
    public string nombreRival = "ALEMANIA";
    [SerializeField] private string rivalSemifinal = "FRANCIA";
    [SerializeField] private string rivalFinal = "BRASIL";
    [SerializeField] private TandaPenales tandaPenales;

    [Header("Gestión de Esfuerzo")]
    public Slider barraEsfuerzo;
    [SerializeField] private TextMeshProUGUI textoEstamina;
    public Button botonBajo;
    public Button botonNormal;
    public Button botonAlto;

    [Header("Gestión de Audios")]
    public AudioClip audioGol;
    public AudioClip audioRegateExitoso;
    public AudioClip audioFallo;
    public AudioClip audioClickBoton;
    [SerializeField] private TextMeshProUGUI textoMusica;
    
    private AudioSource audioSource;
    private GameObject canchaContenedor; 
    private GameObject camaraActivaActual;
    private Coroutine sacudida;
    private Transform camaraSacudida;
    private Vector3 posicionAntesDeSacudir;
    
    private readonly RecursosJugador recursos = new RecursosJugador();
    private int intervaloActual = 15;
    private float costoActual = 0.4f;
    
    private int minutoActual = 0;
    private int golesFavor = 0;
    private int golesContra = 0;
    private int oportunidades = 0;
    private int oportunidadesAprovechadas = 0;
    private Fase fase = Fase.Inicio;
    private int ronda;
    private bool ganoRonda;
    private string historialCompleto = "";
    private int minutosDesdeOportunidad;
    private float segundosAcumulados;
    private int ritmo = 1;
    private int probabilidadIntervencion = 100;
    private JugadaEspecial ultimoPase;
    private JugadaEspecial ultimoCorner;
    private TipoJugada tipoJugadaActual;
    private JugadaEspecial jugadaEspecialActiva;

    private bool PuedeAvanzar => ganoRonda && ronda < rondas.Length - 1;
    public string RivalActual => ronda == 0 ? nombreRival : ronda == 1 ? rivalSemifinal : rivalFinal;

    private float tiempoDetenido = 0f;

    private List<GameObject> defensoresClonados = new List<GameObject>();

    private string[] textosFalloNeutral = {
        "Fuerte disputa en medioterreno, el balón se pierde por línea lateral.",
        "Infracción táctica en el centro del campo. El árbitro pide calma.",
        "Mala entrega en la salida, regalamos la posesión.",
        "El equipo repliega intentando cerrar los espacios al rival.",
        "Posesión larga sin profundidad. La defensa rival cierra filas.",
        "Un pelotazo sin destino que termina mansamente en las manos del arquero.",
        "Falta dura. Tiro libre indirecto que no genera peligro."
    };
    
    private string[] textosGolRival = {
        "¡GOL DEL RIVAL! Un contragolpe fulminante que nos deja sin respuestas.",
        "¡GOL DEL RIVAL! Disparo cruzado e inatajable. Un balde de agua fría.",
        "¡GOL DEL RIVAL! Error en la marca durante un tiro de esquina y la mandan a guardar.",
        "¡GOL DEL RIVAL! Excepcional jugada colectiva que termina en la red."
    };

    private string[] textosGolFavorAuto = {
        "¡GOOOOOOOOL! Apareció nuestro artillero para empujarla tras un centro preciso.",
        "¡GOOOOOOOOLAZO! Tiro libre al ángulo, una verdadera obra de arte.",
        "¡GOOOOOOOOL! Presión alta efectiva, forzamos el error y cobramos por caja.",
        "¡GOOOOOOOOL! Jugada de laboratorio en un córner que culmina en festejo."
    };

    void Awake()
    {
        Instancia = this;
    }

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (formacionesVisuales != null) canchaContenedor = formacionesVisuales.gameObject;
        EsconderElementosFisicos();

        if (panelDecision != null) panelDecision.SetActive(false);
        gestorFasesUI.OcultarPaneles();
        SetVisibilidadCronologia(false);

        if (panelInicio != null) panelInicio.SetActive(true);
        if (formacionesVisuales != null) formacionesVisuales.MostrarFichas(false);
        AudioJuego.Instancia?.ModoMenu();
        ActualizarTextoMusica();
    }

    public void AlternarMusica()
    {
        AudioJuego audio = AudioJuego.Instancia;
        if (audio == null)
        {
            Debug.LogError("Falta el prefab AudioJuego en la escena.", this);
            return;
        }
        audio.SetMusica(!audio.MusicaEncendida);
        ActualizarTextoMusica();
    }

    private void ActualizarTextoMusica()
    {
        if (textoMusica != null && AudioJuego.Instancia != null)
            textoMusica.text = AudioJuego.Instancia.MusicaEncendida ? "Música: sí" : "Música: no";
    }

    public void BotonEmpezarPartido()
    {
        if (fase != Fase.Inicio) return;
        if (inputNombreEquipo != null && !string.IsNullOrEmpty(inputNombreEquipo.text)) nombreMiEquipo = inputNombreEquipo.text;
        IniciarRonda();
    }

    private void IniciarRonda()
    {
        DetenerRondaActual();
        fase = Fase.Simulacion;
        minutoActual = 0;
        golesFavor = 0;
        golesContra = 0;
        oportunidades = 0;
        oportunidadesAprovechadas = 0;
        ganoRonda = false;
        minutosDesdeOportunidad = 0;
        segundosAcumulados = 0f;
        ritmo = 1;
        probabilidadIntervencion = 100;
        ActualizarTextoRitmo();
        historialCompleto = "";
        gestorFasesUI.OcultarPaneles();
        EsconderElementosFisicos();
        if (panelDecision != null) panelDecision.SetActive(false);
        if (panelInicio != null) panelInicio.SetActive(false);

        SetVisibilidadCronologia(true);
        ActualizarMarcador();
        RegistrarEvento("<color=#FFD700><b>¡PITAZO INICIAL! Arranca la ilusión en este estadio.</b></color>");
        
        DesplazarCanchaYCamara(camaraGeneral, anclaCanchaCronologia);
        recursos.ReiniciarEstamina();
        ActualizarEstaminaUI();
        if (botonNormal != null) botonNormal.interactable = true;
        if (botonAlto != null) botonAlto.interactable = true;
        SetModoNormal();
        
        if (formacionesVisuales != null) formacionesVisuales.MostrarFichas(true);
        AudioJuego.Instancia?.ModoPartido();
    }

    void Update()
    {
        if (ProcesarEntrada()) return;

        if (fase == Fase.Simulacion)
            ActualizarReloj(Time.deltaTime);
        else if (fase == Fase.Jugada && ballInput != null && ballInput.gameObject.activeInHierarchy)
        {
            if (anclaCanchaJugada == null || !ballInput.jugadaIniciada) return;
            
            Vector2 pos = ballInput.transform.position;
            Rigidbody2D rb = ballInput.GetComponent<Rigidbody2D>();
            
            float xRelativo = pos.x - anclaCanchaJugada.position.x;
            float yRelativo = pos.y - anclaCanchaJugada.position.y;

            if (Mathf.Abs(xRelativo) > limiteAncho)
            {
                EventManager.TriggerOnBalonPerdido(); 
                return;
            }
            
            if (yRelativo < -limiteAlto)
            {
                EventManager.TriggerOnBalonPerdido();
                return;
            }

            if (yRelativo > limiteAlto)
            {
                if (xRelativo > -0.8f && xRelativo < 0.8f)
                {
                    if (yRelativo > limiteAlto + 0.7f) EventManager.TriggerOnBalonPerdido();
                }
                else
                {
                    EventManager.TriggerOnBalonPerdido();
                    return;
                }
            }

            if (rb != null)
            {
                if (!ballInput.modoDribbling && rb.linearVelocity.sqrMagnitude < 0.04f)
                {
                    tiempoDetenido += Time.deltaTime;
                    if (tiempoDetenido > 0.5f)
                    {
                        EventManager.TriggerOnBalonPerdido();
                        return;
                    }
                }
                else
                {
                    tiempoDetenido = 0f;
                }
            }

            if (ballInput.modoDribbling && checkpointRegate != null && checkpointRegate.activeInHierarchy)
            {
                if (pos.y >= checkpointRegate.transform.position.y)
                {
                    EventManager.TriggerOnRegateExitoso();
                    return;
                }
            }
        }
    }

    private bool ProcesarEntrada()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
            return true;
        }

        if (fase != Fase.Inicio && fase != Fase.Reiniciando && Input.GetKeyDown(KeyCode.Backspace))
        {
            VolverAlInicio();
            return true;
        }

        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        return shift && AplicarAtajosDemo(Input.GetKeyDown(KeyCode.N), Input.GetKeyDown(KeyCode.R),
            Input.GetKeyDown(KeyCode.G));
    }

    private bool AplicarAtajosDemo(bool saltar, bool darRecursos, bool ganar)
    {
        if (fase == Fase.Inicio || fase == Fase.Reiniciando ||
            (inputNombreEquipo != null && inputNombreEquipo.isFocused)) return false;

        if (ganar && fase != Fase.Resultado)
        {
            GanarPartidoDemo();
            return true;
        }

        if (saltar && ronda < rondas.Length - 1)
        {
            ronda++;
            IniciarRonda();
            return true;
        }

        if (darRecursos)
        {
            recursos.DarRecursosDemo();
            ActualizarEstaminaUI();
            if (botonNormal != null) botonNormal.interactable = true;
            if (botonAlto != null) botonAlto.interactable = true;

            if ((fase == Fase.PreviaJugada || fase == Fase.Jugada) && ballInput != null)
                AplicarAtributosAlBalon(recursos.AtributosEfectivos());

            if (fase == Fase.Resultado) gestorFasesUI.ActualizarAtributos();
            RegistrarEvento($"Atajo: stamina al 100% y +{RecursosJugador.XPPorPartido} XP.");
            return true;
        }

        return false;
    }

    void OnEnable() 
    { 
        EventManager.OnGolAnotado += EventoGol;
        EventManager.OnBalonPerdido += EventoFallo; 
        EventManager.OnBallStolen += EventoRobo;
        EventManager.OnAtajada += EventoAtajada;
        EventManager.OnRegateExitoso += EventoRegate;
        EventManager.OnPaseExitoso += EventoPase;
    }
    
    void OnDisable() 
    { 
        EventManager.OnGolAnotado -= EventoGol;
        EventManager.OnBalonPerdido -= EventoFallo;
        EventManager.OnBallStolen -= EventoRobo;
        EventManager.OnAtajada -= EventoAtajada;
        EventManager.OnRegateExitoso -= EventoRegate;
        EventManager.OnPaseExitoso -= EventoPase;
    }

    private void ReproducirSonido(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, AudioJuego.VolumenSonidos);
    }

    public void AgitarCamara()
    {
        if (camaraActivaActual == null) return;
        DetenerSacudida();
        camaraSacudida = camaraActivaActual.transform;
        posicionAntesDeSacudir = camaraSacudida.localPosition;
        sacudida = StartCoroutine(RutinaShake());
    }

    private void DetenerSacudida()
    {
        if (sacudida == null) return;
        StopCoroutine(sacudida);
        camaraSacudida.localPosition = posicionAntesDeSacudir;
        sacudida = null;
    }

    private IEnumerator RutinaShake()
    {
        float elapsed = 0f;
        while(elapsed < 0.2f)
        {
            camaraSacudida.localPosition = posicionAntesDeSacudir + (Vector3)(Random.insideUnitCircle * 0.15f);
            elapsed += Time.deltaTime;
            yield return null;
        }
        camaraSacudida.localPosition = posicionAntesDeSacudir;
        sacudida = null;
    }

    private void RegistrarEvento(string texto)
    {
        if (string.IsNullOrEmpty(historialCompleto)) historialCompleto = texto;
        else historialCompleto += "\n\n" + texto;

        if (textoNarrativo != null)
        {
            textoNarrativo.text = historialCompleto;
            StartCoroutine(BajarScrollAutomatico());
        }
    }

    private IEnumerator BajarScrollAutomatico()
    {
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();
        if (scrollRelatoRect != null) scrollRelatoRect.verticalNormalizedPosition = 0f;
    }

    private void ActualizarMarcador()
    {
        textoMarcadorHUD.text =
            $"<size=70%><color=#9AA4B8>{rondas[ronda].ToUpper()}</color></size>     " +
            $"<b>{nombreMiEquipo}</b>  <mark=#46A3E255>  {golesFavor}  </mark><color=#5A6478> - </color><mark=#D9524C55>  {golesContra}  </mark>  <b>{RivalActual}</b>" +
            $"     <color=#FFD45A>{minutoActual}'</color>";
    }

    private void SetVisibilidadCronologia(bool visible)
    {
        visibilidadRelato.alpha = visible ? 1f : 0f;
        visibilidadRelato.interactable = visible;
        visibilidadRelato.blocksRaycasts = visible;
    }

    private void DesplazarCanchaYCamara(GameObject camaraActiva, Transform anclaDestino)
    {
        if (canchaContenedor != null && anclaDestino != null) canchaContenedor.transform.position = anclaDestino.position;

        if (camaraGeneral != null) camaraGeneral.SetActive(false);
        if (camaraAreaRival != null) camaraAreaRival.SetActive(false);
        if (camaraMedioCampo != null) camaraMedioCampo.SetActive(false);
        
        if (camaraActiva != null) 
        {
            camaraActiva.SetActive(true);
            camaraActivaActual = camaraActiva;
        }
    }

    private void EsconderElementosFisicos()
    {
        if (ballInput != null) 
        {
            if (ballInput.widgetImpactoPanel != null) ballInput.widgetImpactoPanel.SetActive(false);
            ballInput.ResetearEstadoInput();
            ballInput.multiplicadorFuerza = 1f;
            ballInput.multiplicadorPrecision = 1f;
            ballInput.multiplicadorVelocidad = 1f;
            ballInput.tipoGolpeo = TipoGolpeo.Tiro;
            ballInput.Llegada = LlegadaBalon.Quieto;
            ballInput.DesplazamientoEntrada = Vector2.zero;
            ballInput.enabled = false;
            ballInput.gameObject.SetActive(false); 
        }

        // Limpiamos los clones generados
        foreach (GameObject def in defensoresClonados)
        {
            if (def == null) continue;
            def.SetActive(false);
            Destroy(def);
        }
        defensoresClonados.Clear();

        if (jugadaEspecialActiva != null)
        {
            jugadaEspecialActiva.gameObject.SetActive(false);
            Destroy(jugadaEspecialActiva.gameObject);
            jugadaEspecialActiva = null;
        }

        if (checkpointRegate != null) checkpointRegate.SetActive(false);
    }

    private void GenerarEventoAutonomo()
    {
        int prob = Random.Range(0, 100);
        if (prob < 10) 
        {
            golesContra++;
            ActualizarMarcador();
            ReproducirSonido(audioFallo);
            AgitarCamara();
            ControlFestejo.Festejar(false);
            string txt = textosGolRival[Random.Range(0, textosGolRival.Length)];
            RegistrarEvento($"<color=#FF5252><b>Minuto {minutoActual}':</b> {txt}</color>");
        }
        else if (prob < 20) 
        {
            golesFavor++;
            ActualizarMarcador();
            ReproducirSonido(audioGol);
            ControlFestejo.Festejar(true);
            string txt = textosGolFavorAuto[Random.Range(0, textosGolFavorAuto.Length)];
            RegistrarEvento($"<color=#FFD700><b>Minuto {minutoActual}':</b> {txt}</color>");
        }
        else 
        {
            string txt = textosFalloNeutral[Random.Range(0, textosFalloNeutral.Length)];
            RegistrarEvento($"<color=#B0C4DE>Minuto {minutoActual}':</color> {txt}");
        }
    }

    public void CambiarRitmo()
    {
        if (fase != Fase.Simulacion) return;
        ritmo = ritmo == 4 ? 1 : ritmo * 2;
        ActualizarTextoRitmo();
        ReproducirSonido(audioClickBoton);
    }

    private void ActualizarTextoRitmo()
    {
        if (textoRitmo != null) textoRitmo.text = $"RITMO  x{ritmo}";
    }

    private void ActualizarEstaminaUI()
    {
        if (barraEsfuerzo != null) barraEsfuerzo.value = recursos.Estamina;
        if (textoEstamina != null)
        {
            string aviso = recursos.ConFatiga ? " (fatiga)" : "";
            textoEstamina.text = $"STAMINA  {recursos.Estamina:0}%{aviso}";
        }
    }

    private void ActualizarReloj(float segundos)
    {
        segundosAcumulados += segundos * ritmo;
        while (fase == Fase.Simulacion && segundosAcumulados >= SegundosPorMinuto)
        {
            segundosAcumulados -= SegundosPorMinuto;
            AvanzarMinuto();
        }
        if (fase != Fase.Simulacion) segundosAcumulados = 0f;
    }

    private void AvanzarMinuto()
    {
        minutoActual++;
        minutosDesdeOportunidad++;
        ActualizarMarcador();

        if (recursos.Estamina > 0f)
        {
            recursos.Desgastar(costoActual);
            if (recursos.Estamina <= 0f)
            {
                SetModoBajo();
                if (botonNormal != null) botonNormal.interactable = false;
                if (botonAlto != null) botonAlto.interactable = false;
            }
            ActualizarEstaminaUI();
        }

        if (minutoActual == 45)
        {
            minutosDesdeOportunidad = 0;
            fase = Fase.Entretiempo;
            RegistrarEvento("<color=#FFD700><b>Minuto 45': ¡FIN DEL PRIMER TIEMPO! El árbitro marca el centro.</b></color>");
            gestorFasesUI.MostrarMedioTiempo(
                $"<b>{nombreMiEquipo}  {golesFavor} - {golesContra}  {RivalActual}</b>\n\n" +
                $"<size=80%><color=#9AA4B8>Oportunidades</color>  {oportunidades}     " +
                $"<color=#9AA4B8>Goles tuyos</color>  {oportunidadesAprovechadas}     " +
                $"<color=#9AA4B8>Stamina</color>  {recursos.Estamina:0}%</size>");
            return;
        }

        if (minutoActual == 90)
        {
            CerrarPartido();
            return;
        }

        if (minutosDesdeOportunidad >= intervaloActual)
        {
            minutosDesdeOportunidad = 0;
            if (Random.Range(0, 100) < probabilidadIntervencion)
            {
                PrepararJugadaInteractiva(ElegirJugada());
                return;
            }
        }

        if (minutoActual % 3 == 0) GenerarEventoAutonomo();
    }

    private TipoJugada ElegirJugada()
    {
        var opciones = new List<TipoJugada> { TipoJugada.Tiro, TipoJugada.Regate };
        if (variantesPase != null && variantesPase.Length > 0) opciones.Add(TipoJugada.Pase);
        if (prefabPelotaParada != null) opciones.Add(TipoJugada.TiroLibre);
        if (variantesCorner != null && variantesCorner.Length > 0) opciones.Add(TipoJugada.Corner);
        return opciones[Random.Range(0, opciones.Count)];
    }

    private static JugadaEspecial ElegirVariante(JugadaEspecial[] variantes, ref JugadaEspecial anterior)
    {
        int indiceAnterior = System.Array.IndexOf(variantes, anterior);
        int indice = Random.Range(0, variantes.Length - (indiceAnterior >= 0 && variantes.Length > 1 ? 1 : 0));
        if (variantes.Length > 1 && indiceAnterior >= 0 && indice >= indiceAnterior) indice++;
        return anterior = variantes[indice];
    }

    private void PrepararJugadaInteractiva(TipoJugada tipoJugada, Vector2? origenContinuacion = null)
    {
        if (anclaCanchaJugada == null || ballInput == null ||
            defensorPrefab == null || arqueroPrefab == null || barreraPrefab == null)
        {
            Debug.LogError("Falta configurar la cancha, el balón o el defensor en GameManager.", this);
            return;
        }

        fase = Fase.PreviaJugada;
        tipoJugadaActual = tipoJugada;
        if (!origenContinuacion.HasValue) oportunidades++;
        tiempoDetenido = 0f;
        SetVisibilidadCronologia(false);
        EsconderElementosFisicos();

        AtributosCancha atributos = recursos.AtributosEfectivos();
        AplicarAtributosAlBalon(atributos);

        if (formacionesVisuales != null) formacionesVisuales.MostrarFichas(false);

        if (tipoJugada == TipoJugada.Tiro)
        {
            DesplazarCanchaYCamara(camaraAreaRival, anclaCanchaJugada);
            if (tituloPausa != null)
                tituloPausa.text = origenContinuacion.HasValue ? "¡SIGUE EL ATAQUE, REMATA!" : "¡TIRO AL ARCO!";
            Vector2 ancla = anclaCanchaJugada.position;
            // siempre cerca del area, tambien el remate que sigue a un regate o pase
            Vector2 origen = origenContinuacion ??
                new Vector2(Random.Range(-zonaTiroAncho, zonaTiroAncho), Random.Range(zonaTiroY.x, zonaTiroY.y));
            origen.x = Mathf.Clamp(origen.x, -zonaTiroAncho - 0.4f, zonaTiroAncho + 0.4f);
            origen.y = Mathf.Clamp(origen.y, zonaTiroY.x, zonaTiroY.y);
            Vector2 posBalon = ancla + origen;
            ballInput.gameObject.SetActive(true);
            ballInput.modoDribbling = false;
            ballInput.Llegada = origenContinuacion.HasValue ? LlegadaBalon.Rodando : LlegadaBalon.Quieto;
            ballInput.DesplazamientoEntrada = origenContinuacion.HasValue ? new Vector2(0f, -0.75f) : Vector2.zero;
            ballInput.transform.position = posBalon;
            ballInput.GetComponent<Rigidbody2D>().position = posBalon;
            TrailRenderer tr = ballInput.GetComponent<TrailRenderer>();
            if(tr != null) { tr.enabled = true; tr.Clear(); }

            InstanciarRival(arqueroPrefab, ancla + new Vector2(Random.Range(-0.5f, 0.5f), limiteAlto - 0.05f));
            // los defensores tapan solo un lado del arco y quedan a distancia:
            // siempre hay un lado libre (o el globo)
            int numBarrera = origen.y > 3.0f ? Random.Range(0, 2) : Random.Range(1, 4);
            float ladoTapado = Random.value < 0.5f ? -1f : 1f;
            for (int i = 0; i < numBarrera; i++)
            {
                float reparto = numBarrera == 1 ? Random.value : i / (numBarrera - 1f);
                Vector2 puntoArco = new Vector2(ladoTapado * Mathf.Lerp(0.1f, 0.7f, reparto), limiteAlto);
                Vector2 haciaArco = (puntoArco - origen).normalized;
                float distancia = Random.Range(distanciaBarrera.x, distanciaBarrera.y);
                Vector2 pos = origen + haciaArco * distancia + new Vector2(Random.Range(-0.12f, 0.12f), 0f);
                pos.y = Mathf.Min(pos.y, limiteAlto - 0.7f);
                InstanciarRival(barreraPrefab, ancla + pos);
            }
        }
        else if (tipoJugada == TipoJugada.Regate)
        {
            if (tituloPausa != null) tituloPausa.text = "¡ENCARA Y REGATEA!";
            DesplazarCanchaYCamara(camaraMedioCampo, anclaCanchaJugada);

            Vector2 posBalon = new Vector2(
                anclaCanchaJugada.position.x + Random.Range(-2.0f, 2.0f), 
                anclaCanchaJugada.position.y + Random.Range(-3.5f, -2.5f)
            );

            ballInput.gameObject.SetActive(true);
            ballInput.modoDribbling = true;
            ballInput.transform.position = posBalon;
            TrailRenderer tr = ballInput.GetComponent<TrailRenderer>();
            if (tr != null) tr.enabled = false;

            int numDefensores = Random.Range(2, 5);
            float yAcumulado = Random.Range(1.2f, 2.0f); // El primero aparece sí o sí con margen
            
            for (int i = 0; i < numDefensores; i++)
            {
                float xDefensa = anclaCanchaJugada.position.x + Random.Range(-2.2f, 2.2f);
                float yDefensa = Mathf.Min(posBalon.y + yAcumulado, anclaCanchaJugada.position.y + 2.7f);
                DefenderAI defensor = InstanciarRival(defensorPrefab, new Vector2(xDefensa, yDefensa));
                defensor.velocidadBase = ballInput.velocidadDribbling * Random.Range(0.65f, 0.85f);
                yAcumulado += Random.Range(1.5f, 2.5f); // Siguiente defensa más arriba
            }

            if (checkpointRegate != null)
            {
                checkpointRegate.SetActive(true);
                // la meta siempre queda en el ultimo tercio
                float alturaMeta = Mathf.Clamp(posBalon.y + yAcumulado,
                    anclaCanchaJugada.position.y + metaRegateY.x, anclaCanchaJugada.position.y + metaRegateY.y);
                checkpointRegate.transform.position = new Vector3(anclaCanchaJugada.position.x, alturaMeta, -2f);
                if (formacionesVisuales != null)
                {
                    // la meta cubre todo el ancho: el dibujo y el trigger
                    float ancho = formacionesVisuales.anchoMediaCancha * 2f;
                    if (vistaMetaRegate != null) vistaMetaRegate.CambiarAncho(ancho);
                    BoxCollider2D zona = checkpointRegate.GetComponent<BoxCollider2D>();
                    if (zona != null) zona.size = new Vector2(ancho, 0.4f);
                }
            }
        }
        else
        {
            JugadaEspecial prefab = tipoJugada switch
            {
                TipoJugada.Pase => ElegirVariante(variantesPase, ref ultimoPase),
                TipoJugada.TiroLibre => prefabPelotaParada,
                _ => ElegirVariante(variantesCorner, ref ultimoCorner)
            };
            JugadaPreparada preparada = prefab as JugadaPreparada;
            if (tituloPausa != null)
                tituloPausa.text = preparada != null ? preparada.titulo : "¡PELOTA PARADA!";
            bool esPase = tipoJugada == TipoJugada.Pase && preparada != null && preparada.tipo == TipoGolpeo.Pase;
            DesplazarCanchaYCamara(esPase ? camaraMedioCampo : camaraAreaRival, anclaCanchaJugada);
            ballInput.modoDribbling = false;
            ballInput.gameObject.SetActive(true);
            jugadaEspecialActiva = Instantiate(prefab, anclaCanchaJugada.position, Quaternion.identity);
            jugadaEspecialActiva.Preparar(ballInput, atributos);
        }

        AplicarDificultadRonda();
        if (panelDecision != null) panelDecision.SetActive(true);
    }

    private void AplicarDificultadRonda()
    {
        int i = Mathf.Clamp(ronda, 0, 2);
        float factor = velocidadRivalPorRonda.Length > i ? velocidadRivalPorRonda[i] : 1f;
        float reaccion = reaccionArqueroPorRonda.Length > i ? reaccionArqueroPorRonda[i] : 0.25f;
        float tope = ballInput.modoDribbling
            ? ballInput.velocidadDribbling * ballInput.multiplicadorVelocidad * topeVelocidadRegate
            : float.PositiveInfinity;

        List<DefenderAI> rivales = new List<DefenderAI>();
        foreach (GameObject clon in defensoresClonados)
            if (clon != null) rivales.AddRange(clon.GetComponentsInChildren<DefenderAI>(true));
        if (jugadaEspecialActiva != null)
            rivales.AddRange(jugadaEspecialActiva.GetComponentsInChildren<DefenderAI>(true));
        foreach (DefenderAI rival in rivales) rival.AplicarDificultad(factor, reaccion, tope);
    }

    private DefenderAI InstanciarRival(DefenderAI prefab, Vector2 posicion)
    {
        DefenderAI rival = Instantiate(prefab, posicion, Quaternion.identity);
        defensoresClonados.Add(rival.gameObject);
        return rival;
    }

    private void AplicarAtributosAlBalon(AtributosCancha atributos)
    {
        ballInput.multiplicadorFuerza = atributos.Fuerza;
        ballInput.multiplicadorPrecision = atributos.Precision;
        ballInput.multiplicadorVelocidad = atributos.Velocidad;
    }

    public void EntrarALaCancha()
    {
        if (fase != Fase.PreviaJugada) return;
        ReproducirSonido(audioClickBoton);
        if (panelDecision != null) panelDecision.SetActive(false);
        
        if (ballInput != null) 
        {
            ballInput.ResetearEstadoInput();
            ballInput.enabled = true; 
            ballInput.IniciarLlegada();
        }
        fase = Fase.Jugada;
    }

    public void ContinuarSegundoTiempo()
    {
        if (fase != Fase.Entretiempo) return;
        fase = Fase.Simulacion;
        gestorFasesUI.OcultarPaneles();
        ReproducirSonido(audioClickBoton);
        RegistrarEvento("<color=#FFD700><b>Minuto 45': ¡Se reanudan las acciones en la segunda mitad!</b></color>");
    }

    private void GanarPartidoDemo()
    {
        DetenerRondaActual();
        gestorFasesUI.OcultarPaneles();
        if (panelDecision != null) panelDecision.SetActive(false);
        VolverAlRelato();

        minutoActual = 90;
        segundosAcumulados = 0f;
        golesFavor = 3;
        golesContra = 0;
        ActualizarMarcador();
        fase = Fase.Simulacion;
        CerrarPartido();
    }

    private void CerrarPartido()
    {
        if (fase != Fase.Simulacion) return;
        RegistrarEvento($"<color=#FFD700><b>¡FINAL DEL PARTIDO! Resultado final: {golesFavor} - {golesContra}</b></color>");

        if (golesFavor != golesContra)
        {
            MostrarResultado(golesFavor > golesContra);
            return;
        }

        fase = Fase.Desempate;
        if (tandaPenales == null)
        {
            Debug.LogWarning("No hay una tanda conectada. Se usará el desempate provisional.", this);
            MostrarResultado(Random.value < 0.5f, "Desempate provisional\n");
            return;
        }

        int rondaEmpatada = ronda;
        if (formacionesVisuales != null) formacionesVisuales.MostrarFichas(false);
        tandaPenales.Iniciar(gano =>
        {
            if (fase == Fase.Desempate && ronda == rondaEmpatada)
            {
                if (formacionesVisuales != null) formacionesVisuales.MostrarFichas(true);
                MostrarResultado(gano, gano ? "Ganaste por penales.\n" : "Perdiste por penales.\n");
            }
        });
    }

    private void MostrarResultado(bool gano, string desempate = "")
    {
        if (fase != Fase.Simulacion && fase != Fase.Desempate) return;
        fase = Fase.Resultado;
        ganoRonda = gano;
        recursos.CompletarPartido(ronda);
        string mensaje;
        if (PuedeAvanzar)
            mensaje = $"Clasificaste: {rondas[ronda + 1]}";
        else if (gano)
            mensaje = "¡Ganaste la copa!";
        else
            mensaje = "Eliminado del torneo";

        bool campeon = gano && !PuedeAvanzar;
        string detalle = $"{rondas[ronda]}\n{nombreMiEquipo} {golesFavor} - {golesContra} {RivalActual}\n{desempate}{mensaje}";
        gestorFasesUI.MostrarResultado(gano, campeon, detalle,
            PuedeAvanzar ? "Siguiente partido" : "Volver al inicio", recursos, PuedeAvanzar);
        if (campeon) EventManager.TriggerCampeon();
    }

    public void ContinuarDesdeResultado()
    {
        if (fase != Fase.Resultado) return;
        if (!PuedeAvanzar)
        {
            VolverAlInicio();
            return;
        }

        ronda++;
        IniciarRonda();
    }

    private void VolverAlInicio()
    {
        int escena = gameObject.scene.buildIndex;
        if (escena < 0)
        {
            Debug.LogError("La escena del partido debe estar incluida en el Build Profile.", this);
            return;
        }

        DetenerRondaActual();
        EsconderElementosFisicos();
        SceneManager.LoadScene(escena);
    }

    private void DetenerRondaActual()
    {
        bool cancelandoTanda = fase == Fase.Desempate;
        fase = Fase.Reiniciando;
        DetenerSacudida();
        StopAllCoroutines();
        if (cancelandoTanda) tandaPenales.Cancelar();
    }

    private void EventoGol()
    {
        if (tipoJugadaActual == TipoJugada.Tiro || tipoJugadaActual == TipoJugada.TiroLibre || tipoJugadaActual == TipoJugada.Corner ||
            (tipoJugadaActual == TipoJugada.Pase && ballInput.tipoGolpeo == TipoGolpeo.Ataque))
            ResolverJugada("¡GOOOOOOOOL! Extraordinaria resolución de cara al arco rival.", ResultadoJugada.Gol);
    }

    private void EventoPase()
    {
        if (tipoJugadaActual == TipoJugada.Pase || tipoJugadaActual == TipoJugada.Corner)
            ResolverJugada("¡Pase completado! Tu compañero recibe el balón.", ResultadoJugada.Pase);
    }

    private void EventoRegate()
    {
        if (tipoJugadaActual == TipoJugada.Regate)
            ResolverJugada("¡Tremenda gambeta! Rompiste las líneas defensivas.", ResultadoJugada.Regate);
    }

    private void EventoFallo()
    {
        if (fase != Fase.Jugada) return;
        ResolverJugada(tiempoDetenido > 0.5f ? "El balón se quedó corto." :
            ballInput.jugadaIniciada ? "El balón salió de la cancha." : "No alcanzaste a golpear el balón.",
            ResultadoJugada.Fallo);
    }

    private void EventoRobo()
    {
        bool despeje = tipoJugadaActual == TipoJugada.Corner;
        ResolverJugada(despeje ? "La defensa despejó el centro." : "¡Muralla defensiva! Nos arrebatan el balón.",
            ResultadoJugada.Fallo, despeje);
    }

    private void EventoAtajada() => ResolverJugada("El arquero atrapó el balón.", ResultadoJugada.Fallo);

    private void ResolverJugada(string mensaje, ResultadoJugada resultado, bool mostrarDespeje = false)
    {
        if (fase != Fase.Jugada) return;
        fase = Fase.ResolviendoJugada;
        if (ballInput != null)
        {
            ballInput.enabled = false;
            Rigidbody2D rb = ballInput.GetComponent<Rigidbody2D>();
            if (!mostrarDespeje) rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            ballInput.GetComponent<BallPhysics>().ResetearVuelo();
            if (ballInput.widgetImpactoPanel != null) ballInput.widgetImpactoPanel.SetActive(false);
        }
        StartCoroutine(RutinaFinDeJugada(mensaje, resultado));
    }

    private IEnumerator RutinaFinDeJugada(string mensajeResultado, ResultadoJugada resultado)
    {
        bool sigueAtaque = (resultado == ResultadoJugada.Regate || resultado == ResultadoJugada.Pase)
            && Random.Range(0, 100) < ProbabilidadRemateTrasExito;
        Vector2? origen = sigueAtaque ? ballInput.transform.position - anclaCanchaJugada.position : null;
        switch (resultado)
        {
            case ResultadoJugada.Gol:
                oportunidadesAprovechadas++;
                ReproducirSonido(audioGol);
                golesFavor++;
                ActualizarMarcador();
                break;
            case ResultadoJugada.Regate:
            case ResultadoJugada.Pase:
                ReproducirSonido(audioRegateExitoso);
                break;
            case ResultadoJugada.Fallo:
                probabilidadIntervencion = Mathf.Max(ProbabilidadMinima, probabilidadIntervencion - PenalizacionPorFallo);
                ReproducirSonido(audioFallo);
                break;
        }

        yield return new WaitForSeconds(resultado == ResultadoJugada.Gol ? 0.8f : 0.65f);

        string colorTexto = resultado == ResultadoJugada.Gol ? "#FFD700" :
            resultado == ResultadoJugada.Fallo ? "#FFA07A" : "#52FF78";

        RegistrarEvento($"<color={colorTexto}><b>Minuto {minutoActual}':</b> {mensajeResultado}</color>");
        if (sigueAtaque)
        {
            RegistrarEvento($"Minuto {minutoActual}': La jugada sigue con un remate.");
            minutosDesdeOportunidad = 0;
            PrepararJugadaInteractiva(TipoJugada.Tiro, origen);
            yield break;
        }
        VolverAlRelato();
        fase = Fase.Simulacion;
    }

    private void VolverAlRelato()
    {
        SetVisibilidadCronologia(true);
        DesplazarCanchaYCamara(camaraGeneral, anclaCanchaCronologia);
        EsconderElementosFisicos();
        if (formacionesVisuales != null) formacionesVisuales.MostrarFichas(true);
    }

    private void ActualizarBotonesUI(Button botonActivo)
    {
        foreach (Button boton in new[] { botonBajo, botonNormal, botonAlto })
        {
            if (boton == null) continue;
            bool activo = boton == botonActivo;
            boton.image.color = activo ? new Color(1f, 0.83f, 0.3f) : new Color(0.18f, 0.24f, 0.36f);
            TMP_Text texto = boton.GetComponentInChildren<TMP_Text>();
            if (texto != null) texto.color = activo ? new Color(0.08f, 0.1f, 0.16f) : Color.white;
        }
    }

    public void SetModoBajo() 
    { 
        ReproducirSonido(audioClickBoton);
        intervaloActual = 20; 
        costoActual = 0.1f; 
        ActualizarBotonesUI(botonBajo); 
    }

    public void SetModoNormal() 
    { 
        ReproducirSonido(audioClickBoton);
        if (recursos.Estamina <= 0f) return;
        intervaloActual = 15; 
        costoActual = 0.4f; 
        ActualizarBotonesUI(botonNormal); 
    }

    public void SetModoAlto() 
    { 
        ReproducirSonido(audioClickBoton);
        if (recursos.Estamina <= 0f) return;
        intervaloActual = 10; 
        costoActual = 2.5f; 
        ActualizarBotonesUI(botonAlto); 
    }
}