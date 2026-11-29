using UnityEngine;

public class MetaRegate : MonoBehaviour
{
    [Header("Configuración de Colisión")]
    [SerializeField] private string tagPelota = "Pelota";

    private void OnTriggerEnter2D(Collider2D colision)
    {
        if (colision.gameObject.CompareTag(tagPelota))
        {
            EventManager.TriggerOnRegateExitoso();
        }
    }
}