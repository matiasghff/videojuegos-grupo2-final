using System;

// =====================================================================
// ÁRBOL DE DECISIÓN (Sesión 13, parte 2 - Decision Making)
// Misma estructura que la clase:
//   Node (abstracto)            -> NodoArbol
//   DecisionNode (abstracto)    -> NodoDecision      (GetBranch -> ObtenerRama)
//   BinaryDecision              -> DecisionBinaria   (YesNode / NoNode -> nodoSi / nodoNo)
//   BoolDecision / ObjectDecision -> DecisionBool    (el "Evaluator" es una función)
//   DoubleDecision (min/max)    -> DecisionRango
//   ActionNode                  -> NodoAccion        (Decide() devuelve this)
//
// Cada evaluador es una función (lambda) que lee la percepción del agente,
// así el árbol no conoce Unity: solo pregunta y entrega una acción.
// =====================================================================

public abstract class NodoArbol
{
    // Recorre el árbol desde este nodo y devuelve la acción elegida.
    public abstract NodoAccion Decidir();
}

public abstract class NodoDecision : NodoArbol
{
    protected abstract NodoArbol ObtenerRama();

    public override NodoAccion Decidir()
    {
        return ObtenerRama().Decidir();
    }
}

public abstract class DecisionBinaria : NodoDecision
{
    public NodoArbol nodoSi;
    public NodoArbol nodoNo;

    protected abstract bool Evaluar();

    protected override NodoArbol ObtenerRama()
    {
        return Evaluar() ? nodoSi : nodoNo;
    }
}

// Evalúa un único valor booleano (no usa AND/OR: las combinaciones se arman con la forma del árbol).
public class DecisionBool : DecisionBinaria
{
    public readonly string pregunta;
    private readonly Func<bool> evaluador;

    public DecisionBool(string pregunta, Func<bool> evaluador)
    {
        this.pregunta = pregunta;
        this.evaluador = evaluador;
    }

    protected override bool Evaluar()
    {
        return evaluador();
    }
}

// Evalúa si un valor numérico está dentro de un rango [min, max].
public class DecisionRango : DecisionBinaria
{
    public readonly string pregunta;
    private readonly Func<float> valor;
    private readonly float min;
    private readonly float max;

    public DecisionRango(string pregunta, Func<float> valor, float min, float max)
    {
        this.pregunta = pregunta;
        this.valor = valor;
        this.min = min;
        this.max = max;
    }

    protected override bool Evaluar()
    {
        float v = valor();
        return v >= min && v <= max;
    }
}

public class NodoAccion : NodoArbol
{
    public readonly string Nombre;

    public NodoAccion(string nombre)
    {
        Nombre = nombre;
    }

    public override NodoAccion Decidir()
    {
        return this;
    }
}
