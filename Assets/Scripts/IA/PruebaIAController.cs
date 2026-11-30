using System.Collections.Generic;
using TMPro;
using UnityEngine;

// =====================================================================
// CONTROLADOR DE LA ESCENA DE PRUEBA DE IA (Issue #6) - no va en el build.
// La escena se arma A MANO en el Editor: cada escenario es un objeto padre
// con prefabs (defensores, arquero, barrera, receptor, conos) puestos en su lugar.
// Este script no crea objetos: solo activa un escenario, devuelve todo a su
// posición inicial y aplica las mismas reglas que MatchCore.
// Teclas: 1, 2, 3, 4... = escenario   R = repetir
// =====================================================================

public class PruebaIAController : MonoBehaviour
{
    [System.Serializable]
    public class EscenarioPrueba
    {
        public string nombre = "Escenario";
        [Tooltip("Objeto padre con los defensores, conos, receptor y meta de este escenario.")]
        public GameObject raiz;
        [Tooltip("Objeto vacío que marca dónde parte el balón.")]
        public Transform inicioPelota;
        [Tooltip("Marcado = regate con WASD/flechas. Desmarcado = tiro o pase con el mouse.")]
        public bool esRegate;
        [Tooltip("Solo para regate: la línea que hay que cruzar.")]
        public Transform meta;
        [Tooltip("Tipo de golpeo si no es regate (Tiro, Pase...).")]
        public TipoGolpeo tipo = TipoGolpeo.Tiro;
        [Tooltip("Opcional (#5): si el escenario es un prefab de jugada, arrastrar aquí su JugadaPreparada. Reemplaza Inicio Pelota y Tipo.")]
        public JugadaPreparada jugada;
    }

    [Header("Referencias (arrastrar en el Inspector)")]
    public BallInput pelota;
    public TextMeshProUGUI textoEstado;
    public EscenarioPrueba[] escenarios;

    [Header("Cancha (mismos valores que MatchCore)")]
    public float limiteAncho = 3.0f;
    public float limiteAlto = 4.5f;

    private int actual = -1;
    private Rigidbody2D pelotaRb;
    private BallPhysics pelotaFisica;
    private DefenderAI[] defensores = new DefenderAI[0];
    private TeammateAI receptor;

    private readonly Dictionary<Transform, Vector3> posicionesIniciales = new Dictionary<Transform, Vector3>();
    private readonly Dictionary<DefenderAI, bool> iaEncendidaAlInicio = new Dictionary<DefenderAI, bool>();

    private bool jugadaActiva;
    private bool balonEnMovimiento;
    private float tiempoDetenido;
    private string resultado = "";
    private readonly List<string> historial = new List<string>();

    void Start()
    {
        pelotaRb = pelota.GetComponent<Rigidbody2D>();
        pelotaFisica = pelota.GetComponent<BallPhysics>();

        // Recordar cómo quedó armado cada escenario en el Editor
        foreach (EscenarioPrueba e in escenarios)
        {
            if (e.raiz == null) continue;
            foreach (Transform t in e.raiz.GetComponentsInChildren<Transform>(true)) posicionesIniciales[t] = t.position;
            foreach (DefenderAI d in e.raiz.GetComponentsInChildren<DefenderAI>(true)) iaEncendidaAlInicio[d] = d.enabled;
        }

        if (escenarios.Length > 0) Cargar(0);
    }

    void OnEnable()
    {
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
    }

    void Update()
    {
        for (int i = 0; i < escenarios.Length && i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Cargar(i);
        }
        if (Input.GetKeyDown(KeyCode.R) && actual >= 0) Cargar(actual);

        if (jugadaActiva) RevisarReglas();
        ActualizarTexto();
    }

    // ------------------------------------------------------------------
    // Cargar un escenario: todo vuelve a como se dejó en el Editor
    // ------------------------------------------------------------------
    public void Cargar(int indice)
    {
        actual = indice;
        EscenarioPrueba e = escenarios[indice];
        resultado = "";

        foreach (EscenarioPrueba otro in escenarios)
        {
            if (otro.raiz != null) otro.raiz.SetActive(false);
        }

        foreach (Transform t in e.raiz.GetComponentsInChildren<Transform>(true))
        {
            if (!posicionesIniciales.TryGetValue(t, out Vector3 pos)) continue;
            t.position = pos;
            Rigidbody2D rbHijo = t.GetComponent<Rigidbody2D>();
            if (rbHijo != null)
            {
                rbHijo.position = pos;
                rbHijo.linearVelocity = Vector2.zero;
                rbHijo.angularVelocity = 0f;
            }
        }

        defensores = e.raiz.GetComponentsInChildren<DefenderAI>(true);
        foreach (DefenderAI d in defensores)
        {
            if (iaEncendidaAlInicio.TryGetValue(d, out bool encendida)) d.enabled = encendida;
        }

        // Balón
        pelota.enabled = false;
        if (e.inicioPelota != null)
        {
            pelota.transform.position = e.inicioPelota.position;
            pelotaRb.position = e.inicioPelota.position;
        }
        pelotaRb.linearVelocity = Vector2.zero;
        pelotaRb.angularVelocity = 0f;
        if (pelotaFisica != null) pelotaFisica.ResetearVuelo();
        pelota.modoDribbling = e.esRegate;
        pelota.tipoGolpeo = e.tipo;
        pelota.Llegada = LlegadaBalon.Quieto;
        pelota.DesplazamientoEntrada = Vector2.zero;
        pelota.ResetearEstadoInput();

        e.raiz.SetActive(true);

        // Prefab de jugada (#5): coloca el balón, fija el tipo y activa al receptor
        if (e.jugada != null) e.jugada.Iniciar(pelota);

        receptor = e.raiz.GetComponentInChildren<TeammateAI>();
        if (receptor != null) receptor.Activar();

        pelota.enabled = true;
        pelota.IniciarLlegada();
        jugadaActiva = true;
        balonEnMovimiento = false;
        tiempoDetenido = 0f;
    }

