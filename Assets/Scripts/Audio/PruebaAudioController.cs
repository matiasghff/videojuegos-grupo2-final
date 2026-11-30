using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// para probar el audio sin el torneo
public class PruebaAudioController : MonoBehaviour
{
    public TextMeshProUGUI texto;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.G)) EventManager.TriggerOnGolAnotado();
        if (Input.GetKeyDown(KeyCode.F)) EventManager.TriggerOnBalonPerdido();
        if (Input.GetKeyDown(KeyCode.E)) EventManager.TriggerOnRegateExitoso();
        if (Input.GetKeyDown(KeyCode.S) && AudioJuego.Instancia != null) AudioJuego.Instancia.Silbato();
        if (Input.GetKeyDown(KeyCode.K) && AudioJuego.Instancia != null) AudioJuego.Instancia.Patada();
        if (Input.GetKeyDown(KeyCode.M) && AudioJuego.Instancia != null) AudioJuego.Instancia.ModoMenu();
        if (Input.GetKeyDown(KeyCode.P) && AudioJuego.Instancia != null) AudioJuego.Instancia.ModoPartido();
        if (Input.GetKeyDown(KeyCode.R)) Recargar();

        if (texto != null)
        {
            int cantidad = FindObjectsByType<AudioJuego>(FindObjectsSortMode.None).Length;
            float tiempo = AudioJuego.Instancia != null && AudioJuego.Instancia.fuenteMusica != null
                ? AudioJuego.Instancia.fuenteMusica.time : 0f;
            texto.text =
                "<b>PRUEBA AUDIO</b>\n" +
                "G gol | F fallo | E regate/pase | S silbato | K patada\n" +
                "M modo menu | P modo partido | R recargar escena\n\n" +
                $"AudioJuego en escena: {cantidad} (tiene que ser 1)\n" +
                $"Musica en: {tiempo:0.0} s (al recargar no vuelve a 0)";
        }
    }

    private void Recargar()
    {
        Scene escena = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(escena.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(escena.buildIndex);
#endif
    }
}
