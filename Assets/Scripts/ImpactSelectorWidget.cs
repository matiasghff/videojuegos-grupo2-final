using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// SELECTOR DE GOLPEO (Issue #5)
// Se abre al soltar la resortera. El jugador tiene "tiempoLimite" segundos para
// hacer clic en el balón dibujado:
//   - Posición del clic -> elevación (mitad inferior = globo) y comba (izquierda/derecha).
//   - Distancia al centro -> calidad del golpe (precisión). Un golpe con mucho efecto
//     es menos preciso: es una decisión de riesgo/recompensa.
//   - Si se acaba el tiempo -> la jugada se pierde (BallInput.FallarPorTiempo).
// El EventTrigger (PointerDown) de FondoBalon llama a RegistrarImpacto, igual que en la Beta.
// =====================================================================

public class ImpactSelectorWidget : MonoBehaviour
{
    public RectTransform puntoRojo;
    public RectTransform fondoBalon;
    public BallPhysics ballPhysicsRef;
    public BallInput ballInputRef;

    [Header("Precisión (Issue #5)")]
    [Tooltip("Segundos para hacer el clic antes de perder la jugada.")]
    public float tiempoLimite = 2.5f;
    [Tooltip("Cuánta calidad se pierde con un clic en el borde (0.6 = el borde deja 40%).")]
    [Range(0f, 1f)] public float penalizacionBorde = 0.6f;
    [Tooltip("Opcional: Image con Image Type = Filled que muestra el tiempo restante.")]
    public Image barraTiempo;

    private float tiempoRestante;

    void OnEnable()
    {
        if (puntoRojo != null) puntoRojo.anchoredPosition = Vector2.zero; // centro por defecto
        tiempoRestante = tiempoLimite;
        if (barraTiempo != null) barraTiempo.fillAmount = 1f;
    }

    void Update()
    {
        tiempoRestante -= Time.deltaTime;
        if (barraTiempo != null) barraTiempo.fillAmount = Mathf.Clamp01(tiempoRestante / tiempoLimite);

        if (tiempoRestante <= 0f)
        {
            gameObject.SetActive(false);
            if (ballInputRef != null) ballInputRef.FallarPorTiempo();
        }
    }

    // Asegúrate de que el EventTrigger (PointerDown) de tu FondoBalon llame a esta función
    public void RegistrarImpacto()
    {
        if (fondoBalon == null || puntoRojo == null) return;

        Vector2 localMousePos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(fondoBalon, Input.mousePosition, null, out localMousePos);

        float radioMaximo = fondoBalon.sizeDelta.x / 2f;
        puntoRojo.anchoredPosition = Vector2.ClampMagnitude(localMousePos, radioMaximo);

        float normX = puntoRojo.anchoredPosition.x / radioMaximo;
        float normY = puntoRojo.anchoredPosition.y / radioMaximo;

        float elevacion = Mathf.Clamp01(-normY);
        float efecto = -normX;

        // Precisión: 1 en el centro, (1 - penalizacionBorde) en el borde
        float distanciaCentro = Mathf.Clamp01(new Vector2(normX, normY).magnitude);
        float calidad = 1f - penalizacionBorde * distanciaCentro;

        if (ballPhysicsRef != null) ballPhysicsRef.ConfigurarGolpeo(elevacion, efecto);

        this.gameObject.SetActive(false);

        if (ballInputRef != null) ballInputRef.EjecutarDisparo(calidad);
    }
}
