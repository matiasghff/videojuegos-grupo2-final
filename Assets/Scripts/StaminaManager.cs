using UnityEngine;
using UnityEngine.UI;

public class StaminaManager : MonoBehaviour
{
    public Slider sliderStamina;
    private float staminaActual = 100f;

    void OnEnable()
    {
        EventManager.OnSimulacionAvanzo += CansarJugadorGradual;
    }

    void OnDisable()
    {
        EventManager.OnSimulacionAvanzo -= CansarJugadorGradual;
    }

    private void CansarJugadorGradual(int nivelEsfuerzo, int minutosPasados)
    {
        // Matemáticas de balanceo por minuto:
        // Nivel 1 (Bajo): 0.8 de energía por minuto (Dura 125 minutos, no se cansa)
        // Nivel 2 (Normal): 1.42 de energía por minuto (Dura ~70 minutos)
        // Nivel 3 (Alto): 2.2 de energía por minuto (Dura ~45 minutos)
        
        float multiplicadorDesgaste = 0f;
        if (nivelEsfuerzo == 1) multiplicadorDesgaste = 0.8f;
        else if (nivelEsfuerzo == 2) multiplicadorDesgaste = 1.42f;
        else if (nivelEsfuerzo == 3) multiplicadorDesgaste = 2.2f;

        // Descontamos la energía basada en los minutos que acaban de pasar en la simulación
        staminaActual -= (multiplicadorDesgaste * minutosPasados); 
        
        if (staminaActual < 0) staminaActual = 0;
        
        if (sliderStamina != null) sliderStamina.value = staminaActual;

        if (staminaActual <= 0f)
        {
            Debug.Log("¡JUGADOR EXHAUSTO!");
        }
    }
}