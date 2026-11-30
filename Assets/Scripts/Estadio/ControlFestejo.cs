using System;
using UnityEngine;

// avisa cuando hay que festejar un gol (publico, confeti).
// los goles jugados llegan por EventManager; los del relato los avisa MatchCore.
public class ControlFestejo : MonoBehaviour
{
    // true = gol nuestro, false = gol del rival
    public static event Action<bool> AlFestejar;

    public static void Festejar(bool nuestro) => AlFestejar?.Invoke(nuestro);

    void OnEnable() => EventManager.OnGolAnotado += AlGol;
    void OnDisable() => EventManager.OnGolAnotado -= AlGol;

    private void AlGol()
    {
        // en la tanda, cuando patea el rival, el gol es de ellos
        bool delRival = AudioJuego.Instancia != null && AudioJuego.Instancia.HinchadaDelRival;
        Festejar(!delRival);
    }
}
