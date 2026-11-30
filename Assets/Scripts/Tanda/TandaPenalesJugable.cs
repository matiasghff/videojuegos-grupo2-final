using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Tanda de penales. Implementa TandaPenales (lo que llama MatchCore).
// Jugador patea con Jugada_Penal. El rival patea con Jugada_PenalRival (ataja nuestro arquero).
// 5 c/u y despues muerte subita.
// MatchCore ignora los eventos en Desempate, asi que aca se revisa todo.
public class TandaPenalesJugable : TandaPenales
{
    private enum Estado { Inactiva, Presentacion, TurnoJugador, EsperandoTiroJugador, TurnoRival, EsperandoTiroRival, Terminada }
    private enum ResultadoTiro { Pendiente, Gol, Fallo }

    [Header("Reglas")]
    public int tirosReglamentarios = 5;
    public float pausaEntreTiros = 1.2f;
    public float pausaFinal = 2f;

    [Header("Penal")]
    public JugadaPreparada prefabPenal;
    public JugadaPreparada prefabPenalRival;

    [Header("Tiro del rival")]
    public Sprite rivalQuieto;
    public Sprite rivalPatada;
    public float esperaAntesDelTiro = 0.9f;
    public float fuerzaTiroRival = 8f;
    [Tooltip("Probabilidad de que el rival la tire afuera.")]
    [Range(0f, 1f)] public float probabilidadDesvioRival = 0.05f;
    [Tooltip("Probabilidad de que el rival patee al centro.")]
    [Range(0f, 1f)] public float probabilidadCentroRival = 0.16f;
    [Tooltip("Que tan pegado al palo patea el rival (x desde el centro del arco).")]
    public Vector2 anguloRival = new Vector2(0.5f, 0.78f);

    [Header("Escena")]
    public BallInput pelota;
    public Transform ancla;
    public GameObject camaraTanda;
    public GameObject[] ocultarDuranteTanda;
    public Transform contenedorCancha;

    [Header("Limites cancha")]
    public float limiteAncho = 3.0f;
    public float limiteAlto = 4.5f;

    [Header("UI")]
    public GameObject panelTanda;
    public TextMeshProUGUI textoMarcador;
    public TextMeshProUGUI textoEstado;

    [Header("Nombres")]
    public string nombreJugador = "TU EQUIPO";
    public string nombreRival = "RIVAL";

    public bool EnCurso => estado != Estado.Inactiva;
    public int GolesJugador => ContarGoles(tirosJugador);
    public int GolesRival => ContarGoles(tirosRival);

    private Estado estado = Estado.Inactiva;
    private ResultadoTiro resultadoTiro = ResultadoTiro.Pendiente;
    private Action<bool> alTerminar;
    private Coroutine rutina;
    private JugadaPreparada penalActual;
    private Rigidbody2D pelotaRb;
    private bool balonEnMovimiento;
    private float tiempoDetenido;

    private readonly List<bool> tirosJugador = new List<bool>();
    private readonly List<bool> tirosRival = new List<bool>();

    // para dejar la escena como estaba
    private bool pelotaActivaAntes;
    private bool camaraTandaActivaAntes;
    private readonly List<bool> ocultosActivosAntes = new List<bool>();
    private Vector3 posicionCanchaAntes;

    void Awake()
    {
        if (panelTanda != null) panelTanda.SetActive(false);
    }

    void OnEnable()
    {
        EventManager.OnGolAnotado += AlGol;
        EventManager.OnBallStolen += AlFallo;
        EventManager.OnBalonPerdido += AlFallo;
    }

    void OnDisable()
    {
        EventManager.OnGolAnotado -= AlGol;
        EventManager.OnBallStolen -= AlFallo;
        EventManager.OnBalonPerdido -= AlFallo;
    }

    public override void Iniciar(Action<bool> callback)
    {
        if (estado != Estado.Inactiva) Cancelar();

        alTerminar = callback;
        tirosJugador.Clear();
        tirosRival.Clear();
        if (MatchCore.Instancia != null)
        {
            if (!string.IsNullOrEmpty(MatchCore.Instancia.nombreMiEquipo)) nombreJugador = MatchCore.Instancia.nombreMiEquipo;
            if (!string.IsNullOrEmpty(MatchCore.Instancia.RivalActual)) nombreRival = MatchCore.Instancia.RivalActual;
        }

        if (pelota != null) pelotaRb = pelota.GetComponent<Rigidbody2D>();
        estado = Estado.Presentacion;
        PrepararEscena();
        rutina = StartCoroutine(RutinaTanda());
    }

    public override void Cancelar()
    {
        if (estado == Estado.Inactiva) return;
        alTerminar = null; // si se cancela no avisa nada
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        Limpiar();
    }

    // para testear / cheats
    public void ForzarTiroJugador(bool gol)
    {
        if (estado == Estado.EsperandoTiroJugador) resultadoTiro = gol ? ResultadoTiro.Gol : ResultadoTiro.Fallo;
    }

