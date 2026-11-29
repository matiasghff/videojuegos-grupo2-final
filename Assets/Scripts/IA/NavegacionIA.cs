using System;
using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// COMPONENTE DE NAVEGACIÓN (Sesión 10 - Component pattern / Sesión 12 - Path Finding)
// Se agrega en el Inspector al prefab del agente, junto a DefenderAI o TeammateAI.
// - Si la línea recta al objetivo está libre: va directo (solo Velocity Computation).
// - Si hay un obstáculo en medio: corre A* (GridAStar) y entrega la ruta punto a punto.
//   La ruta se recalcula cada "intervaloReplan" segundos, no en cada frame (A* es caro).
// Si el agente NO tiene este componente, simplemente va directo a su objetivo.
// =====================================================================

public class NavegacionIA : MonoBehaviour
{
    [Header("Grilla de A* (Approximate Cell Decomposition)")]
    [Tooltip("Tamaño de cada celda (unidades de mundo).")]
    public float tamCelda = 0.15f;
    [Tooltip("Margen alrededor del agente y su objetivo que cubre la grilla.")]
    public float margenZona = 2.5f;

    [Header("Seguimiento de la ruta")]
    [Tooltip("Cada cuántos segundos se recalcula la ruta.")]
    public float intervaloReplan = 0.3f;
    [Tooltip("Distancia extra que se deja a los obstáculos.")]
    public float margenSeguridad = 0.05f;
    [Tooltip("Distancia a la que se da por alcanzado un punto de la ruta.")]
    public float distanciaWaypoint = 0.12f;

    [Header("Depuración")]
    public bool dibujarRuta = true;

    public bool UsandoAStar { get; private set; }
    public bool EnTramoFinal { get; private set; } = true;
    public List<Vector2> Ruta => ruta;

    private float radioAgente = 0.15f;
    private Func<List<ObstaculoCircular>> proveedorObstaculos;
    private List<Vector2> ruta = new List<Vector2>();
    private int indice;
    private float tiempoParaReplan;

    // El script de IA del mismo GameObject le dice su tamaño y qué cuenta como obstáculo
    public void Inicializar(float radio, Func<List<ObstaculoCircular>> proveedor)
    {
        radioAgente = radio;
        proveedorObstaculos = proveedor;
        Reiniciar();
    }

    public Vector2 SiguientePunto(Vector2 posicion, Vector2 objetivo, float dt)
    {
        tiempoParaReplan -= dt;
        List<ObstaculoCircular> obstaculos = proveedorObstaculos != null ? proveedorObstaculos() : new List<ObstaculoCircular>();

        if (!HayObstaculoEntre(posicion, objetivo, obstaculos))
        {
            UsandoAStar = false;
            EnTramoFinal = true;
            ruta.Clear();
            return objetivo;
        }

        if (!UsandoAStar || tiempoParaReplan <= 0f || ruta.Count == 0)
        {
            float inflado = radioAgente + margenSeguridad;
            ruta = GridAStar.Buscar(posicion, objetivo, obstaculos, inflado, tamCelda, margenZona);
            if (ruta.Count == 0)
            {
                // El desvío puede quedar fuera de la grilla: se reintenta con una zona más grande
                ruta = GridAStar.Buscar(posicion, objetivo, obstaculos, inflado, tamCelda, margenZona * 2f);
            }
            indice = 0;
            tiempoParaReplan = intervaloReplan;
            UsandoAStar = true;
        }

        if (ruta.Count == 0)
        {
            EnTramoFinal = true; // sin camino: movimiento local directo
            return objetivo;
        }

        while (indice < ruta.Count - 1 && (ruta[indice] - posicion).magnitude < distanciaWaypoint)
        {
            indice++;
        }

        EnTramoFinal = indice >= ruta.Count - 1;
        return ruta[indice];
    }

    public void Reiniciar()
    {
        ruta.Clear();
        indice = 0;
        UsandoAStar = false;
        EnTramoFinal = true;
        tiempoParaReplan = 0f;
    }

    // ¿El segmento a-b pasa por algún obstáculo (inflado por el radio del agente)?
    private bool HayObstaculoEntre(Vector2 a, Vector2 b, List<ObstaculoCircular> obstaculos)
    {
        float inflado = radioAgente + margenSeguridad;
        foreach (ObstaculoCircular o in obstaculos)
        {
            if (DistanciaPuntoSegmento(o.centro, a, b) < o.radio + inflado) return true;
        }
        return false;
    }

    private static float DistanciaPuntoSegmento(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float largo2 = ab.sqrMagnitude;
        if (largo2 < 0.000001f) return (p - a).magnitude;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / largo2);
        return (p - (a + ab * t)).magnitude;
    }

    void OnDrawGizmos()
    {
        if (!dibujarRuta || !Application.isPlaying || !UsandoAStar || ruta.Count == 0) return;
        Gizmos.color = Color.cyan;
        Vector3 anterior = transform.position;
        foreach (Vector2 p in ruta)
        {
            Gizmos.DrawLine(anterior, p);
            Gizmos.DrawWireSphere(p, 0.03f);
            anterior = p;
        }
    }
}
