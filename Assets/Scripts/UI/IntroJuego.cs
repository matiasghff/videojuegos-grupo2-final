using UnityEngine;

// intro corta al abrir el juego. la animacion esta en el clip Intro (Animator);
// el clip llama a Terminar() al final. solo se ve la primera vez y se salta con cualquier tecla.
[RequireComponent(typeof(Animator))]
public class IntroJuego : MonoBehaviour
{
    private static bool yaMostrada;

    void Start()
    {
        if (yaMostrada)
        {
            Terminar();
            return;
        }
        yaMostrada = true;
        transform.SetAsLastSibling();
    }

    void Update()
    {
        if (Input.anyKeyDown) Terminar();
    }

    public void Terminar()
    {
        gameObject.SetActive(false);
    }
}
