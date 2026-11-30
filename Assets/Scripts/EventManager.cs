using System;
using UnityEngine;

public class EventManager : MonoBehaviour
{
    // Declaración de todos los eventos del sistema
    public static event Action OnPlayerStartedAiming;
    public static event Action OnBallStolen;
    public static event Action OnAtajada;
    public static event Action<int, int> OnSimulacionAvanzo; 
    public static event Action OnGolAnotado; 
    public static event Action OnBalonPerdido; 
    public static event Action OnPaseExitoso; 
    public static event Action OnRegateExitoso; 
    public static event Action OnCampeon;

    // Métodos originales (Mantenidos por compatibilidad con el trabajo de tus compañeros)
    public static void TriggerPlayerStartedAiming() => OnPlayerStartedAiming?.Invoke();
    public static void TriggerBallStolen() => OnBallStolen?.Invoke();
    public static void TriggerSimulacionAvanzo(int nivelEsfuerzo, int minutosAvanzados) => OnSimulacionAvanzo?.Invoke(nivelEsfuerzo, minutosAvanzados);
    public static void TriggerGolAnotado() => OnGolAnotado?.Invoke();
    public static void TriggerBalonPerdido() => OnBalonPerdido?.Invoke();
    public static void TriggerPaseExitoso() => OnPaseExitoso?.Invoke();
    public static void TriggerRegateExitoso() => OnRegateExitoso?.Invoke();
    public static void TriggerCampeon() => OnCampeon?.Invoke();

    // Métodos actualizados para GoalZone, DefenderAI y MatchCore
    public static void TriggerOnGolAnotado()
    {
        OnGolAnotado?.Invoke();
    }

    public static void TriggerOnRegateExitoso()
    {
        OnRegateExitoso?.Invoke();
    }

    public static void TriggerOnBallStolen(bool esArquero = false)
    {
        if (esArquero) OnAtajada?.Invoke();
        OnBallStolen?.Invoke(); // Corregido: Ahora dispara el robo correctamente
    }

    public static void TriggerOnBalonPerdido()
    {
        OnBalonPerdido?.Invoke();
    }
}