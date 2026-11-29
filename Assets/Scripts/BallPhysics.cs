using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BallPhysics : MonoBehaviour
{
    [Header("Potencia de Disparo")]
    public float power = 4.2f;
    public float maxDrag = 3.2f;

    [Header("Estado de Vuelo 2.5D (Lectura)")]
    public float alturaActual = 0f;
    public float velocidadVertical = 0f;
    public float efectoActual = 0f; // -1 (Izquierda) a +1 (Derecha)

    private Rigidbody2D rb;
    private Vector3 escalaBase;
    private bool enVuelo = false;
    private float gravedadZ = 9.8f;

    // Coeficientes configurados desde el selector de golpeo antes de patear
    private float factorElevacionSeleccionado = 0f; // 0 = Raso, 1 = Globo máximo
    private float factorEfectoSeleccionado = 0f;    // -1 = Comba Izq, +1 = Comba Der

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        escalaBase = transform.localScale;
        if (escalaBase.x < 0.1f) escalaBase = new Vector3(0.3f, 0.3f, 1f);
    }

    void OnEnable()
    {
        ResetearVuelo();
    }

    public void ConfigurarGolpeo(float elevacion, float efecto)
    {
        factorElevacionSeleccionado = Mathf.Clamp01(elevacion);
        factorEfectoSeleccionado = Mathf.Clamp(efecto, -1f, 1f);
    }

    public void ResetearVuelo()
    {
        factorElevacionSeleccionado = 0f;
        factorEfectoSeleccionado = 0f;
        alturaActual = 0f;
        velocidadVertical = 0f;
        efectoActual = 0f;
        enVuelo = false;
        if (escalaBase != Vector3.zero) transform.localScale = escalaBase;
    }

    public void Shoot(Vector2 dragVector)
    {
        IniciarVuelo(Vector2.ClampMagnitude(dragVector, maxDrag) * power);
    }

    // Issue #5: BallInput patea con este método para que la elevación y la comba
    // elegidas en el selector de golpeo se apliquen de verdad (en la Beta nunca se aplicaban).
    public void IniciarVuelo(Vector2 impulso)
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        Vector2 clampedForce = impulso;
        rb.AddForce(clampedForce, ForceMode2D.Impulse);

        // Iniciar física de elevación si el jugador golpeó en la mitad inferior del balón
        float magnitudTiro = clampedForce.magnitude;
        if (factorElevacionSeleccionado > 0.08f && magnitudTiro > 1.0f)
        {
            velocidadVertical = factorElevacionSeleccionado * Mathf.Clamp(magnitudTiro * 0.55f, 3.0f, 6.2f);
            alturaActual = 0.05f;
            enVuelo = true;
        }
        else
        {
            alturaActual = 0f;
            velocidadVertical = 0f;
            enVuelo = false;
        }

        efectoActual = factorEfectoSeleccionado;
    }

    void FixedUpdate()
    {
        // 1. EFECTO MAGNUS (Comba lateral mientras el balón avanza)
        if (rb.linearVelocity.magnitude > 0.5f && Mathf.Abs(efectoActual) > 0.05f)
        {
            Vector2 dirAvance = rb.linearVelocity.normalized;
            // Perpendicular hacia la derecha del vector de avance
            Vector2 dirPerpendicular = new Vector2(dirAvance.y, -dirAvance.x);
            float fuerzaComba = efectoActual * rb.linearVelocity.magnitude * 1.35f;
            rb.AddForce(dirPerpendicular * fuerzaComba, ForceMode2D.Force);
            rb.angularVelocity = -efectoActual * 360f;
        }

        // 2. SIMULACIÓN DE ALTURA (Eje Z virtual para pasar sobre defensores)
        if (enVuelo || alturaActual > 0f)
        {
            alturaActual += velocidadVertical * Time.fixedDeltaTime;
            velocidadVertical -= gravedadZ * Time.fixedDeltaTime;

            if (alturaActual <= 0f)
            {
                alturaActual = 0f;
                // Pequeño bote al tocar el césped
                if (Mathf.Abs(velocidadVertical) > 1.8f)
                {
                    velocidadVertical = -velocidadVertical * 0.35f;
                }
                else
                {
                    velocidadVertical = 0f;
                    enVuelo = false;
                }
            }

            // Feedback visual de altura: el balón crece hasta un 45% en su punto más alto
            float multiplicadorEscala = 1f + (alturaActual * 0.28f);
            transform.localScale = escalaBase * Mathf.Clamp(multiplicadorEscala, 1f, 1.55f);
        }
        else
        {
            transform.localScale = escalaBase;
        }
    }

    // Si está por encima de 0.35 unidades de altura, supera la cabeza/piernas del defensor
    public bool EstaElevadaSobreDefensor()
    {
        return alturaActual > 0.35f;
    }
}