using UnityEngine;
using TMPro; // Necesario para controlar textos de la Interfaz

public class UIManager : MonoBehaviour
{
    // Esta variable aparecerá en el Inspector de Unity
    public TextMeshProUGUI relatoPartido;

    // Cuando el Canvas se enciende, paramos la oreja para escuchar el evento
    void OnEnable()
    {
        EventManager.OnBallStolen += CambiarTextoRobo;
    }

    // Cuando el Canvas se apaga, dejamos de escuchar
    void OnDisable()
    {
        EventManager.OnBallStolen -= CambiarTextoRobo;
    }

    // Esta función se activará automáticamente cuando el Defensor grite
    private void CambiarTextoRobo()
    {
        if (relatoPartido != null)
        {
            relatoPartido.text = "¡El rival recupera! Nuestra defensa cierra los espacios.";
        }
    }
}