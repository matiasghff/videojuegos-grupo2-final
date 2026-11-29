using UnityEngine;

public abstract class JugadaEspecial : MonoBehaviour
{
    // Coloca el balón y los actores antes de que el jugador entre a la cancha.
    public abstract void Preparar(BallInput balon, AtributosCancha atributos);
}
