using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MatchPhaseUI : MonoBehaviour
{
    [Header("Paneles UI (Asignar en Inspector)")]
    [SerializeField] private GameObject panelMedioTiempo;
    [SerializeField] private GameObject panelFinPartido;

    [Header("Textos de Resultados")]
    [SerializeField] private TextMeshProUGUI textoGolesFavor;
    [SerializeField] private TextMeshProUGUI textoGolesContra;

    [Header("Configuración de Escena")]
    [SerializeField] private string nombreEscenaReinicio;

    public void MostrarMedioTiempo()
    {
        panelMedioTiempo.SetActive(true);
    }

    public void IniciarSegundoTiempo()
    {
        panelMedioTiempo.SetActive(false);
        Object.FindAnyObjectByType<MatchCore>().ContinuarSegundoTiempo();
    }

    public void MostrarFinPartido(int golesFavor, int golesContra)
    {
        textoGolesFavor.text = golesFavor.ToString();
        textoGolesContra.text = golesContra.ToString();
        panelFinPartido.SetActive(true);
    }

    public void ReiniciarPartido()
    {
        SceneManager.LoadScene(nombreEscenaReinicio);
    }
}
