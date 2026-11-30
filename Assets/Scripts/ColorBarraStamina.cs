using UnityEngine;
using UnityEngine.UI;

// la barra de stamina pasa de verde a amarillo a rojo
[RequireComponent(typeof(Slider))]
public class ColorBarraStamina : MonoBehaviour
{
    [SerializeField] private Image relleno;
    [SerializeField] private Color lleno = new Color(0.3f, 0.85f, 0.45f);
    [SerializeField] private Color medio = new Color(1f, 0.83f, 0.3f);
    [SerializeField] private Color vacio = new Color(0.9f, 0.32f, 0.3f);

    private Slider barra;

    void Awake()
    {
        barra = GetComponent<Slider>();
        barra.onValueChanged.AddListener(Pintar);
    }

    void Start() => Pintar(barra.value);

    private void Pintar(float valor)
    {
        if (relleno == null) return;
        float t = Mathf.InverseLerp(barra.minValue, barra.maxValue, valor);
        relleno.color = t > 0.5f ? Color.Lerp(medio, lleno, (t - 0.5f) * 2f) : Color.Lerp(vacio, medio, t * 2f);
    }
}
