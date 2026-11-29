using UnityEngine;

// indicador de apuntado: flecha (cuerpo + punta), anillo de potencia y guia punteada.
// va como hijo de la pelota, lee el BallInput del padre.
public class IndicadorTiro : MonoBehaviour
{
    [Header("Partes")]
    public LineRenderer cuerpo;
    public LineRenderer punta;
    public LineRenderer anillo;
    public LineRenderer guia;

    [Header("Flecha")]
    public float largoMinimo = 0.15f;
    public float largoMaximo = 0.8f;
    public float grosor = 0.03f;
    public float largoPunta = 0.1f;
    public float anchoPunta = 0.1f;

    [Header("Anillo")]
    public float radioAnillo = 0.22f;
    public float grosorAnillo = 0.015f;
    public int segmentosAnillo = 48;

    [Header("Guia")]
    public float largoGuiaMaximo = 3f;
    public float grosorGuia = 0.02f;
    public float puntosPorUnidad = 3f;

    [Header("Color segun fuerza")]
    public Gradient colorPorFuerza;

    private BallInput ballInput;
    private Rigidbody2D rbPelota;
    private Material materialGuia;

    void Reset()
    {
        colorPorFuerza = GradienteBase();
    }

    void Awake()
    {
        if (colorPorFuerza == null) colorPorFuerza = GradienteBase();
        ballInput = GetComponentInParent<BallInput>();
        if (ballInput != null) rbPelota = ballInput.GetComponent<Rigidbody2D>();
        PrepararGuia();
        Mostrar(false);
    }

    void OnDestroy()
    {
        if (materialGuia != null) Destroy(materialGuia);
    }

    void LateUpdate()
    {
        bool apuntando = ballInput != null && ballInput.enabled && ballInput.EstaApuntando
                         && ballInput.FuerzaApuntada.sqrMagnitude > 0.0025f;
        Mostrar(apuntando);
        if (!apuntando) return;

        Vector2 fuerza = ballInput.FuerzaApuntada;
        float t = Mathf.Clamp01(fuerza.magnitude / Mathf.Max(0.01f, ballInput.fuerzaMaxima));
        Vector2 dir = fuerza.normalized;
        Vector2 centro = ballInput.transform.position;
        Color color = colorPorFuerza.Evaluate(t);

        // flecha
        Vector2 inicio = centro + dir * radioAnillo;
        Vector2 finCuerpo = inicio + dir * Mathf.Lerp(largoMinimo, largoMaximo, t);
        Vector2 finPunta = finCuerpo + dir * largoPunta;
        Linea(cuerpo, inicio, finCuerpo, grosor, grosor * 0.8f, color, color);
        Linea(punta, finCuerpo, finPunta, anchoPunta, 0f, color, color);

        // anillo: se llena segun la fuerza, parte desde la direccion del tiro
        if (anillo != null)
        {
            int puntos = Mathf.Max(2, Mathf.CeilToInt(segmentosAnillo * t) + 1);
            anillo.positionCount = puntos;
            float anguloInicio = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < puntos; i++)
            {
                float a = anguloInicio + (Mathf.PI * 2f * t) * i / (puntos - 1);
                anillo.SetPosition(i, centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radioAnillo);
            }
            anillo.startWidth = anillo.endWidth = grosorAnillo;
            anillo.startColor = anillo.endColor = color;
        }

        // guia punteada: hasta donde llegaria con el roce (d = v0 / damping)
        if (guia != null)
        {
            float masa = rbPelota != null ? rbPelota.mass : 1f;
            float roce = rbPelota != null ? Mathf.Max(0.2f, rbPelota.linearDamping) : 1.5f;
            float distancia = Mathf.Min(largoGuiaMaximo, fuerza.magnitude * ballInput.multiplicadorFuerza / masa / roce);
            Color inicioGuia = new Color(color.r, color.g, color.b, 0.35f);
            Color finGuia = new Color(color.r, color.g, color.b, 0f);
            Linea(guia, finPunta, finPunta + dir * distancia, grosorGuia, grosorGuia, inicioGuia, finGuia);
        }
    }

    private void Linea(LineRenderer lr, Vector2 a, Vector2 b, float anchoA, float anchoB, Color colorA, Color colorB)
    {
        if (lr == null) return;
        lr.positionCount = 2;
        lr.SetPosition(0, a);
        lr.SetPosition(1, b);
        lr.startWidth = anchoA;
        lr.endWidth = anchoB;
        lr.startColor = colorA;
        lr.endColor = colorB;
    }

    private void Mostrar(bool ver)
    {
        if (cuerpo != null) cuerpo.enabled = ver;
        if (punta != null) punta.enabled = ver;
        if (anillo != null) anillo.enabled = ver;
        if (guia != null) guia.enabled = ver;
    }

    // textura de puntos para la guia (2 px llenos, 2 vacios)
    private void PrepararGuia()
    {
        if (guia == null || guia.sharedMaterial == null) return;
        Texture2D puntos = new Texture2D(4, 1, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Point
        };
        puntos.SetPixels(new[] { Color.white, Color.white, Color.clear, Color.clear });
        puntos.Apply();

        materialGuia = new Material(guia.sharedMaterial) { mainTexture = puntos };
        materialGuia.mainTextureScale = new Vector2(puntosPorUnidad, 1f);
        guia.material = materialGuia;
        guia.textureMode = LineTextureMode.Tile;
    }

    public static Gradient GradienteBase()
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.95f, 0.75f), 0.6f),
                new GradientColorKey(new Color(1f, 0.7f, 0.45f), 1f)
            },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.85f, 1f) });
        return g;
    }
}
