using UnityEngine;

public class SlingshotAudio : MonoBehaviour
{
    public AudioSource audioSourceCarga; // Asigna aquí el 3er AudioSource del GameManager

    public void ReproducirCarga(float fuerza)
    {
        if (audioSourceCarga != null)
        {
            // El pitch aumenta a medida que se carga el tiro, dando una sensación de mayor tensión
            audioSourceCarga.pitch = 1f + (fuerza * 0.1f);
            if (!audioSourceCarga.isPlaying) audioSourceCarga.Play();
        }
    }

    public void DetenerCarga()
    {
        if (audioSourceCarga != null && audioSourceCarga.isPlaying) audioSourceCarga.Stop();
    }
}