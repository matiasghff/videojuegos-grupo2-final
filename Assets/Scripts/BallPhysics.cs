using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BallPhysics : MonoBehaviour
{
    private const float Gravedad = 9.8f;
    private const float AlturaDefensor = 0.35f;

    [Header("Globo")]
    [Tooltip("Gravedad mientras vuela: mas baja = el globo se ve mas tiempo en el aire.")]
    [SerializeField, Min(1f)] private float gravedadGlobo = 6.5f;
    [Tooltip("Cuanto frena el avance un globo completo (0.25 = 25% menos).")]
    [SerializeField, Range(0f, 0.6f)] private float frenoGlobo = 0.25f;

    public float Altura { get; private set; }
    public float VelocidadVertical { get; private set; }
    public float Efecto { get; private set; }
    public float AlturaVisual => Mathf.Lerp(alturaAnterior, Altura, (Time.time - Time.fixedTime) / Time.fixedDeltaTime);
    public bool Entrando => duracionEntrada > 0f;
    public Vector2 PieEntrada => finEntrada;

    private Rigidbody2D rb;
    private float amortiguacionBase;
    private float alturaAnterior;
    private float tiempoEntrada;
    private float duracionEntrada;
    private float alturaEntrada;
    private Vector2 inicioEntrada;
    private Vector2 finEntrada;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        amortiguacionBase = rb.linearDamping;
    }

    void OnEnable() => ResetearVuelo();

    public void ResetearVuelo()
    {
        Altura = 0f;
        alturaAnterior = 0f;
        VelocidadVertical = 0f;
        Efecto = 0f;
        duracionEntrada = 0f;
        rb.linearDamping = amortiguacionBase;
    }

    public void IniciarLlegada(LlegadaBalon llegada, Vector2 desplazamiento)
    {
        ResetearVuelo();
        bool rebota = llegada == LlegadaBalon.Rebotando;
        tiempoEntrada = 0f;
        duracionEntrada = rebota ? 0.76f : 0.56f;
        alturaEntrada = rebota ? 0.32f : 0f;
        finEntrada = rb.position;
        inicioEntrada = finEntrada + desplazamiento;
        rb.position = inicioEntrada;
        transform.position = new Vector3(inicioEntrada.x, inicioEntrada.y, transform.position.z);
    }

    public void IniciarVuelo(Vector2 impulso, float elevacion, float efecto, TipoGolpeo tipo)
    {
        ResetearVuelo();
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        float ritmo = tipo is TipoGolpeo.Pase or TipoGolpeo.Corner or TipoGolpeo.Ataque
            ? Mathf.Lerp(0.8f, 1f, Mathf.InverseLerp(6f, 8.5f, impulso.magnitude))
            : 1f;
        // Reducir impulso y freno en la misma proporción conserva el alcance de la guía.
        rb.linearDamping = amortiguacionBase * ritmo;
        // el globo sale mas suave para que se alcance a seguir
        float freno = 1f - frenoGlobo * Mathf.Clamp01(elevacion);
        rb.AddForce(impulso * ritmo * freno, ForceMode2D.Impulse);

        float potencia = Mathf.InverseLerp(2f, 12f, impulso.magnitude);
        VelocidadVertical = impulso.sqrMagnitude < 0.25f ? 0f :
            Mathf.Clamp01(elevacion) * Mathf.Lerp(4.55f, 6.05f, potencia);
        Efecto = Mathf.Clamp(efecto, -1f, 1f);
    }

    void FixedUpdate()
    {
        alturaAnterior = Altura;
        if (Entrando)
        {
            tiempoEntrada += Time.fixedDeltaTime;
            float progreso = Mathf.Clamp01(tiempoEntrada / duracionEntrada);
            rb.position = Vector2.Lerp(inicioEntrada, finEntrada, progreso * (2f - progreso));
            Altura = progreso < 1f ? Mathf.Sin(progreso * Mathf.PI) * alturaEntrada : 0f;
            if (progreso >= 1f) duracionEntrada = 0f;
            return;
        }

        Vector2 velocidad = rb.linearVelocity;
        if (velocidad.sqrMagnitude > 0.25f && Efecto != 0f)
        {
            Vector2 perpendicular = new Vector2(velocidad.y, -velocidad.x);
            rb.AddForce(perpendicular * Efecto * rb.mass * 0.9f);
            rb.angularVelocity = -Efecto * 360f;
        }

        if (Altura > 0f || VelocidadVertical > 0f)
        {
            float paso = Time.fixedDeltaTime;
            Altura = Mathf.Max(0f, Altura + VelocidadVertical * paso - 0.5f * gravedadGlobo * paso * paso);
            VelocidadVertical -= gravedadGlobo * paso;
            if (Altura == 0f)
                VelocidadVertical = VelocidadVertical < -1.8f ? -VelocidadVertical * 0.3f : 0f;
        }
    }

    // donde toca el suelo por primera vez (mismos pasos que FixedUpdate, sin choques)
    public Vector2 PredecirCaida()
    {
        Vector2 p = rb.position;
        Vector2 v = rb.linearVelocity;
        float h = Altura, vz = VelocidadVertical, dt = Time.fixedDeltaTime;
        for (int i = 0; i < 400 && (h > 0f || vz > 0f); i++)
        {
            if (v.sqrMagnitude > 0.25f && Efecto != 0f)
                v += new Vector2(v.y, -v.x) * Efecto * 0.9f * dt;
            v *= 1f / (1f + dt * rb.linearDamping);
            p += v * dt;
            h = Mathf.Max(0f, h + vz * dt - 0.5f * gravedadGlobo * dt * dt);
            vz -= gravedadGlobo * dt;
        }
        return p;
    }

    public bool EstaElevadaSobreDefensor(bool arquero = false) => Altura > (arquero ? 0.9f : AlturaDefensor);
}
