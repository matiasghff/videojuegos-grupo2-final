using UnityEngine;
using TMPro;

public class MatchPhaseUI : MonoBehaviour
{
    [Header("Paneles UI (Asignar en Inspector)")]
    [SerializeField] private GameObject panelMedioTiempo;
    [SerializeField] private GameObject panelFinPartido;

    [SerializeField] private TextMeshProUGUI textoResultado;
    [SerializeField] private TextMeshProUGUI textoBotonResultado;
    [SerializeField] private MatchCore partido;

    public void OcultarPaneles()
    {
        panelMedioTiempo.SetActive(false);
        panelFinPartido.SetActive(false);
    }

    public void MostrarMedioTiempo()
    {
        panelMedioTiempo.SetActive(true);
    }

    public void IniciarSegundoTiempo()
    {
        partido.ContinuarSegundoTiempo();
    }

    public void MostrarResultado(string resultado, string accion)
    {
        textoResultado.text = resultado;
        textoBotonResultado.text = accion;
        panelFinPartido.SetActive(true);
    }

    public void ContinuarDesdeResultado()
    {
        partido.ContinuarDesdeResultado();
    }
}
