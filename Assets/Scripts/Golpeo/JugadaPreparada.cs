using UnityEngine;

// =====================================================================
// JUGADA PREPARADA (Issue #5)
// Va en la raíz de un prefab de jugada (Pase, Tiro libre, Córner, Penal).
// Dentro tiene el punto de inicio del balón y los prefabs
// de la IA (ArqueroIA, BarreraIA, DefensorIA, ReceptorIA) ya ubicados.
//
// Contrato con el partido (MatchCore, #2) y la tanda (#7):
//   1. Instanciar el prefab en el ancla de la cancha.
//   2. Llamar Preparar(ballInput, atributos) o Iniciar(ballInput) para la tanda.
//   3. Esperar UN resultado por EventManager (gol, pase, robo o balón perdido).
//   4. Destruir la instancia al terminar.
// Este script no crea objetos: solo coloca el balón y activa a los receptores.
// =====================================================================

public class JugadaPreparada : JugadaEspecial
{
    [Header("Qué tipo de golpeo es")]
    public TipoGolpeo tipo = TipoGolpeo.Tiro;
    [Tooltip("Texto que puede mostrar el partido al empezar (ej: ¡TIRO LIBRE!).")]
    public string titulo = "¡TIRO AL ARCO!";
    [SerializeField] private LlegadaBalon llegada;
    [SerializeField] private Vector2 desplazamientoEntrada = new Vector2(0f, -0.8f);

    [Header("Piezas (arrastrar los hijos del prefab)")]
    [Tooltip("Uno o más puntos de inicio del balón. Si hay varios, se elige uno al azar.")]
    public Transform[] iniciosPelota;
    [Tooltip("Opcional: el compañero que recibe (pase y córner).")]
    public TeammateAI receptor;
    [SerializeField] private TeammateAI receptorAlternativo;
    [SerializeField] private TeammateAI receptorVision;

    public void Iniciar(BallInput pelota) => ColocarJugadores(pelota, false);

    public override void Preparar(BallInput balon, AtributosCancha atributos)
    {
        ColocarJugadores(balon, atributos.ReceptorAdicional);
    }

    private void ColocarJugadores(BallInput pelota, bool incluyeReceptorExtra)
    {
        if (pelota == null)
        {
            Debug.LogError("Falta el balón para preparar la jugada.", this);
            return;
        }

        Vector3 inicio = transform.position;
        if (iniciosPelota != null && iniciosPelota.Length > 0)
        {
            Transform elegido = iniciosPelota[Random.Range(0, iniciosPelota.Length)];
            if (elegido != null) inicio = elegido.position;
        }

        pelota.gameObject.SetActive(true);
        pelota.modoDribbling = false;
        pelota.Llegada = llegada;
        pelota.DesplazamientoEntrada = desplazamientoEntrada;
        pelota.tipoGolpeo = tipo;
        pelota.transform.position = inicio;

        Rigidbody2D rb = pelota.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = inicio;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        pelota.ResetearEstadoInput();

        ActivarReceptor(receptor, pelota);
        ActivarReceptor(receptorAlternativo, pelota);
        if (receptorVision != null)
        {
            receptorVision.gameObject.SetActive(incluyeReceptorExtra);
            if (incluyeReceptorExtra) ActivarReceptor(receptorVision, pelota);
        }
    }

    private void ActivarReceptor(TeammateAI companero, BallInput pelota)
    {
        if (companero == null) return;
        companero.targetBall = pelota.transform;
        companero.Activar();
    }

    void OnDrawGizmos()
    {
        if (iniciosPelota == null) return;
        Gizmos.color = Color.white;
        foreach (Transform t in iniciosPelota)
        {
            if (t != null) Gizmos.DrawWireSphere(t.position, 0.15f);
        }
    }
}
