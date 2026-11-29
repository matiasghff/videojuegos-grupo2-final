using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// VELOCITY COMPUTATION (Sesión 12 - Movement Behaviors, versión cinemática)
//   Seek:    Df = N(Pf - Pi)            Vf = v * Df
//   Flee:    Df = -N(Pf - Pi)           Vf = v * Df
//   Arrival: Seek, pero frena proporcional a la distancia dentro de un radio
//   Separation (comportamiento de grupo): Flee de los vecinos cercanos,
//            más fuerte mientras más cerca estén.
// Todos devuelven una velocidad (unidades/segundo). El agente la aplica en FixedUpdate.
// =====================================================================

public static class Steering
{
    public static Vector2 Seek(Vector2 posicion, Vector2 objetivo, float velocidad)
    {
        Vector2 d = objetivo - posicion;
        if (d.sqrMagnitude < 0.000001f) return Vector2.zero;
        return d.normalized * velocidad;
    }

    public static Vector2 Flee(Vector2 posicion, Vector2 amenaza, float velocidad)
    {
        return -Seek(posicion, amenaza, velocidad);
    }

    public static Vector2 Arrival(Vector2 posicion, Vector2 objetivo, float velocidadMax, float radioFrenado)
    {
        Vector2 d = objetivo - posicion;
        float distancia = d.magnitude;
        if (distancia < 0.02f) return Vector2.zero;

        Vector2 direccion = d / distancia;
        if (distancia < radioFrenado)
        {
            // Dentro del radio: velocidad proporcional a la distancia (k = vMax / radio)
            return direccion * (velocidadMax * distancia / radioFrenado);
        }
        return direccion * velocidadMax;
    }

    public static Vector2 Separacion(Vector2 posicion, List<Vector2> vecinos, float radio)
    {
        Vector2 empuje = Vector2.zero;
        foreach (Vector2 vecino in vecinos)
        {
            Vector2 d = posicion - vecino;
            float distancia = d.magnitude;
            if (distancia > 0.0001f && distancia < radio)
            {
                empuje += (d / distancia) * (1f - distancia / radio);
            }
        }
        return empuje;
    }
}
