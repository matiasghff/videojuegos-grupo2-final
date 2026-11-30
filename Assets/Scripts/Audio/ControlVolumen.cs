using UnityEngine;
using UnityEngine.UI;

// sliders de musica y sonidos. guarda lo que elige el jugador entre partidas.
public class ControlVolumen : MonoBehaviour
{
    private const string ClaveMusica = "volumen_musica";
    private const string ClaveSonidos = "volumen_sonidos";

    [SerializeField] private Slider sliderMusica;
    [SerializeField] private Slider sliderSonidos;

    void Start()
    {
        float musica = PlayerPrefs.GetFloat(ClaveMusica, 0.8f);
        float sonidos = PlayerPrefs.GetFloat(ClaveSonidos, 0.8f);
        if (sliderMusica != null) sliderMusica.SetValueWithoutNotify(musica);
        if (sliderSonidos != null) sliderSonidos.SetValueWithoutNotify(sonidos);
        AudioJuego.CambiarVolumen(musica, sonidos);
    }

    public void CambiarMusica(float valor)
    {
        PlayerPrefs.SetFloat(ClaveMusica, valor);
        AudioJuego.CambiarVolumen(valor, AudioJuego.VolumenSonidos);
    }

    public void CambiarSonidos(float valor)
    {
        PlayerPrefs.SetFloat(ClaveSonidos, valor);
        AudioJuego.CambiarVolumen(AudioJuego.VolumenMusicaJugador, valor);
    }
}
