using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// ESCENA DE PRUEBA DE IA (Issue #6) - solo para probar, no va en el build.
// Teclas:  1 Regate libre   2 Regate con conos (A*)   3 Tiro al arco   4 Pase al receptor
//          R repetir (misma semilla)   N nueva semilla
// Reproduce las mismas reglas que MatchCore (límites, balón muerto, meta de regate)
// y muestra la acción que eligió cada árbol de decisión.
// La UI de depuración usa OnGUI (IMGUI) a propósito: es una herramienta de prueba.
// =====================================================================

public class PruebaIAController : MonoBehaviour
{
    public enum Escenario { RegateLibre = 1, RegateConObstaculos = 2, TiroAlArco = 3, PaseAlReceptor = 4 }

    [Header("Referencias (las asigna el menú Última Jugada)")]
    public BallInput pelota;
    public GameObject defensorPrefab;
    public GameObject companeroPrefab;
    public Material materialLinea;

    [Header("Reproducibilidad")]
    public int semilla = 12345;
    public Escenario escenarioInicial = Escenario.RegateLibre;

    [Header("Cancha (mismos valores que MatchCore)")]
    public float limiteAncho = 3.0f;
    public float limiteAlto = 4.5f;
    public float escalaActores = 0.3f;
    public float velocidadJugador = 3f;

    private Escenario actual;
    private readonly List<GameObject> generados = new List<GameObject>();
    private readonly List<DefenderAI> defensores = new List<DefenderAI>();
    private TeammateAI receptor;
    private GameObject meta;
    private Rigidbody2D pelotaRb;
    private BallPhysics pelotaFisica;

    private bool jugadaActiva;
    private bool balonEnMovimiento;
    private float tiempoDetenido;
    private string resultado = "";
    private readonly List<string> historial = new List<string>();

    void Start()
    {
        pelotaRb = pelota.GetComponent<Rigidbody2D>();
        pelotaFisica = pelota.GetComponent<BallPhysics>();
        DibujarCancha();
        Cargar(escenarioInicial);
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
        if (Input.GetKeyDown(KeyCode.Alpha1)) Cargar(Escenario.RegateLibre);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Cargar(Escenario.RegateConObstaculos);
        if (Input.GetKeyDown(KeyCode.Alpha3)) Cargar(Escenario.TiroAlArco);
        if (Input.GetKeyDown(KeyCode.Alpha4)) Cargar(Escenario.PaseAlReceptor);
        if (Input.GetKeyDown(KeyCode.R)) Cargar(actual);
        if (Input.GetKeyDown(KeyCode.N)) { semilla = Random.Range(1, 99999); Cargar(actual); }

        if (jugadaActiva) RevisarReglas();
    }

    // Mismas reglas que MatchCore.Update (límites, balón muerto, meta)
    private void RevisarReglas()
    {
        Vector2 p = pelota.transform.position;

        if (Mathf.Abs(p.x) > limiteAncho || p.y < -limiteAlto) { EventManager.TriggerOnBalonPerdido(); return; }
        if (p.y > limiteAlto)
        {
            bool dentroDelArco = Mathf.Abs(p.x) < 0.8f;
            if (!dentroDelArco || p.y > 5.2f) { EventManager.TriggerOnBalonPerdido(); return; }
        }

        if (pelota.modoDribbling)
        {
            if (meta != null && p.y >= meta.transform.position.y) { EventManager.TriggerOnRegateExitoso(); return; }
        }
        else
        {
            float v = pelotaRb.linearVelocity.magnitude;
            if (v > 1.5f) balonEnMovimiento = true;
            if (balonEnMovimiento && v < 0.2f)
            {
                tiempoDetenido += Time.deltaTime;
                if (tiempoDetenido > 0.5f) EventManager.TriggerOnBalonPerdido();
            }
            else tiempoDetenido = 0f;
        }
    }

    // ------------------------------------------------------------------
    // Escenarios
    // ------------------------------------------------------------------
    public void Cargar(Escenario escenario)
    {
        actual = escenario;
        Limpiar();
        Random.InitState(semilla + (int)escenario * 1000); // misma semilla = misma disposición
        resultado = "";

        pelota.gameObject.SetActive(true);
        pelota.enabled = false;
        pelotaRb.linearVelocity = Vector2.zero;
        pelotaRb.angularVelocity = 0f;
        if (pelotaFisica != null) { pelotaFisica.ConfigurarGolpeo(0f, 0f); pelotaFisica.ResetearVuelo(); }

        switch (escenario)
        {
            case Escenario.RegateLibre: ArmarRegate(false); break;
            case Escenario.RegateConObstaculos: ArmarRegate(true); break;
            case Escenario.TiroAlArco: ArmarTiro(); break;
            case Escenario.PaseAlReceptor: ArmarPase(); break;
        }

        pelota.ResetearEstadoInput();
        pelota.enabled = true;
        jugadaActiva = true;
        balonEnMovimiento = false;
        tiempoDetenido = 0f;
    }

