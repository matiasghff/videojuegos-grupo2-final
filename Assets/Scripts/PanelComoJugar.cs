using UnityEngine;

// pantalla "Como jugar" del menu. se abre con su boton y se cierra con Volver o Backspace.
public class PanelComoJugar : MonoBehaviour
{
    [SerializeField] private AudioSource sonidoClick;

    public void Abrir()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (sonidoClick != null) sonidoClick.Play();
    }

    public void Cerrar()
    {
        gameObject.SetActive(false);
        if (sonidoClick != null) sonidoClick.Play();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Backspace)) Cerrar();
    }
}
