using TMPro;
using UnityEngine;

// para probar la tanda (T iniciar, C cancelar, G/F gol/fallo, 1-2-3 punteria del rival)
public class PruebaTandaController : MonoBehaviour
{
    public TandaPenalesJugable tanda;
    public TextMeshProUGUI textoInfo;

    private int resultadosRecibidos;
    private string ultimoResultado = "-";

    void Update()
    {
        if (tanda == null) return;

        if (Input.GetKeyDown(KeyCode.T))
        {
            resultadosRecibidos = 0;
            ultimoResultado = "en curso...";
            tanda.Iniciar(gano =>
            {
                resultadosRecibidos++;
                ultimoResultado = gano ? "GANÓ EL JUGADOR" : "GANÓ EL RIVAL";
            });
        }
        if (Input.GetKeyDown(KeyCode.C))
        {
            tanda.Cancelar();
            ultimoResultado = "cancelada (no debe llegar resultado)";
        }
        if (Input.GetKeyDown(KeyCode.G)) tanda.ForzarTiroJugador(true);
        if (Input.GetKeyDown(KeyCode.F)) tanda.ForzarTiroJugador(false);
        if (Input.GetKeyDown(KeyCode.Alpha1)) tanda.probabilidadDesvioRival = 1f;
        if (Input.GetKeyDown(KeyCode.Alpha2)) tanda.probabilidadDesvioRival = 0f;
        if (Input.GetKeyDown(KeyCode.Alpha3)) tanda.probabilidadDesvioRival = 0.05f;

        if (textoInfo != null)
        {
            textoInfo.text =
                "<b>PRUEBA TANDA DE PENALES</b>\n" +
                "T iniciar | C cancelar | G gol / F fallo (tiro actual)\n" +
                "1 rival siempre la tira afuera | 2 nunca | 3 normal (5%)\n\n" +
                $"Rival la tira afuera: {tanda.probabilidadDesvioRival:P0}\n" +
                $"En curso: {(tanda.EnCurso ? "sí" : "no")}\n" +
                $"Resultado: <b>{ultimoResultado}</b>\n" +
                $"Veces que llegó el resultado: {resultadosRecibidos} (debe ser 1)";
        }
    }
}
