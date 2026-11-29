using System.Collections.Generic;
using UnityEngine;

public struct ObstaculoCircular
{
    public Vector2 centro;
    public float radio;

    public ObstaculoCircular(Vector2 centro, float radio)
    {
        this.centro = centro;
        this.radio = radio;
    }
}

// =====================================================================
// PATH FINDING (Sesión 12)
// 1. Construcción del grafo: Approximate Cell Decomposition.
//    Se pone una grilla sobre la zona entre el agente y su objetivo.
//    Cada celda libre es un nodo; se conecta con sus 8 vecinas libres.
// 2. Búsqueda: A* con f(n) = g(n) + h(n), h = distancia euclidiana.
//    Costo 1 en recto y raíz de 2 en diagonal, así la heurística euclidiana
//    nunca sobreestima (es admisible). No se permite "cortar esquinas".
//    Se usan las listas TO_VISIT / VISITED y cameFrom como en la clase.
// Es costoso, por eso el componente NavegacionIA solo lo llama cada cierto intervalo
// y solo si hay un obstáculo en la línea recta.
// =====================================================================

public static class GridAStar
{
    private const int MaxCeldasPorEje = 60;
    private static readonly float Raiz2 = Mathf.Sqrt(2f);

    public static List<Vector2> Buscar(Vector2 inicio, Vector2 meta, List<ObstaculoCircular> obstaculos,
                                       float inflado, float tamCelda, float margenZona)
    {
        List<Vector2> ruta = new List<Vector2>();

        // ---------- 1. Construir la grilla (grafo) ----------
        Vector2 min = Vector2.Min(inicio, meta) - Vector2.one * margenZona;
        Vector2 max = Vector2.Max(inicio, meta) + Vector2.one * margenZona;

        float celda = Mathf.Max(0.05f, tamCelda);
        int cols = Mathf.CeilToInt((max.x - min.x) / celda);
        int filas = Mathf.CeilToInt((max.y - min.y) / celda);
        if (cols > MaxCeldasPorEje || filas > MaxCeldasPorEje)
        {
            celda = Mathf.Max((max.x - min.x), (max.y - min.y)) / MaxCeldasPorEje;
            cols = Mathf.CeilToInt((max.x - min.x) / celda);
            filas = Mathf.CeilToInt((max.y - min.y) / celda);
        }
        cols = Mathf.Max(cols, 1);
        filas = Mathf.Max(filas, 1);
        int total = cols * filas;

        bool[] bloqueada = new bool[total];
        for (int c = 0; c < cols; c++)
        {
            for (int f = 0; f < filas; f++)
            {
                Vector2 centro = CentroCelda(c, f, min, celda);
                foreach (ObstaculoCircular o in obstaculos)
                {
                    if ((centro - o.centro).sqrMagnitude < (o.radio + inflado) * (o.radio + inflado))
                    {
                        bloqueada[Indice(c, f, cols)] = true;
                        break;
                    }
                }
            }
        }

        int nodoInicio = CeldaDe(inicio, min, celda, cols, filas);
        int nodoMeta = CeldaDe(meta, min, celda, cols, filas);
        bool metaBloqueada = bloqueada[nodoMeta];
        bloqueada[nodoInicio] = false; // el agente siempre puede salir de donde está

        if (metaBloqueada)
        {
            nodoMeta = CeldaLibreMasCercana(meta, bloqueada, min, celda, cols, filas);
            if (nodoMeta < 0) return ruta;
        }

        // ---------- 2. A* ----------
        float[] g = new float[total];
        float[] fCosto = new float[total];
        int[] vieneDe = new int[total];
        bool[] visitado = new bool[total];
        bool[] enPorVisitar = new bool[total];
        for (int i = 0; i < total; i++) { g[i] = float.PositiveInfinity; vieneDe[i] = -1; }

        List<int> porVisitar = new List<int>();
        g[nodoInicio] = 0f;
        fCosto[nodoInicio] = Heuristica(nodoInicio, nodoMeta, cols);
        porVisitar.Add(nodoInicio);
        enPorVisitar[nodoInicio] = true;

        while (porVisitar.Count > 0)
        {
            // Sacar el nodo con menor f(n)
            int mejorPos = 0;
            for (int i = 1; i < porVisitar.Count; i++)
            {
                if (fCosto[porVisitar[i]] < fCosto[porVisitar[mejorPos]]) mejorPos = i;
            }
            int s = porVisitar[mejorPos];
            porVisitar.RemoveAt(mejorPos);
            enPorVisitar[s] = false;

            if (s == nodoMeta)
            {
                ConstruirRuta(s, vieneDe, min, celda, cols, ruta);
                if (!metaBloqueada && ruta.Count > 0) ruta[ruta.Count - 1] = meta;
                return ruta;
            }

            visitado[s] = true;
            int sc = s % cols;
            int sf = s / cols;

            for (int dc = -1; dc <= 1; dc++)
            {
                for (int df = -1; df <= 1; df++)
                {
                    if (dc == 0 && df == 0) continue;
                    int nc = sc + dc;
                    int nf = sf + df;
                    if (nc < 0 || nf < 0 || nc >= cols || nf >= filas) continue;

                    int vecino = Indice(nc, nf, cols);
                    if (bloqueada[vecino] || visitado[vecino]) continue;

                    bool diagonal = dc != 0 && df != 0;
                    if (diagonal)
                    {
                        // No cortar esquinas: las dos celdas rectas deben estar libres
                        if (bloqueada[Indice(sc + dc, sf, cols)] || bloqueada[Indice(sc, sf + df, cols)]) continue;
                    }

                    float nuevoG = g[s] + (diagonal ? Raiz2 : 1f);
                    if (nuevoG < g[vecino])
                    {
                        g[vecino] = nuevoG;
                        fCosto[vecino] = nuevoG + Heuristica(vecino, nodoMeta, cols);
                        vieneDe[vecino] = s;
                        if (!enPorVisitar[vecino])
                        {
                            porVisitar.Add(vecino);
                            enPorVisitar[vecino] = true;
                        }
                    }
                }
            }
        }

        return ruta; // vacía = no hay camino
    }

