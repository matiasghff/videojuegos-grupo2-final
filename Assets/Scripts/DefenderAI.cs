using UnityEngine;

public class DefenderAI : MonoBehaviour
{
    public bool esArquero = false;
    public float velocidadBase = 3f;
    
    private Transform pelota;
    private Rigidbody2D rb;
    private BallInput ballInput;
    private float tiempoActivo = 0f;

    void Start()
    {
        GameObject pelotaObj = GameObject.FindGameObjectWithTag("Pelota");
        if (pelotaObj != null) 
        {
            pelota = pelotaObj.transform;
            ballInput = pelotaObj.GetComponent<BallInput>(); 
        }
        rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        tiempoActivo = 0f;
    }

    void FixedUpdate()
    {
        tiempoActivo += Time.fixedDeltaTime;

        if (pelota == null || ballInput == null) return;

        // Se mantienen estáticos hasta que inicias el movimiento/disparo
        if (!ballInput.jugadaIniciada) return;

        Vector2 targetPos;
        if (esArquero)
        {
            float targetX = Mathf.Clamp(pelota.position.x, -1.0f, 1.0f);
            targetPos = new Vector2(targetX, transform.position.y);
        }
        else
        {
            // El defensor simplemente va hacia la posición de la pelota
            targetPos = pelota.position;
        }

        // CORRECCIÓN CLAVE: MoveTowards garantiza velocidad constante en unidades/segundo, eliminando el efecto "misil" de Lerp
        Vector2 nuevaPos = Vector2.MoveTowards(transform.position, targetPos, velocidadBase * Time.fixedDeltaTime);
        rb.MovePosition(nuevaPos);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (tiempoActivo > 0.5f && collision.gameObject.CompareTag("Pelota"))
        {
            if (MatchCore.Instancia != null) MatchCore.Instancia.AgitarCamara();
            EventManager.TriggerOnBallStolen();
        }
    }
}