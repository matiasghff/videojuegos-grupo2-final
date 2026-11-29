using UnityEngine;

public class BallInput : MonoBehaviour
{
    [Header("UI y Flujo")]
    public GameObject widgetImpactoPanel;

    [Header("Modo de Juego")]
    public bool modoDribbling = false;

    [Header("Físicas de Tiro")]
    public float potenciaMultiplicador = 3f;
    public float fuerzaMaxima = 15f;

    [Header("Físicas de Regate")]
    public float velocidadDribbling = 5f;

    [Header("Visuales de Apuntado")]
    public GameObject flechaVisual; 
    public float grosorFlecha = 0.3f;
    public float multiplicadorLargoFlecha = 0.5f;

    [HideInInspector] 
    public bool jugadaIniciada = false; 

    private Rigidbody2D rb;
    private Vector2 posInicialMouse;
    private bool estaArrastrando = false;
    private Vector2 fuerzaPendiente;
    private bool esperandoImpacto = false; 

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (flechaVisual != null) flechaVisual.SetActive(false);
        if (widgetImpactoPanel != null) widgetImpactoPanel.SetActive(false);
    }

    public void ResetearEstadoInput()
    {
        estaArrastrando = false;
        esperandoImpacto = false;
        jugadaIniciada = false; // ESTO CONGELA A LOS DEFENSAS
        
        if (flechaVisual != null) flechaVisual.SetActive(false);
        if (rb != null) 
        {
            rb.linearVelocity = Vector2.zero; 
            rb.angularVelocity = 0f;
        }
    }

    void Update()
    {
        if (modoDribbling)
        {
            ProcesarMovimientoWASD();
        }
        else
        {
            ProcesarMecanicaResortera();
        }
    }

    private void ProcesarMovimientoWASD()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");

        // Al mínimo toque de teclas, se suelta a los perros
        if (moveX != 0 || moveY != 0) 
        {
            jugadaIniciada = true; 
        }

        rb.linearVelocity = new Vector2(moveX, moveY).normalized * velocidadDribbling;
    }

    private void ProcesarMecanicaResortera()
    {
        if (esperandoImpacto) return;

        if (Input.GetMouseButtonDown(0))
        {
            posInicialMouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            estaArrastrando = true;
            if (flechaVisual != null) flechaVisual.SetActive(true);
        }

        if (Input.GetMouseButton(0) && estaArrastrando)
        {
            Vector2 posActualMouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2 direccionVector = posInicialMouse - posActualMouse;

            if (flechaVisual != null)
            {
                float angulo = Mathf.Atan2(direccionVector.y, direccionVector.x) * Mathf.Rad2Deg;
                flechaVisual.transform.rotation = Quaternion.Euler(0, 0, angulo - 90f);

                float distancia = Mathf.Clamp(direccionVector.magnitude, 0f, fuerzaMaxima / potenciaMultiplicador);
                flechaVisual.transform.localScale = new Vector3(grosorFlecha, distancia * multiplicadorLargoFlecha, 1f);
            }
        }

        if (Input.GetMouseButtonUp(0) && estaArrastrando)
        {
            estaArrastrando = false;
            if (flechaVisual != null) flechaVisual.SetActive(false);

            Vector2 posFinalMouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            fuerzaPendiente = (posInicialMouse - posFinalMouse) * potenciaMultiplicador;
            
            if (fuerzaPendiente.magnitude > fuerzaMaxima)
            {
                fuerzaPendiente = fuerzaPendiente.normalized * fuerzaMaxima;
            }

            if (widgetImpactoPanel != null) 
            {
                esperandoImpacto = true; 
                widgetImpactoPanel.SetActive(true);
            }
            else 
            {
                EjecutarDisparo();
            }
        }
    }

    public void EjecutarDisparo()
    {
        jugadaIniciada = true; // Al patear, se activa la IA del arquero y defensas
        rb.AddForce(fuerzaPendiente, ForceMode2D.Impulse);
    }
}