    // Distancia euclidiana medida en celdas (admisible con costos 1 / raíz de 2)
    private static float Heuristica(int a, int b, int cols)
    {
        float dx = (a % cols) - (b % cols);
        float dy = (a / cols) - (b / cols);
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    private static void ConstruirRuta(int nodo, int[] vieneDe, Vector2 min, float celda, int cols, List<Vector2> ruta)
    {
        List<int> nodos = new List<int>();
        while (nodo >= 0)
        {
            nodos.Add(nodo);
            nodo = vieneDe[nodo];
        }
        nodos.Reverse();
        // Se omite el primer nodo (la celda donde ya está el agente)
        for (int i = 1; i < nodos.Count; i++)
        {
            ruta.Add(CentroCelda(nodos[i] % cols, nodos[i] / cols, min, celda));
        }
    }

    private static int CeldaLibreMasCercana(Vector2 punto, bool[] bloqueada, Vector2 min, float celda, int cols, int filas)
    {
        int mejor = -1;
        float mejorDist = float.PositiveInfinity;
        for (int i = 0; i < bloqueada.Length; i++)
        {
            if (bloqueada[i]) continue;
            float d = (CentroCelda(i % cols, i / cols, min, celda) - punto).sqrMagnitude;
            if (d < mejorDist) { mejorDist = d; mejor = i; }
        }
        return mejor;
    }

    private static int Indice(int c, int f, int cols) => f * cols + c;

    private static Vector2 CentroCelda(int c, int f, Vector2 min, float celda)
    {
        return new Vector2(min.x + (c + 0.5f) * celda, min.y + (f + 0.5f) * celda);
    }

    private static int CeldaDe(Vector2 p, Vector2 min, float celda, int cols, int filas)
    {
        int c = Mathf.Clamp(Mathf.FloorToInt((p.x - min.x) / celda), 0, cols - 1);
        int f = Mathf.Clamp(Mathf.FloorToInt((p.y - min.y) / celda), 0, filas - 1);
        return Indice(c, f, cols);
    }
}
