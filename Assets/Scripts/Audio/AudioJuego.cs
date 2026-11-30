using System.Collections;
using UnityEngine;

// musica, ambiente del estadio y reaccion de la hinchada.
// sobrevive entre escenas para que la musica no se corte ni se duplique al reiniciar.
// los sonidos de gol/fallo/regate los sigue tocando MatchCore, aca va lo de fondo.
public class AudioJuego : MonoBehaviour
{
    public static AudioJuego Instancia { get; private set; }

    // volumen que elige el jugador con los sliders (0 a 1)
    public static float VolumenMusicaJugador { get; private set; } = 1f;
    public static float VolumenSonidos { get; private set; } = 1f;

    // true cuando patea el rival (en la tanda): el gol se lamenta y la atajada se celebra
    public bool HinchadaDelRival { get; set; }
    public bool MusicaEncendida { get; private set; } = true;
    private const string PreferenciaMusica = "UltimaJugada.Musica";

    [Header("Fuentes")]
    public AudioSource fuenteMusica;
    public AudioSource fuenteAmbiente;
    public AudioSource fuenteEfectos;

    [Header("Clips")]
    public AudioClip musica;
    public AudioClip ambiente;
    public AudioClip hinchadaGol;
    public AudioClip hinchadaLamento;
    public AudioClip patada;
    public AudioClip silbato;

    [Header("Volumen")]
    [Range(0f, 1f)] public float volumenMusica = 0.35f;
    [Range(0f, 1f)] public float volumenAmbiente = 0.3f;
    [Range(0f, 1f)] public float volumenHinchada = 0.45f;
    [Range(0f, 1f)] public float volumenEfectos = 0.8f;

    [Header("Bajar musica en resultados")]
    [Range(0f, 1f)] public float bajadaMusica = 0.5f;
    public float duracionBajada = 1.5f;
    public float esperaEntreReacciones = 1f;

    private float factorMusica = 1f;
    private float ultimaReaccion = -10f;
    private Coroutine rutinaBajada;

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject); // ya hay uno sonando
            return;
        }
        Instancia = this;
        DontDestroyOnLoad(gameObject);

        Preparar(fuenteMusica, musica, true);
        Preparar(fuenteAmbiente, ambiente, true);
        Preparar(fuenteEfectos, null, false);
        MusicaEncendida = PlayerPrefs.GetInt(PreferenciaMusica, 1) != 0;
        if (fuenteMusica != null) fuenteMusica.mute = !MusicaEncendida;
        AplicarVolumen();
        if (fuenteMusica != null && musica != null) fuenteMusica.Play();
        if (fuenteAmbiente != null && ambiente != null) fuenteAmbiente.Play();
    }

    void OnEnable()
    {
        EventManager.OnGolAnotado += AlGol;
        EventManager.OnBallStolen += AlFallo;
        EventManager.OnBalonPerdido += AlFallo;
        EventManager.OnRegateExitoso += AlExito;
        EventManager.OnPaseExitoso += AlExito;
        EventManager.OnCampeon += Celebrar;
        BallInput.AlPatear += SonarPatada;
    }

    void OnDisable()
    {
        EventManager.OnGolAnotado -= AlGol;
        EventManager.OnBallStolen -= AlFallo;
        EventManager.OnBalonPerdido -= AlFallo;
        EventManager.OnRegateExitoso -= AlExito;
        EventManager.OnPaseExitoso -= AlExito;
        EventManager.OnCampeon -= Celebrar;
        BallInput.AlPatear -= SonarPatada;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    // para llamar desde el partido (pitazo inicial, entretiempo, final)
    public void Silbato()
    {
        Tocar(silbato, volumenEfectos);
    }

    // copa ganada
    public void Celebrar()
    {
        Tocar(hinchadaGol, 1f);
        BajarMusica();
    }

    public void Patada()
    {
        Tocar(patada, volumenEfectos);
    }

    // en el menu suena solo la musica, en el partido tambien el estadio
    public void ModoMenu()
    {
        if (fuenteAmbiente != null) fuenteAmbiente.Pause();
    }

    public void ModoPartido()
    {
        if (fuenteAmbiente != null && ambiente != null && !fuenteAmbiente.isPlaying) fuenteAmbiente.Play();
    }

    public void SetMusica(bool encendida)
    {
        MusicaEncendida = encendida;
        if (fuenteMusica != null) fuenteMusica.mute = !encendida;
        PlayerPrefs.SetInt(PreferenciaMusica, encendida ? 1 : 0);
    }

    private void AlGol()
    {
        if (!PuedeReaccionar()) return;
        Tocar(HinchadaDelRival ? hinchadaLamento : hinchadaGol, volumenHinchada);
        BajarMusica();
    }

    private void AlFallo()
    {
        if (!PuedeReaccionar()) return;
        Tocar(HinchadaDelRival ? hinchadaGol : hinchadaLamento, volumenHinchada);
        BajarMusica();
    }

    private void AlExito()
    {
        if (!PuedeReaccionar()) return;
        Tocar(hinchadaGol, volumenHinchada * 0.4f);
    }

    private void SonarPatada()
    {
        if (Instancia != this) return;
        Patada();
    }

    // evita que la hinchada suene dos veces seguidas por eventos repetidos
    private bool PuedeReaccionar()
    {
        if (Instancia != this || Time.unscaledTime - ultimaReaccion < esperaEntreReacciones) return false;
        ultimaReaccion = Time.unscaledTime;
        return true;
    }

    private void Tocar(AudioClip clip, float volumen)
    {
        if (fuenteEfectos != null && clip != null) fuenteEfectos.PlayOneShot(clip, volumen * VolumenSonidos);
    }

    private void BajarMusica()
    {
        if (rutinaBajada != null) StopCoroutine(rutinaBajada);
        rutinaBajada = StartCoroutine(RutinaBajada());
    }

    private IEnumerator RutinaBajada()
    {
        float objetivo = 1f - bajadaMusica;
        for (float t = 0f; t < 0.15f; t += Time.unscaledDeltaTime)
        {
            factorMusica = Mathf.Lerp(1f, objetivo, t / 0.15f);
            AplicarVolumen();
            yield return null;
        }
        yield return new WaitForSecondsRealtime(duracionBajada);
        for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
        {
            factorMusica = Mathf.Lerp(objetivo, 1f, t / 0.8f);
            AplicarVolumen();
            yield return null;
        }
        factorMusica = 1f;
        AplicarVolumen();
        rutinaBajada = null;
    }

    public static void CambiarVolumen(float musica, float sonidos)
    {
        VolumenMusicaJugador = Mathf.Clamp01(musica);
        VolumenSonidos = Mathf.Clamp01(sonidos);
        if (Instancia != null) Instancia.AplicarVolumen();
    }

    private void AplicarVolumen()
    {
        if (fuenteMusica != null) fuenteMusica.volume = volumenMusica * factorMusica * VolumenMusicaJugador;
        if (fuenteAmbiente != null) fuenteAmbiente.volume = volumenAmbiente * VolumenSonidos;
    }

    private static void Preparar(AudioSource fuente, AudioClip clip, bool loop)
    {
        if (fuente == null) return;
        fuente.clip = clip;
        fuente.loop = loop;
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
    }

    void OnValidate()
    {
        if (Application.isPlaying) AplicarVolumen();
    }
}
