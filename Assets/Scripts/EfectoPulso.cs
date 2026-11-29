using UnityEngine;

public class EfectoPulso : MonoBehaviour
{
    private SpriteRenderer sr;
    public float velocidad = 4f;
    public float transparenciaMinima = 0.2f;
    public float transparenciaMaxima = 0.7f;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (sr != null)
        {
            Color c = sr.color;
            // Interpola el canal Alpha (transparencia) usando una onda senoidal
            c.a = Mathf.Lerp(transparenciaMinima, transparenciaMaxima, (Mathf.Sin(Time.time * velocidad) + 1f) / 2f);
            sr.color = c;
        }
    }
}