    private void ArmarRegate(bool conObstaculos)
    {
        pelota.modoDribbling = true;
        pelota.velocidadDribbling = velocidadJugador;
        Vector2 posBalon = new Vector2(Random.Range(-2f, 2f), Random.Range(-3.5f, -2.5f));
        pelota.transform.position = posBalon;

        // Igual que MatchCore: 2 a 4 defensores escalonados, 65%-85% de la velocidad del jugador
        int cantidad = Random.Range(2, 5);
        float yAcumulado = Random.Range(1.2f, 2.0f);
        for (int i = 0; i < cantidad; i++)
        {
            Vector2 pos = new Vector2(Random.Range(-2.2f, 2.2f), posBalon.y + yAcumulado);
            CrearDefensor(pos, false, true, velocidadJugador * Random.Range(0.65f, 0.85f));
            yAcumulado += Random.Range(1.5f, 2.5f);
        }

        if (conObstaculos)
        {
            // Muro de conos entre el balón y los defensores: la recta queda bloqueada y deben usar A*
            float yMuro = posBalon.y + 1.0f;
            for (float x = -1.5f; x <= 1.51f; x += 0.5f) CrearCono(new Vector2(x, yMuro));
        }

        float alturaMeta = Mathf.Min(posBalon.y + yAcumulado, 3.0f);
        meta = CrearRectangulo("Meta", new Vector2(0f, alturaMeta), new Vector2(limiteAncho * 2f, 0.08f), new Color(1f, 0.85f, 0.1f));
    }

    private void ArmarTiro()
    {
        pelota.modoDribbling = false;
        Vector2 posBalon = new Vector2(Random.Range(-2f, 2f), Random.Range(-1.5f, 0.5f));
        pelota.transform.position = posBalon;

        // Arquero con IA + barrera de 1 a 3 defensores sin IA (igual que MatchCore)
        CrearDefensor(new Vector2(Random.Range(-0.6f, 0.6f), 4.45f), true, true, 3f);
        int barrera = Random.Range(1, 4);
        for (int i = 0; i < barrera; i++)
        {
            Vector2 pos = posBalon + new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(1.8f, 3.2f));
            CrearDefensor(pos, false, false, 3f);
        }

