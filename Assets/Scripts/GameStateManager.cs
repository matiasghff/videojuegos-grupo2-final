using UnityEngine;
using UnityEngine.UI;

public class GameStateManager : MonoBehaviour
{
    public GameObject panelDecision;
    public Button botonPase;
    public Button botonTiro;
    
    // Referencia al input para bloquearlo mientras el menú está abierto
    public BallInput ballInput; 

    void Start()
    {
        // Configuramos qué hacen los botones al hacerles clic
        botonPase.onClick.AddListener(SeleccionarPase);
        botonTiro.onClick.AddListener(SeleccionarTiro);
        
        // Iniciamos el juego desencadenando un evento clave
        ActivarMomentoClave();
    }

    public void ActivarMomentoClave()
    {
        // 1. Detenemos el tiempo (Los defensores y físicas se congelan)
        Time.timeScale = 0f;
        
        // 2. Bloqueamos el uso del Slingshot
        if (ballInput != null) ballInput.enabled = false;
        
        // 3. Mostramos el panel de decisión
        panelDecision.SetActive(true);
    }

    private void SeleccionarPase()
    {
        Debug.Log("Jugador eligió dar un pase.");
        ReanudarJuego();
    }

    private void SeleccionarTiro()
    {
        Debug.Log("Jugador eligió tirar al arco.");
        ReanudarJuego();
    }

    private void ReanudarJuego()
    {
        // Ocultamos el panel
        panelDecision.SetActive(false);
        
        // Habilitamos el Slingshot para que el jugador ejecute la acción
        if (ballInput != null) ballInput.enabled = true;
        
        // Restauramos el tiempo a la normalidad
        Time.timeScale = 1f;
    }
}