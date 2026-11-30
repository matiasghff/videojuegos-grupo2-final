using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class VistaFutbolista : MonoBehaviour
{
    [SerializeField] private Sprite quieto;
    [SerializeField] private Sprite pasoA;
    [SerializeField] private Sprite pasoB;
    [SerializeField] private Sprite arquero;
    [SerializeField] private Sprite atajada;

    private SpriteRenderer dibujo;
    private DefenderAI defensor;
    private Vector2 posicionAnterior;
    private float tiempoEnMovimiento;

    void Awake()
    {
        dibujo = GetComponent<SpriteRenderer>();
        defensor = GetComponent<DefenderAI>();
    }

    void OnEnable()
    {
        posicionAnterior = transform.position;
        tiempoEnMovimiento = 0f;
    }

    void LateUpdate()
    {
        Vector2 posicion = transform.position;
        Vector2 desplazamiento = posicion - posicionAnterior;
        posicionAnterior = posicion;
        tiempoEnMovimiento -= Time.deltaTime;
        if (desplazamiento.sqrMagnitude > 0.000025f && desplazamiento.sqrMagnitude < 0.25f)
            tiempoEnMovimiento = 0.12f;

        if (defensor != null && defensor.esArquero)
        {
            bool atajando = defensor.enabled &&
                (defensor.AccionActual == DefenderAI.AtajarTiro || defensor.AccionActual == DefenderAI.Estirarse);
            dibujo.sprite = atajando ? atajada : arquero;
            return;
        }

        dibujo.sprite = tiempoEnMovimiento > 0f ? CuadroDeCarrera(pasoA, pasoB) : quieto;
    }

    public static Sprite CuadroDeCarrera(Sprite pasoA, Sprite pasoB)
    {
        return Mathf.FloorToInt(Time.time * 10f) % 2 == 0 ? pasoA : pasoB;
    }
}
