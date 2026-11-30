using System.Collections.Generic;
using UnityEngine;

// Marca un objeto como obstáculo estático para la navegación (A*).
// Se usa en la escena de prueba (conos) y se puede poner en cualquier objeto de la cancha.
// Las barreras de defensores (DefenderAI apagado) se consideran obstáculos automáticamente.
public class AIObstacle : MonoBehaviour
{
    public static readonly List<AIObstacle> Todos = new List<AIObstacle>();

    [Tooltip("Radio del obstáculo en unidades de mundo. Si es 0 se calcula desde el CircleCollider2D.")]
    public float radio = 0f;

    public float RadioMundo
    {
        get
        {
            if (radio > 0f) return radio;
            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col != null) return col.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);
            return 0.2f;
        }
    }

    void OnEnable() { Todos.Add(this); }
    void OnDisable() { Todos.Remove(this); }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, RadioMundo);
    }
}
