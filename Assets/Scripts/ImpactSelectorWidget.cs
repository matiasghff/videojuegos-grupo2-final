using UnityEngine;
using UnityEngine.UI;

public class ImpactSelectorWidget : MonoBehaviour
{
    public RectTransform fondoBalon;
    public BallInput ballInputRef;
    [Min(0.1f)] public float tiempoLimite = 3.2f;
    [SerializeField, Min(0.1f)] private float tiempoRodando = 2.4f;
    [SerializeField, Min(0.1f)] private float tiempoRebotando = 2f;
    [Range(0f, 1f)] public float penalizacionBorde = 0.6f;
    public Image barraTiempo;
    [SerializeField, Min(0f)] private float recorridoBalon = 360f;
    [SerializeField, Min(0f)] private float alturaRebote = 48f;

    private Vector2 centro;
    private float tiempo;
    private float ventana;
    private float sentido = 1f;
    private Canvas canvas;

    void Awake()
    {
        centro = fondoBalon.anchoredPosition;
        canvas = GetComponentInParent<Canvas>();
    }

    void OnEnable()
    {
        tiempo = 0f;
        ventana = ballInputRef.Llegada switch
        {
            LlegadaBalon.Rodando => tiempoRodando,
            LlegadaBalon.Rebotando => tiempoRebotando,
            _ => tiempoLimite
        };
        sentido = -sentido;
        Dibujar();
    }

    void Update()
    {
        if (BallInput.LeerToqueNuevo(out Vector2 posicion, out _))
        {
            RegistrarImpacto(posicion);
            return;
        }

        tiempo += Time.deltaTime;
        if (tiempo >= ventana) Fallar();
    }

    void LateUpdate() => Dibujar();

    private void Dibujar()
    {
        float progreso = Mathf.Clamp01(tiempo / ventana);
        float x = ballInputRef.Llegada == LlegadaBalon.Quieto ? 0f : recorridoBalon * ((progreso - 0.5f) * sentido);
        float y = ballInputRef.Llegada == LlegadaBalon.Rebotando ? Mathf.Abs(Mathf.Sin(progreso * 2f * Mathf.PI)) * alturaRebote : 0f;
        fondoBalon.anchoredPosition = centro + new Vector2(x, y);
        if (barraTiempo != null) barraTiempo.fillAmount = 1f - progreso;
    }

    private void RegistrarImpacto(Vector2 posicion)
    {
        Camera camara = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Rect rect = fondoBalon.rect;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(fondoBalon, posicion, camara, out Vector2 local))
        {
            Fallar();
            return;
        }

        Vector2 impacto = (local - rect.center) / (rect.size * 0.5f);
        if (impacto.sqrMagnitude > 1f)
        {
            Fallar();
            return;
        }

        gameObject.SetActive(false);
        ballInputRef.EjecutarDisparo(impacto, 1f - penalizacionBorde * impacto.magnitude);
    }

    private void Fallar()
    {
        gameObject.SetActive(false);
        ballInputRef.FallarGolpeo();
    }
}
