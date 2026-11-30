using UnityEngine;

public class FormationVisualizer : MonoBehaviour
{
    [SerializeField] private GameObject fichaLocalPrefab;
    [SerializeField] private GameObject fichaRivalPrefab;
    [SerializeField] private Transform fichas;

    public float anchoMediaCancha = 3f;
    public float altoMediaCancha = 4.5f;

    private static readonly Vector2[][] Posiciones =
    {
        new Vector2[]
        {
            new(-0.85f, 0.6f), new(-0.4f, 0.7f), new(0.4f, 0.7f), new(0.85f, 0.6f),
            new(-0.48f, 0.35f), new(0f, 0.45f), new(0.48f, 0.35f),
            new(-0.765f, 0.1f), new(0f, 0.05f), new(0.765f, 0.1f)
        },
        new Vector2[]
        {
            new(-0.85f, 0.65f), new(-0.4f, 0.75f), new(0.4f, 0.75f), new(0.85f, 0.65f),
            new(-0.765f, 0.35f), new(-0.4f, 0.4f), new(0.4f, 0.4f), new(0.765f, 0.35f),
            new(-0.32f, 0.1f), new(0.32f, 0.1f)
        },
        new Vector2[]
        {
            new(-0.85f, 0.55f), new(-0.48f, 0.7f), new(0f, 0.75f), new(0.48f, 0.7f), new(0.85f, 0.55f),
            new(-0.68f, 0.3f), new(-0.4f, 0.35f), new(0.4f, 0.35f), new(0.68f, 0.3f), new(0f, 0.1f)
        }
    };

    void Awake()
    {
        DibujarEquipo(fichaLocalPrefab, -1f);
        DibujarEquipo(fichaRivalPrefab, 1f);
        MostrarFichas(false);
    }

    private void DibujarEquipo(GameObject prefab, float lado)
    {
        InstanciarFicha(prefab, 0f, lado * (altoMediaCancha - 0.2f));
        foreach (Vector2 posicion in Posiciones[Random.Range(0, Posiciones.Length)])
            InstanciarFicha(prefab, posicion.x * anchoMediaCancha, posicion.y * altoMediaCancha * lado);
    }

    private void InstanciarFicha(GameObject prefab, float x, float y)
    {
        GameObject ficha = Instantiate(prefab, fichas, false);
        ficha.transform.localPosition = new Vector3(x, y, -1f);
    }

    public void MostrarFichas(bool mostrar) => fichas.gameObject.SetActive(mostrar);
}
