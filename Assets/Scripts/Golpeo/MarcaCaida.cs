using UnityEngine;

// marca en el suelo donde va a caer un globo. va como hijo de la pelota.
[RequireComponent(typeof(SpriteRenderer))]
public class MarcaCaida : MonoBehaviour
{
    [SerializeField] private float alturaMinima = 0.05f;
    [SerializeField] private float pulso = 0.15f;

    private BallPhysics fisica;
    private Rigidbody2D rb;
    private SpriteRenderer dibujo;
    private Vector3 escalaBase;
    private Vector2 caida;
    private bool mostrando;

    void Awake()
    {
        fisica = GetComponentInParent<BallPhysics>();
        rb = fisica != null ? fisica.GetComponent<Rigidbody2D>() : null;
        dibujo = GetComponent<SpriteRenderer>();
        escalaBase = transform.localScale;
        dibujo.enabled = false;
    }

    void OnDisable()
    {
        mostrando = false;
        if (dibujo != null) dibujo.enabled = false;
    }

    void LateUpdate()
    {
        if (fisica == null) return;

        bool enElAire = fisica.Altura > alturaMinima || fisica.VelocidadVertical > 0f;
        if (!mostrando && enElAire && fisica.VelocidadVertical > 0f && rb.linearVelocity.sqrMagnitude > 0.01f)
        {
            caida = fisica.PredecirCaida();
            mostrando = true;
        }
        else if (mostrando && !enElAire)
        {
            mostrando = false;
        }

        dibujo.enabled = mostrando;
        if (!mostrando) return;

        // queda fija en el suelo aunque la pelota se mueva
        transform.SetPositionAndRotation(caida, Quaternion.identity);
        transform.localScale = escalaBase * (1f + Mathf.Sin(Time.time * 10f) * pulso);
    }
}
