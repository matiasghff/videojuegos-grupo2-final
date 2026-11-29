using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ConfigNavegacion
{
    [Tooltip("Tamaño de cada celda de la grilla de A* (unidades de mundo).")]
    public float tamCelda = 0.15f;
    [Tooltip("Margen alrededor del agente y su objetivo que cubre la grilla.")]
    public float margenZona = 2.5f;
    [Tooltip("Cada cuántos segundos se recalcula la ruta (A* es caro: no se corre en cada frame).")]
    public float intervaloReplan = 0.3f;
    [Tooltip("Distancia extra que se deja a los obstáculos.")]
    public float margenSeguridad = 0.05f;
    [Tooltip("Distancia a la que se da por alcanzado un punto de la ruta.")]
    public float distanciaWaypoint = 0.12f;
}

// =====================================================================
// NAVEGACIÓN = capa entre la decisión y la velocidad (Sesión 12).
// - Si la línea recta al objetivo está libre: no se busca nada, se va directo
//   (solo Velocity Computation, barato, se puede hacer cada frame).
// - Si hay un obstáculo en medio: se corre A* sobre la grilla y se sigue la
//   ruta punto a punto con Seek. La ruta se recalcula cada intervaloReplan
//   segundos porque el balón y los rivales se mueven.
// No es un MonoBehaviour: cada agente tiene el suyo (Component por composición),
// así no hay que agregar nada nuevo a la escena principal.
// =====================================================================

public class NavegadorIA
{
    private readonly ConfigNavegacion config;
    private readonly Func<List<ObstaculoCircular>> proveedorObstaculos;
    private readonly float radioAgente;

    private List<Vector2> ruta = new List<Vector2>();
    private int indice;
    private float tiempoParaReplan;

    public bool UsandoAStar { get; private set; }
    public bool EnTramoFinal { get; private set; } = true;
    public List<Vector2> Ruta => ruta;
    public int IndiceActual => indice;

    public NavegadorIA(ConfigNavegacion config, float radioAgente, Func<List<ObstaculoCircular>> proveedorObstaculos)
    {
        this.config = config ?? new ConfigNavegacion();
        this.radioAgente = radioAgente;
        this.proveedorObstaculos = proveedorObstaculos;
    }

    // Devuelve el punto al que el agente debe dirigirse en este paso.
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
            ruta = GridAStar.Buscar(posicion, objetivo, obstaculos, radioAgente + config.margenSeguridad,
                                    config.tamCelda, config.margenZona);
            if (ruta.Count == 0)
            {
                // El desvío puede quedar fuera de la grilla: se reintenta con una zona más grande
                ruta = GridAStar.Buscar(posicion, objetivo, obstaculos, radioAgente + config.margenSeguridad,
                                        config.tamCelda, config.margenZona * 2f);
            }
            indice = 0;
            tiempoParaReplan = config.intervaloReplan;
            UsandoAStar = true;
        }

        if (ruta.Count == 0)
        {
            // No hay camino: se cae a movimiento local directo
            EnTramoFinal = true;
            return objetivo;
        }

        while (indice < ruta.Count - 1 && (ruta[indice] - posicion).magnitude < config.distanciaWaypoint)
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
    public bool HayObstaculoEntre(Vector2 a, Vector2 b, List<ObstaculoCircular> obstaculos)
    {
        float inflado = radioAgente + config.margenSeguridad;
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
}
