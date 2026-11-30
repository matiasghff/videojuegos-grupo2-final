using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MatchPhaseUI : MonoBehaviour
{
    [Header("Paneles UI (Asignar en Inspector)")]
    [SerializeField] private GameObject panelMedioTiempo;
    [SerializeField] private GameObject panelFinPartido;

    [SerializeField] private TextMeshProUGUI textoResultado;
    [SerializeField] private TextMeshProUGUI textoResumenMedioTiempo;

    [Header("Resultado")]
    [SerializeField] private TextMeshProUGUI textoTituloResultado;
    [SerializeField] private Image franjaResultado;
    [SerializeField] private GameObject celebracionCampeon;
    [SerializeField] private TextMeshProUGUI textoBotonResultado;
    [SerializeField] private MatchCore partido;
    [SerializeField] private PanelAtributos prefabAtributos;

    private PanelAtributos panelAtributos;

    public void OcultarPaneles()
    {
        panelMedioTiempo.SetActive(false);
        panelFinPartido.SetActive(false);
        if (celebracionCampeon != null) celebracionCampeon.SetActive(false);
    }

    public void MostrarMedioTiempo(string resumen = null)
    {
        if (textoResumenMedioTiempo != null && resumen != null) textoResumenMedioTiempo.text = resumen;
        panelMedioTiempo.SetActive(true);
    }

    public void IniciarSegundoTiempo()
    {
        partido.ContinuarSegundoTiempo();
    }

    [SerializeField] private Color colorVictoria = new Color(1f, 0.83f, 0.3f);
    [SerializeField] private Color colorDerrota = new Color(0.9f, 0.35f, 0.32f);

    public void MostrarResultado(bool gano, bool campeon, string resultado, string accion,
                                 RecursosJugador recursos, bool permiteMejoras)
    {
        Color color = gano ? colorVictoria : colorDerrota;
        if (textoTituloResultado != null)
        {
            textoTituloResultado.text = campeon ? "¡CAMPEONES!" : gano ? "¡VICTORIA!" : "ELIMINADOS";
            textoTituloResultado.color = color;
        }
        if (franjaResultado != null) franjaResultado.color = color;
        if (celebracionCampeon != null) celebracionCampeon.SetActive(campeon);
        MostrarResultado(resultado, accion, recursos, permiteMejoras);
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
