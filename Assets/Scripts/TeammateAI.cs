using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class TeammateAI : MonoBehaviour
{
    public Transform targetBall; 
    public float speed = 1.5f; // Es más lento que el defensor, como pediste
    
    private Rigidbody2D rb;
    private bool canMove = false; 

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        EventManager.OnPlayerStartedAiming += StartMoving;
    }

    void OnDisable()
    {
        EventManager.OnPlayerStartedAiming -= StartMoving;
    }

    private void StartMoving()
    {
        // Solo sigue la pelota si está asignada
        if (targetBall == null)
        {
            GameObject ball = GameObject.Find("Pelota");
            if (ball != null) targetBall = ball.transform;
        }
        canMove = true;
    }

    void FixedUpdate() 
    {
        if (!canMove || targetBall == null) return; 

        // El compañero persigue el balón para intentar recibirlo
        Vector2 direction = ((Vector2)targetBall.position - rb.position).normalized;
        Vector2 newPosition = rb.position + (direction * speed * Time.fixedDeltaTime);
        rb.MovePosition(newPosition);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.name == "Pelota")
        {
            canMove = false;
            
            Rigidbody2D ballRb = collision.GetComponent<Rigidbody2D>();
            if (ballRb != null)
            {
                ballRb.linearVelocity = Vector2.zero;
                ballRb.angularVelocity = 0f;
            }

            EventManager.TriggerPaseExitoso();
        }
    }
}