        // Arco: sensor de gol con el GoalZone original + palos visuales
        GameObject sensor = CrearRectangulo("SensorGol", new Vector2(0f, 4.85f), new Vector2(1.6f, 0.3f), new Color(1f, 1f, 1f, 0.25f));
        BoxCollider2D box = sensor.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        sensor.AddComponent<GoalZone>();
    }

    private void ArmarPase()
    {
        pelota.modoDribbling = false;
        pelota.transform.position = new Vector2(Random.Range(-1f, 1f), -3f);

        // Receptor marcado por dos defensores sin IA (barrera) y un defensor con IA que sale al balón
        Vector2 posReceptor = new Vector2(Random.Range(0.8f, 1.8f), Random.Range(0.8f, 1.8f));
        GameObject r = Instantiate(companeroPrefab, posReceptor, Quaternion.identity);
        r.name = "Receptor";
        r.transform.localScale = Vector3.one * escalaActores;
        Rigidbody2D rrb = r.GetComponent<Rigidbody2D>();
        if (rrb != null) rrb.gravityScale = 0f;
        receptor = r.AddComponent<TeammateAI>();
        receptor.targetBall = pelota.transform;
        receptor.speed = 1.5f;
        receptor.colorearSegunAccion = true;
        generados.Add(r);

        CrearDefensor(posReceptor + new Vector2(-0.35f, 0.25f), false, false, 3f);
        CrearDefensor(posReceptor + new Vector2(0.3f, 0.35f), false, false, 3f);
        CrearDefensor(new Vector2(-1.5f, 0.5f), false, true, 2f);

        receptor.Invoke(nameof(TeammateAI.Activar), 0.1f);
    }

    // ------------------------------------------------------------------
    // Fábricas (Factory Method simple de la Sesión 11)
    // ------------------------------------------------------------------
    private DefenderAI CrearDefensor(Vector2 posicion, bool esArquero, bool conIA, float velocidad)
    {
        GameObject go = Instantiate(defensorPrefab, posicion, Quaternion.identity);
        go.name = esArquero ? "Arquero" : (conIA ? "Defensor" : "Barrera");
        go.transform.localScale = Vector3.one * escalaActores;
        Rigidbody2D drb = go.GetComponent<Rigidbody2D>();
        if (drb != null) drb.gravityScale = 0f;

        DefenderAI ia = go.GetComponent<DefenderAI>();
        if (ia == null) ia = go.AddComponent<DefenderAI>();
        ia.esArquero = esArquero;
        ia.velocidadBase = velocidad;
        ia.colorearSegunAccion = true;
        ia.enabled = conIA;

        generados.Add(go);
        defensores.Add(ia);
        return ia;
    }

    private void CrearCono(Vector2 posicion)
    {
        GameObject cono = CrearRectangulo("Cono", posicion, Vector2.one * 0.25f, new Color(1f, 0.55f, 0.1f));
        CircleCollider2D col = cono.AddComponent<CircleCollider2D>();
        col.radius = 0.5f; // en espacio local: 0.125 en mundo
        AIObstacle obs = cono.AddComponent<AIObstacle>();
        obs.radio = 0.125f;
    }

    private GameObject CrearRectangulo(string nombre, Vector2 posicion, Vector2 tamano, Color color)
    {
        GameObject go = new GameObject(nombre);
        go.transform.position = posicion;
        go.transform.localScale = new Vector3(tamano.x, tamano.y, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        SpriteRenderer referencia = defensorPrefab != null ? defensorPrefab.GetComponent<SpriteRenderer>() : null;
        if (referencia != null)
        {
            sr.sprite = referencia.sprite;
            sr.sharedMaterial = referencia.sharedMaterial;
        }
        sr.color = color;
        sr.sortingOrder = -1;
        generados.Add(go);
        return go;
    }

    private void Limpiar()
    {
        foreach (GameObject g in generados) if (g != null) Destroy(g);
        generados.Clear();
        defensores.Clear();
        receptor = null;
        meta = null;
    }

    private void DibujarCancha()
    {
        GameObject lineas = new GameObject("LineasCancha");
        LineRenderer lr = lineas.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = 4;
        lr.startWidth = lr.endWidth = 0.03f;
        lr.SetPositions(new Vector3[]
        {
            new Vector3(-limiteAncho, -limiteAlto, 0f), new Vector3(limiteAncho, -limiteAlto, 0f),
            new Vector3(limiteAncho, limiteAlto, 0f), new Vector3(-limiteAncho, limiteAlto, 0f)
        });
        if (materialLinea != null) lr.sharedMaterial = materialLinea;
        lr.startColor = lr.endColor = Color.white;
    }

    // ------------------------------------------------------------------
    // Resultados (Observer: mismos eventos que escucha MatchCore)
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
        historial.Insert(0, $"[{actual} | semilla {semilla}] {texto}");
        if (historial.Count > 6) historial.RemoveAt(historial.Count - 1);

        pelota.enabled = false;
        pelotaRb.linearVelocity = Vector2.zero;
        pelotaRb.angularVelocity = 0f;
        foreach (DefenderAI d in defensores) if (d != null) d.enabled = false;
        if (receptor != null) receptor.Desactivar();
    }

    void OnGUI()
    {
        GUIStyle estilo = new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true };
        GUILayout.BeginArea(new Rect(15, 15, 620, 900));
        GUILayout.Label("<b>PRUEBA DE IA - Última Jugada</b>", estilo);
        GUILayout.Label("1 Regate libre | 2 Regate con conos (A*) | 3 Tiro al arco | 4 Pase | R repetir | N nueva semilla", estilo);
        GUILayout.Label($"Escenario: <b>{actual}</b>   Semilla: <b>{semilla}</b>", estilo);
        GUILayout.Label(pelota != null && pelota.modoDribbling ? "Controles: WASD / flechas hasta la línea amarilla" : "Controles: arrastra el mouse hacia atrás y suelta", estilo);
        GUILayout.Label($"Resultado: <b>{(string.IsNullOrEmpty(resultado) ? "en juego..." : resultado)}</b>", estilo);
        GUILayout.Space(10);
        GUILayout.Label("<b>Decisión de cada agente (árbol de decisión):</b>", estilo);
        foreach (DefenderAI d in defensores)
        {
            if (d == null) continue;
            string nav = d.enabled && d.Navegador != null ? (d.Navegador.UsandoAStar ? "  [A*]" : "  [directo]") : "";
            GUILayout.Label($"{d.name}: {(d.enabled ? d.AccionActual : "Barrera (sin IA)")}{nav}", estilo);
        }
        if (receptor != null)
        {
            string nav = receptor.Navegador != null && receptor.Navegador.UsandoAStar ? "  [A*]" : "";
            GUILayout.Label($"Receptor: {receptor.AccionActual}{nav}", estilo);
        }
        GUILayout.Space(10);
        foreach (string h in historial) GUILayout.Label(h, estilo);
        GUILayout.EndArea();
    }
}
