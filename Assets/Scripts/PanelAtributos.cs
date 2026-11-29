using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PanelAtributos : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textoXP;
    [SerializeField] private GameObject filaMejoras;
    [SerializeField] private Button botonFuerza;
    [SerializeField] private Button botonVision;
    [SerializeField] private Button botonPrecision;
    [SerializeField] private Button botonVelocidad;

    private RecursosJugador recursos;

    public void Mostrar(RecursosJugador jugador, bool permiteMejoras)
    {
        recursos = jugador;
        filaMejoras.SetActive(permiteMejoras);
        Actualizar();
    }

    public void MejorarFuerza() => Mejorar(AtributoJugador.Fuerza);
    public void MejorarVision() => Mejorar(AtributoJugador.Vision);
    public void MejorarPrecision() => Mejorar(AtributoJugador.Precision);
    public void MejorarVelocidad() => Mejorar(AtributoJugador.Velocidad);

    private void Mejorar(AtributoJugador atributo)
    {
        if (!filaMejoras.activeInHierarchy) return;
        recursos.Mejorar(atributo);
        Actualizar();
    }

    private void Actualizar()
    {
        string costo = filaMejoras.activeSelf ? "   |   1 XP por mejora" : "";
        textoXP.text = $"+{RecursosJugador.XPPorPartido} XP   |   Saldo: {recursos.XP} XP{costo}";
        ActualizarBoton(botonFuerza, AtributoJugador.Fuerza, "Fuerza");
        ActualizarBoton(botonVision, AtributoJugador.Vision, "Visión");
        ActualizarBoton(botonPrecision, AtributoJugador.Precision, "Precisión");
        ActualizarBoton(botonVelocidad, AtributoJugador.Velocidad, "Velocidad");
    }

    private void ActualizarBoton(Button boton, AtributoJugador atributo, string nombre)
    {
        int nivel = recursos.Nivel(atributo);
        string detalle = atributo == AtributoJugador.Vision
            ? (nivel == 0 ? "Desbloquear 3er receptor" : "3er receptor desbloqueado")
            : $"+{nivel * RecursosJugador.MejoraPorPunto}%";
        boton.GetComponentInChildren<TextMeshProUGUI>(true).text = $"{nombre}\n{detalle}";
        boton.interactable = recursos.PuedeMejorar(atributo);
    }
}
