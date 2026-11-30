using UnityEngine;

public enum AtributoJugador { Fuerza, Vision, Precision, Velocidad }

public readonly struct AtributosCancha
{
    public readonly float Fuerza;
    public readonly float Precision;
    public readonly float Velocidad;
    public readonly bool ReceptorAdicional;

    public AtributosCancha(float fuerza, float precision, float velocidad, bool receptorAdicional)
    {
        Fuerza = fuerza;
        Precision = precision;
        Velocidad = velocidad;
        ReceptorAdicional = receptorAdicional;
    }
}

public class RecursosJugador
{
    public const int XPPorPartido = 2;
    public const int MejoraPorPunto = 10;

    private readonly int[] niveles = new int[4];
    private int ultimaRondaCompletada = -1;

    public float Estamina { get; private set; } = 100f;
    public int XP { get; private set; }
    public bool ConFatiga => Estamina < 20f;

    public int Nivel(AtributoJugador atributo) => niveles[(int)atributo];

    public void ReiniciarEstamina() => Estamina = 100f;

    public void DarRecursosDemo()
    {
        ReiniciarEstamina();
        XP += XPPorPartido;
    }

    public void Desgastar(float costo) => Estamina = Mathf.Clamp(Estamina - costo, 0f, 100f);

    public void CompletarPartido(int ronda)
    {
        if (ronda <= ultimaRondaCompletada) return;
        ultimaRondaCompletada = ronda;
        XP += XPPorPartido;
    }

    public bool PuedeMejorar(AtributoJugador atributo)
    {
        return XP > 0 && (atributo != AtributoJugador.Vision || Nivel(atributo) == 0);
    }

    public void Mejorar(AtributoJugador atributo)
    {
        if (!PuedeMejorar(atributo)) return;
        niveles[(int)atributo]++;
        XP--;
    }

    private float Factor(AtributoJugador atributo)
    {
        return (1f + Nivel(atributo) * MejoraPorPunto / 100f) * (ConFatiga ? 0.75f : 1f);
    }

    public AtributosCancha AtributosEfectivos()
    {
        return new AtributosCancha(Factor(AtributoJugador.Fuerza), Factor(AtributoJugador.Precision),
            Factor(AtributoJugador.Velocidad), Nivel(AtributoJugador.Vision) > 0);
    }
}