    private IEnumerator RutinaTanda()
    {
        MostrarEstado("¡TANDA DE PENALES!");
        ActualizarMarcador();
        yield return new WaitForSeconds(pausaEntreTiros);

        while (true)
        {
            yield return TurnoJugador();
            ActualizarMarcador();
            int ganador = Ganador();
            if (ganador != 0) { yield return Terminar(ganador > 0); yield break; }

            yield return TurnoRival();
            ActualizarMarcador();
            ganador = Ganador();
            if (ganador != 0) { yield return Terminar(ganador > 0); yield break; }
        }
    }

    private IEnumerator TurnoJugador()
    {
        estado = Estado.TurnoJugador;
        string muerteSubita = tirosJugador.Count >= tirosReglamentarios ? " (MUERTE SÚBITA)" : "";
        MostrarEstado($"Patea {nombreJugador}{muerteSubita}\nArrastra, suelta y haz clic en el balón");

        penalActual = Instantiate(prefabPenal, ancla.position, Quaternion.identity);
        penalActual.Iniciar(pelota);
        pelota.enabled = true;

        resultadoTiro = ResultadoTiro.Pendiente;
        balonEnMovimiento = false;
        tiempoDetenido = 0f;
        estado = Estado.EsperandoTiroJugador;

        while (resultadoTiro == ResultadoTiro.Pendiente)
        {
            RevisarBalon();
            yield return null;
        }

        estado = Estado.TurnoJugador;
        bool fueGol = resultadoTiro == ResultadoTiro.Gol;
        tirosJugador.Add(fueGol);
        DetenerPelota();
        MostrarEstado(fueGol ? "¡GOOOL!" : "¡Falló el penal!");

        yield return new WaitForSeconds(pausaEntreTiros);

        if (penalActual != null) Destroy(penalActual.gameObject);
        penalActual = null;
        pelota.gameObject.SetActive(false);
    }

    private IEnumerator TurnoRival()
    {
        estado = Estado.TurnoRival;
        string muerteSubita = tirosRival.Count >= tirosReglamentarios ? " (MUERTE SÚBITA)" : "";
        MostrarEstado($"Patea {nombreRival}{muerteSubita}");

        // mismo penal, pero patea el rival y ataja nuestro arquero
        penalActual = Instantiate(prefabPenalRival, ancla.position, Quaternion.identity);
        penalActual.Iniciar(pelota);
        pelota.controlJugador = false;
        pelota.enabled = true;
        VistaBalon vista = pelota.GetComponent<VistaBalon>();
        if (vista != null) vista.CambiarPateador(rivalQuieto, rivalPatada);
        if (AudioJuego.Instancia != null) AudioJuego.Instancia.HinchadaDelRival = true;

        resultadoTiro = ResultadoTiro.Pendiente;
        balonEnMovimiento = false;
        tiempoDetenido = 0f;
        yield return new WaitForSeconds(esperaAntesDelTiro);

        estado = Estado.EsperandoTiroRival;
        Vector2 destino = (Vector2)ancla.position + new Vector2(ElegirTiroRival(), limiteAlto + 0.3f);
        pelota.PatearAutomatico((destino - (Vector2)pelota.transform.position).normalized * fuerzaTiroRival);

        while (resultadoTiro == ResultadoTiro.Pendiente)
        {
            RevisarBalon();
            yield return null;
        }

        estado = Estado.TurnoRival;
        bool gol = resultadoTiro == ResultadoTiro.Gol;
        tirosRival.Add(gol);
        DetenerPelota();
        MostrarEstado(gol ? $"Gol de {nombreRival}" : $"¡No entró! {nombreRival} falla");
        yield return new WaitForSeconds(pausaEntreTiros);

        TerminarTurnoRival();
    }

    // x en la linea del arco: palo izquierdo, centro, palo derecho o afuera
    private float ElegirTiroRival()
    {
        float lado = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        if (UnityEngine.Random.value < probabilidadDesvioRival) return lado * UnityEngine.Random.Range(0.9f, 1.2f);
        if (UnityEngine.Random.value < probabilidadCentroRival) return UnityEngine.Random.Range(-0.15f, 0.15f);
        return lado * UnityEngine.Random.Range(anguloRival.x, anguloRival.y);
    }

    private void TerminarTurnoRival()
    {
        if (pelota != null)
        {
            VistaBalon vista = pelota.GetComponent<VistaBalon>();
            if (vista != null) vista.RestaurarPateador();
            pelota.controlJugador = true;
        }
        if (AudioJuego.Instancia != null) AudioJuego.Instancia.HinchadaDelRival = false;
        if (penalActual != null) Destroy(penalActual.gameObject);
        penalActual = null;
        if (pelota != null) pelota.gameObject.SetActive(false);
    }

    private IEnumerator Terminar(bool gano)
    {
        estado = Estado.Terminada;
        MostrarEstado(gano ? "¡GANASTE LA TANDA!" : $"{nombreRival} gana la tanda");
        yield return new WaitForSeconds(pausaFinal);

        Action<bool> callback = alTerminar;
        alTerminar = null;
        rutina = null;
        Limpiar();
        callback?.Invoke(gano);
    }

