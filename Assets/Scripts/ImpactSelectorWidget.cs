using UnityEngine;

public class ImpactSelectorWidget : MonoBehaviour
{
    public RectTransform puntoRojo;
    public RectTransform fondoBalon;
    public BallPhysics ballPhysicsRef;
    public BallInput ballInputRef;

    void OnEnable()
    {
        if (puntoRojo != null) puntoRojo.anchoredPosition = Vector2.zero; // Centro por defecto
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

        if (ballPhysicsRef != null) ballPhysicsRef.ConfigurarGolpeo(elevacion, efecto);
        
        this.gameObject.SetActive(false);
        
        if (ballInputRef != null) ballInputRef.EjecutarDisparo();
    }
}