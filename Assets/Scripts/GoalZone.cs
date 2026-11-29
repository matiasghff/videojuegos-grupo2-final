using UnityEngine;

public class GoalZone : MonoBehaviour
{
    [SerializeField] private string tagBuscado = "Pelota";

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag(tagBuscado))
        {
            // Ejecuta el evento global de gol, el cual MatchCore escucha
            EventManager.TriggerOnGolAnotado();
        }
    }
}