    // Mismas reglas que MatchCore.Update (límites, balón muerto, meta de regate)
    private void RevisarReglas()
    {
        Vector2 p = pelota.transform.position;
        EscenarioPrueba e = escenarios[actual];

        if (Mathf.Abs(p.x) > limiteAncho || p.y < -limiteAlto) { EventManager.TriggerOnBalonPerdido(); return; }
        if (p.y > limiteAlto)
        {
            bool dentroDelArco = Mathf.Abs(p.x) < 0.8f;
            if (!dentroDelArco || p.y > 5.2f) { EventManager.TriggerOnBalonPerdido(); return; }
        }

        if (e.esRegate)
        {
            if (e.meta != null && p.y >= e.meta.position.y) EventManager.TriggerOnRegateExitoso();
            return;
        }

        float v = pelotaRb.linearVelocity.magnitude;
        if (v > 1.5f) balonEnMovimiento = true;
        if (balonEnMovimiento && v < 0.2f)
        {
            tiempoDetenido += Time.deltaTime;
            if (tiempoDetenido > 0.5f) EventManager.TriggerOnBalonPerdido();
        }
        else
        {
            tiempoDetenido = 0f;
        }
    }

    // ------------------------------------------------------------------
    // Resultados (Observer: los mismos eventos que escucha MatchCore)
    // ------------------------------------------------------------------
    private void AlGol() { Terminar("GOL (éxito)"); }
    private void AlRobo() { Terminar("INTERCEPCIÓN / BLOQUEO (fallo)"); }
    private void AlFallo() { Terminar("FUERA O BALÓN DETENIDO (fallo)"); }
    private void AlRegate() { Terminar("REGATE COMPLETADO (éxito)"); }
    private void AlPase() { Terminar("PASE RECIBIDO (éxito)"); }

    private void Terminar(string texto)
    {
        if (!jugadaActiva) return; // un solo resultado por jugada
        jugadaActiva = false;
        resultado = texto;
        historial.Insert(0, $"{escenarios[actual].nombre}: {texto}");
        if (historial.Count > 5) historial.RemoveAt(historial.Count - 1);

        pelota.enabled = false;
        pelotaRb.linearVelocity = Vector2.zero;
        pelotaRb.angularVelocity = 0f;
        foreach (DefenderAI d in defensores) if (d != null) d.enabled = false;
        if (receptor != null) receptor.Desactivar();
    }

    private void ActualizarTexto()
    {
        if (textoEstado == null || actual < 0) return;
        EscenarioPrueba e = escenarios[actual];

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("<b>PRUEBA DE IA</b>   (1-" + escenarios.Length + " escenario, R repetir)");
        sb.AppendLine("Escenario: <b>" + e.nombre + "</b>");
        sb.AppendLine(e.esRegate ? "Controles: WASD / flechas hasta la meta" : "Controles: arrastra hacia atrás, suelta y haz clic en el balón del selector");
        sb.AppendLine("Resultado: <b>" + (string.IsNullOrEmpty(resultado) ? "en juego..." : resultado) + "</b>");
        if (!e.esRegate)
        {
            string estadoGolpe = pelota.EsperandoPrecision ? "¡CLIC EN EL BALÓN!" :
                $"calidad {pelota.UltimaCalidad:P0}, impacto {pelota.UltimoImpacto}";
            sb.AppendLine("Golpeo (" + pelota.tipoGolpeo + "): " + estadoGolpe);
        }
        sb.AppendLine();
        sb.AppendLine("<b>Decisión de cada agente:</b>");
        foreach (DefenderAI d in defensores)
        {
            if (d == null) continue;
            string accion = d.enabled ? d.AccionActual : "Barrera (sin IA)";
            string nav = d.enabled && d.Navegacion != null ? (d.Navegacion.UsandoAStar ? "  [A*]" : "  [directo]") : "";
            sb.AppendLine(d.name + ": " + accion + nav);
        }
        if (receptor != null)
        {
            string nav = receptor.Navegacion != null && receptor.Navegacion.UsandoAStar ? "  [A*]" : "";
            sb.AppendLine(receptor.name + ": " + receptor.AccionActual + nav);
        }
        sb.AppendLine();
        foreach (string h in historial) sb.AppendLine(h);

        textoEstado.text = sb.ToString();
    }
}
