using UnityEngine;

// un sector de la galeria. la animacion normal la hace el Animator;
// cuando su equipo hace un gol se acelera y salta un rato.
[RequireComponent(typeof(Animator))]
public class Hinchada : MonoBehaviour
{
    [SerializeField] private bool esLocal = true;
    [SerializeField] private float velocidadFestejo = 4f;
    [SerializeField] private float duracionFestejo = 2.5f;
    [SerializeField] private float salto = 0.05f;

    private Animator animador;
    private Vector3 posicionBase;
    private float festejo;

    void Awake()
    {
        animador = GetComponent<Animator>();
        posicionBase = transform.localPosition;
    }

    void Start()
    {
        // cada sector parte en un momento distinto para que no se muevan todos iguales
        animador.Play(0, 0, Random.value);
    }

    void OnEnable() => ControlFestejo.AlFestejar += AlFestejar;

    void OnDisable()
    {
        ControlFestejo.AlFestejar -= AlFestejar;
        transform.localPosition = posicionBase;
    }

    private void AlFestejar(bool nuestro)
    {
        if (nuestro == esLocal) festejo = duracionFestejo;
    }

    void Update()
    {
        if (festejo <= 0f) return;
        festejo -= Time.unscaledDeltaTime;
        bool festejando = festejo > 0f;
        animador.speed = festejando ? velocidadFestejo : 1f;
        float y = festejando ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 12f)) * salto : 0f;
        transform.localPosition = posicionBase + Vector3.up * y;
    }
}