    // 1 gana jugador, -1 gana rival, 0 sigue
    private int Ganador()
    {
        int gJ = GolesJugador, gR = GolesRival;
        int nJ = tirosJugador.Count, nR = tirosRival.Count;
        int n = tirosReglamentarios;

        if (nJ <= n && nR <= n)
        {
            // si ya no lo alcanza se corta antes
            if (gJ + (n - nJ) < gR) return -1;
            if (gR + (n - nR) < gJ) return 1;
            return 0;
        }

        // muerte subita
        if (nJ == nR && gJ != gR) return gJ > gR ? 1 : -1;
        return 0;
    }

    private bool EsperandoTiro =>
        (estado == Estado.EsperandoTiroJugador || estado == Estado.EsperandoTiroRival) && resultadoTiro == ResultadoTiro.Pendiente;

    private void AlGol()
    {
        if (EsperandoTiro) resultadoTiro = ResultadoTiro.Gol;
    }

    private void AlFallo()
    {
        if (EsperandoTiro) resultadoTiro = ResultadoTiro.Fallo;
    }

    // igual que en MatchCore: afuera o pelota parada = fallo
    private void RevisarBalon()
    {
        if (pelota == null || pelotaRb == null) return;
        Vector2 p = (Vector2)pelota.transform.position - (Vector2)ancla.position;

        bool fuera = Mathf.Abs(p.x) > limiteAncho || p.y < -limiteAlto
                     || (p.y > limiteAlto && (Mathf.Abs(p.x) >= 0.8f || p.y > 5.2f));
        if (fuera) { AlFallo(); return; }

        float v = pelotaRb.linearVelocity.magnitude;
        if (v > 1.5f) balonEnMovimiento = true;
        if (balonEnMovimiento && v < 0.2f)
        {
            tiempoDetenido += Time.deltaTime;
            if (tiempoDetenido > 0.5f) AlFallo();
        }
        else
        {
            tiempoDetenido = 0f;
        }
    }

    private void PrepararEscena()
    {
        pelotaActivaAntes = pelota != null && pelota.gameObject.activeSelf;

        if (contenedorCancha != null && ancla != null)
        {
            posicionCanchaAntes = contenedorCancha.position;
            contenedorCancha.position = ancla.position;
        }

        ocultosActivosAntes.Clear();
        if (ocultarDuranteTanda != null)
        {
            foreach (GameObject go in ocultarDuranteTanda)
            {
                ocultosActivosAntes.Add(go != null && go.activeSelf);
                if (go != null) go.SetActive(false);
            }
        }

        if (camaraTanda != null)
        {
            camaraTandaActivaAntes = camaraTanda.activeSelf;
            camaraTanda.SetActive(true);
        }

        if (panelTanda != null) panelTanda.SetActive(true);
    }

    private void Limpiar()
    {
        estado = Estado.Inactiva;
        TerminarTurnoRival();

        if (pelota != null)
        {
            DetenerPelota();
            pelota.gameObject.SetActive(pelotaActivaAntes);
        }

        if (contenedorCancha != null && ancla != null) contenedorCancha.position = posicionCanchaAntes;

        if (ocultarDuranteTanda != null)
        {
            for (int i = 0; i < ocultarDuranteTanda.Length && i < ocultosActivosAntes.Count; i++)
            {
                if (ocultarDuranteTanda[i] != null) ocultarDuranteTanda[i].SetActive(ocultosActivosAntes[i]);
            }
        }

        if (camaraTanda != null) camaraTanda.SetActive(camaraTandaActivaAntes);
        if (panelTanda != null) panelTanda.SetActive(false);
    }

    private void DetenerPelota()
    {
        pelota.ResetearEstadoInput();
        pelota.enabled = false;
        if (pelotaRb != null)
        {
            pelotaRb.linearVelocity = Vector2.zero;
            pelotaRb.angularVelocity = 0f;
        }
    }

    private void MostrarEstado(string texto)
    {
        if (textoEstado != null) textoEstado.text = texto;
    }

    private void ActualizarMarcador()
    {
        if (textoMarcador == null) return;
        int casillas = Mathf.Max(tirosReglamentarios, Mathf.Max(tirosJugador.Count, tirosRival.Count));
        textoMarcador.text = $"{nombreJugador}  {Fila(tirosJugador, casillas)}  <b>{GolesJugador}</b>\n" +
                             $"{nombreRival}  {Fila(tirosRival, casillas)}  <b>{GolesRival}</b>";
    }

    private static string Fila(List<bool> tiros, int casillas)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < casillas; i++)
        {
            if (i < tiros.Count) sb.Append(tiros[i] ? "<color=#4CFF4C>O</color> " : "<color=#FF4C4C>X</color> ");
            else sb.Append("<color=#888888>-</color> ");
        }
        return sb.ToString();
    }

    private static int ContarGoles(List<bool> tiros)
    {
        int goles = 0;
        foreach (bool gol in tiros) if (gol) goles++;
        return goles;
    }
}
