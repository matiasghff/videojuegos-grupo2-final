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
    [SerializeField] private PanelAtributos prefabAtributos;

    private PanelAtributos panelAtributos;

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

    public void MostrarResultado(string resultado, string accion, RecursosJugador recursos, bool permiteMejoras)
    {
        textoResultado.text = resultado;
        textoBotonResultado.text = accion;
        panelFinPartido.SetActive(true);

        if (prefabAtributos == null)
        {
            Debug.LogError("Falta asignar el prefab de atributos en MatchPhaseUI.", this);
            return;
        }

        if (panelAtributos == null)
            panelAtributos = Instantiate(prefabAtributos, panelFinPartido.transform, false);
        panelAtributos.Mostrar(recursos, permiteMejoras);
    }

    public void ContinuarDesdeResultado()
    {
        partido.ContinuarDesdeResultado();
    }

    public void ActualizarAtributos()
    {
        if (panelAtributos != null) panelAtributos.Actualizar();
    }
}
