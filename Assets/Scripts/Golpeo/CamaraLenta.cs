using UnityEngine;

// despues de patear todo va un poco mas lento para ver como viaja el balon.
// balon, defensas y arquero se frenan igual, asi que no cambia la dificultad.
// va en la pelota.
public class CamaraLenta : MonoBehaviour
{
    [SerializeField, Range(0.2f, 1f)] private float escala = 0.6f;
    [Tooltip("Por si la jugada no termina nunca.")]
    [SerializeField] private float duracionMaxima = 4f;

    private static float pasoFisicaNormal = -1f;
    private BallInput entrada;
    private float tiempoLento;
    private bool lento;

    void Awake()
    {
        entrada = GetComponent<BallInput>();
        if (pasoFisicaNormal < 0f) pasoFisicaNormal = Time.fixedDeltaTime;
    }

    void OnEnable()
    {
        BallInput.AlPatear += Frenar;
        EventManager.OnGolAnotado += Volver;
        EventManager.OnBallStolen += Volver;
        EventManager.OnBalonPerdido += Volver;
        EventManager.OnPaseExitoso += Volver;
        EventManager.OnRegateExitoso += Volver;
    }

    void OnDisable()
    {
        BallInput.AlPatear -= Frenar;
        EventManager.OnGolAnotado -= Volver;
        EventManager.OnBallStolen -= Volver;
        EventManager.OnBalonPerdido -= Volver;
        EventManager.OnPaseExitoso -= Volver;
        EventManager.OnRegateExitoso -= Volver;
        Volver();
    }

    void Update()
    {
        if (!lento) return;
        tiempoLento += Time.unscaledDeltaTime;
        // si se reinicio la jugada o paso demasiado tiempo, vuelve a la normalidad
        if (tiempoLento > duracionMaxima || (entrada != null && !entrada.jugadaIniciada)) Volver();
    }

    private void Frenar()
    {
        lento = true;
        tiempoLento = 0f;
        Time.timeScale = escala;
        Time.fixedDeltaTime = pasoFisicaNormal * escala;
    }

    private void Volver()
    {
        if (!lento) return;
        lento = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = pasoFisicaNormal;
    }
}
