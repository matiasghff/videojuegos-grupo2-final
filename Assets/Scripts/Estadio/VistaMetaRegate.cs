using UnityEngine;

// dibujo de la meta del regate: linea discontinua con un banderin en cada punta.
// MatchCore le pasa el ancho de la cancha cada vez que aparece.
public class VistaMetaRegate : MonoBehaviour
{
    [SerializeField] private SpriteRenderer linea;
    [SerializeField] private Transform banderaIzquierda;
    [SerializeField] private Transform banderaDerecha;

    public void CambiarAncho(float ancho)
    {
        if (linea != null) linea.size = new Vector2(ancho, linea.size.y);
        if (banderaIzquierda != null) banderaIzquierda.localPosition = new Vector3(-ancho * 0.5f, 0f, 0f);
        if (banderaDerecha != null) banderaDerecha.localPosition = new Vector3(ancho * 0.5f, 0f, 0f);
    }
}
