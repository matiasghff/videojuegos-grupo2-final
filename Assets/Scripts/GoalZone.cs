using UnityEngine;

public class GoalZone : MonoBehaviour
{
    [SerializeField] private string tagBuscado = "Pelota";

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.gameObject.CompareTag(tagBuscado)) return;

        // Issue #5: en un pase, un balón que entra al arco no es gol
        // (la jugada se pierde al salir de la cancha, como cualquier pase errado)
        BallInput input = collision.GetComponent<BallInput>();
        if (input != null && (!input.enabled || !input.jugadaIniciada ||
            input.modoDribbling || input.tipoGolpeo == TipoGolpeo.Pase)) return;
        if (collision.TryGetComponent(out BallPhysics fisica) && fisica.Altura > 1.8f) return;

        // Ejecuta el evento global de gol, el cual MatchCore escucha
        EventManager.TriggerOnGolAnotado();
    }
}
