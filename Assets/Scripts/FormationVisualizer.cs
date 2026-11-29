using UnityEngine;
using System.Collections.Generic;

public class FormationVisualizer : MonoBehaviour
{
    [Header("Prefabs de Fichas")]
    public GameObject fichaLocalPrefab;
    public GameObject fichaRivalPrefab;

    [Header("Configuración Visual")]
    public Color colorPasto = new Color(0.15f, 0.55f, 0.22f); 
    public Color colorPastoOscuro = new Color(0.12f, 0.50f, 0.19f);
    public Color colorLineas = new Color(0.95f, 0.95f, 0.95f, 1f);
    public float grosorLinea = 0.05f;

    public float anchoMediaCancha = 3.0f; 
    public float altoMediaCancha = 4.5f;

    private List<GameObject> elementosVisuales = new List<GameObject>();
    private GameObject estadioRoot;

    void Start()
    {
        if (fichaLocalPrefab != null && fichaLocalPrefab.scene.IsValid()) fichaLocalPrefab.SetActive(false);
        if (fichaRivalPrefab != null && fichaRivalPrefab.scene.IsValid()) fichaRivalPrefab.SetActive(false);

        estadioRoot = new GameObject("EstadioProcedimental");
        estadioRoot.transform.SetParent(this.transform);
        estadioRoot.transform.localPosition = Vector3.zero;

        ConstruirEstadioLimpio();
        GenerarFormacionPartido();
    }

    private void ConstruirEstadioLimpio()
    {
        GameObject gradasRoot = new GameObject("GradasRoot");
        gradasRoot.transform.SetParent(estadioRoot.transform);
        gradasRoot.transform.localPosition = new Vector3(0, 0, 8f);

        float margen = 0.6f;
        float grosorGrada = 2.5f;
        float anchoTotal = (anchoMediaCancha * 2) + (margen * 2);
        float altoTotal = (altoMediaCancha * 2) + (margen * 2);

        void CrearGradaLimpia(string nombre, Vector2 pos, Vector2 escala)
        {
            GameObject bloque = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bloque.name = nombre;
            bloque.transform.SetParent(gradasRoot.transform);
            bloque.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            bloque.transform.localScale = new Vector3(escala.x, escala.y, 1f);
            Destroy(bloque.GetComponent<Collider>());
            
            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(0.15f, 0.15f, 0.17f); 
            bloque.GetComponent<MeshRenderer>().material = mat;
            elementosVisuales.Add(bloque);
        }

        CrearGradaLimpia("GradaIzq", new Vector2(-anchoMediaCancha - margen - (grosorGrada/2), 0), new Vector2(grosorGrada, altoTotal + grosorGrada*2));
        CrearGradaLimpia("GradaDer", new Vector2(anchoMediaCancha + margen + (grosorGrada/2), 0), new Vector2(grosorGrada, altoTotal + grosorGrada*2));
        CrearGradaLimpia("GradaArriba", new Vector2(0, altoMediaCancha + margen + (grosorGrada/2)), new Vector2(anchoTotal, grosorGrada));
        CrearGradaLimpia("GradaAbajo", new Vector2(0, -altoMediaCancha - margen - (grosorGrada/2)), new Vector2(anchoTotal, grosorGrada));

        GameObject pista = GameObject.CreatePrimitive(PrimitiveType.Quad);
        pista.name = "PistaAtletica";
        pista.transform.SetParent(estadioRoot.transform);
        pista.transform.localPosition = new Vector3(0, 0, 6f);
        pista.transform.localScale = new Vector3((anchoMediaCancha * 2) + 1.2f, (altoMediaCancha * 2) + 1.2f, 1f);
        Material pistaMat = new Material(Shader.Find("Sprites/Default"));
        pistaMat.color = new Color(0.55f, 0.25f, 0.2f);
        pista.GetComponent<MeshRenderer>().material = pistaMat;
        Destroy(pista.GetComponent<Collider>());

        GameObject pasto = GameObject.CreatePrimitive(PrimitiveType.Quad);
        pasto.name = "PastoProcedimental";
        pasto.transform.SetParent(estadioRoot.transform);
        pasto.transform.localPosition = new Vector3(0, 0, 5f); 
        pasto.transform.localScale = new Vector3((anchoMediaCancha * 2) + 0.4f, (altoMediaCancha * 2) + 0.4f, 1f);
        Material pastoMat = new Material(Shader.Find("Sprites/Default"));
        pastoMat.color = colorPasto;
        pasto.GetComponent<MeshRenderer>().material = pastoMat;
        Destroy(pasto.GetComponent<Collider>()); 
        elementosVisuales.Add(pasto);

        int numFranjas = 10;
        float altoFranja = (altoMediaCancha * 2) / numFranjas;
        for (int i = 0; i < numFranjas; i++)
        {
            if (i % 2 == 0)
            {
                GameObject franja = GameObject.CreatePrimitive(PrimitiveType.Quad);
                franja.name = "FranjaPasto";
                franja.transform.SetParent(estadioRoot.transform);
                float posY = -altoMediaCancha + (altoFranja / 2f) + (i * altoFranja);
                franja.transform.localPosition = new Vector3(0, posY, 4.9f);
                franja.transform.localScale = new Vector3((anchoMediaCancha * 2) + 0.4f, altoFranja, 1f);
                Material franjaMat = new Material(Shader.Find("Sprites/Default"));
                franjaMat.color = colorPastoOscuro;
                franja.GetComponent<MeshRenderer>().material = franjaMat;
                Destroy(franja.GetComponent<Collider>());
                elementosVisuales.Add(franja);
            }
        }

        void CrearBanquillo(float posX)
        {
            GameObject banquillo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            banquillo.name = "Banquillo";
            banquillo.transform.SetParent(estadioRoot.transform);
            banquillo.transform.localPosition = new Vector3(posX, 0f, 5.5f);
            banquillo.transform.localScale = new Vector3(0.4f, 1.2f, 1f);
            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(0.2f, 0.2f, 0.25f, 0.8f);
            banquillo.GetComponent<MeshRenderer>().material = mat;
            Destroy(banquillo.GetComponent<Collider>());
            elementosVisuales.Add(banquillo);
        }
        CrearBanquillo(-anchoMediaCancha - 0.4f);
        CrearBanquillo(anchoMediaCancha + 0.4f);

        Vector2[] bordes = {
            new Vector2(-anchoMediaCancha, -altoMediaCancha), new Vector2(anchoMediaCancha, -altoMediaCancha),
            new Vector2(anchoMediaCancha, altoMediaCancha), new Vector2(-anchoMediaCancha, altoMediaCancha),
            new Vector2(-anchoMediaCancha, -altoMediaCancha)
        };
        TrazarLinea("Bordes", bordes);

        Vector2[] medio = { new Vector2(-anchoMediaCancha, 0), new Vector2(anchoMediaCancha, 0) };
        TrazarLinea("LineaMedia", medio);
        TrazarCirculo("CirculoCentral", Vector2.zero, 1.2f, 40);

        DibujarZonas(-1);
        DibujarZonas(1); 
        
        ConstruirFisicasArco();
    }

    private void ConstruirFisicasArco()
    {
        CrearPaloFisico(new Vector2(-0.8f, altoMediaCancha));
        CrearPaloFisico(new Vector2(0.8f, altoMediaCancha));

        GameObject lineaGol = new GameObject("SensorGol");
        lineaGol.transform.SetParent(estadioRoot.transform);
        lineaGol.transform.localPosition = new Vector3(0f, altoMediaCancha + 0.35f, 0f); 
        BoxCollider2D bc = lineaGol.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(1.3f, 0.2f); 
        lineaGol.AddComponent<LineaGolFisica>();
    }

    private void CrearPaloFisico(Vector2 posicion)
    {
        GameObject palo = new GameObject("PaloFisico");
        palo.transform.SetParent(estadioRoot.transform);
        palo.transform.localPosition = new Vector3(posicion.x, posicion.y, 0f);
        CircleCollider2D cc = palo.AddComponent<CircleCollider2D>();
        cc.radius = 0.05f; 
        palo.AddComponent<PosteFisico>();
    }

    private void DibujarZonas(int direccion)
    {
        float dir = (float)direccion;
        float lineaFondo = altoMediaCancha * dir;
        
        Vector2[] area = {
            new Vector2(-1.5f, lineaFondo), new Vector2(-1.5f, lineaFondo - (1.2f * dir)),
            new Vector2(1.5f, lineaFondo - (1.2f * dir)), new Vector2(1.5f, lineaFondo)
        };
        TrazarLinea("Area_" + direccion, area);

        Vector2[] arco = {
            new Vector2(-0.8f, lineaFondo), new Vector2(-0.8f, lineaFondo + (0.4f * dir)),
            new Vector2(0.8f, lineaFondo + (0.4f * dir)), new Vector2(0.8f, lineaFondo)
        };
        TrazarLinea("Arco_" + direccion, arco);
    }

    private void TrazarLinea(string nombre, Vector2[] puntos)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(estadioRoot.transform);
        obj.transform.localPosition = Vector3.zero;

        LineRenderer lr = obj.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.startWidth = grosorLinea;
        lr.endWidth = grosorLinea;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = colorLineas;
        lr.endColor = colorLineas;
        lr.sortingOrder = 5; 
        
        lr.positionCount = puntos.Length;
        for (int i = 0; i < puntos.Length; i++) lr.SetPosition(i, new Vector3(puntos[i].x, puntos[i].y, 1f)); 
        elementosVisuales.Add(obj);
    }

    private void TrazarCirculo(string nombre, Vector2 centro, float radio, int segmentos)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(estadioRoot.transform);
        obj.transform.localPosition = Vector3.zero;

        LineRenderer lr = obj.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.startWidth = grosorLinea;
        lr.endWidth = grosorLinea;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = colorLineas;
        lr.endColor = colorLineas;
        lr.sortingOrder = 5;
        
        lr.positionCount = segmentos + 1;
        float angulo = 20f;
        for (int i = 0; i < (segmentos + 1); i++)
        {
            float x = Mathf.Sin(Mathf.Deg2Rad * angulo) * radio;
            float y = Mathf.Cos(Mathf.Deg2Rad * angulo) * radio;
            lr.SetPosition(i, new Vector3(centro.x + x, centro.y + y, 1f));
            angulo += (360f / segmentos);
        }
        elementosVisuales.Add(obj);
    }

    private void GenerarFormacionPartido()
    {
        int formLocal = Random.Range(0, 3);
        int formRival = Random.Range(0, 3);
        DibujarEquipo(formLocal, fichaLocalPrefab, -1f);
        DibujarEquipo(formRival, fichaRivalPrefab, 1f);
    }

    private void DibujarEquipo(int tipoFormacion, GameObject prefab, float dirY)
    {
        float mitadX = anchoMediaCancha;
        float xBanda = mitadX * 0.85f;    
        float xCentro = mitadX * 0.4f;    

        List<Vector2> posiciones = new List<Vector2>();
        posiciones.Add(new Vector2(0f, (altoMediaCancha - 0.2f) * dirY)); 

        if (tipoFormacion == 0)
        {
            posiciones.Add(new Vector2(-xBanda, altoMediaCancha * 0.6f * dirY)); 
            posiciones.Add(new Vector2(-xCentro, altoMediaCancha * 0.7f * dirY)); 
            posiciones.Add(new Vector2(xCentro, altoMediaCancha * 0.7f * dirY));  
            posiciones.Add(new Vector2(xBanda, altoMediaCancha * 0.6f * dirY));  
            posiciones.Add(new Vector2(-xCentro*1.2f, altoMediaCancha * 0.35f * dirY)); 
            posiciones.Add(new Vector2(0f, altoMediaCancha * 0.45f * dirY));    
            posiciones.Add(new Vector2(xCentro*1.2f, altoMediaCancha * 0.35f * dirY));  
            posiciones.Add(new Vector2(-xBanda*0.9f, altoMediaCancha * 0.1f * dirY)); 
            posiciones.Add(new Vector2(0f, altoMediaCancha * 0.05f * dirY));    
            posiciones.Add(new Vector2(xBanda*0.9f, altoMediaCancha * 0.1f * dirY));  
        }
        else if (tipoFormacion == 1)
        {
            posiciones.Add(new Vector2(-xBanda, altoMediaCancha * 0.65f * dirY)); 
            posiciones.Add(new Vector2(-xCentro, altoMediaCancha * 0.75f * dirY)); 
            posiciones.Add(new Vector2(xCentro, altoMediaCancha * 0.75f * dirY));  
            posiciones.Add(new Vector2(xBanda, altoMediaCancha * 0.65f * dirY));  
            posiciones.Add(new Vector2(-xBanda*0.9f, altoMediaCancha * 0.35f * dirY)); 
            posiciones.Add(new Vector2(-xCentro, altoMediaCancha * 0.4f * dirY)); 
            posiciones.Add(new Vector2(xCentro, altoMediaCancha * 0.4f * dirY));  
            posiciones.Add(new Vector2(xBanda*0.9f, altoMediaCancha * 0.35f * dirY));  
            posiciones.Add(new Vector2(-xCentro*0.8f, altoMediaCancha * 0.1f * dirY)); 
            posiciones.Add(new Vector2(xCentro*0.8f, altoMediaCancha * 0.1f * dirY));  
        }
        else
        {
            posiciones.Add(new Vector2(-xBanda, altoMediaCancha * 0.55f * dirY)); 
            posiciones.Add(new Vector2(-xCentro*1.2f, altoMediaCancha * 0.7f * dirY)); 
            posiciones.Add(new Vector2(0f, altoMediaCancha * 0.75f * dirY));    
            posiciones.Add(new Vector2(xCentro*1.2f, altoMediaCancha * 0.7f * dirY));  
            posiciones.Add(new Vector2(xBanda, altoMediaCancha * 0.55f * dirY));  
            posiciones.Add(new Vector2(-xBanda*0.8f, altoMediaCancha * 0.3f * dirY)); 
            posiciones.Add(new Vector2(-xCentro, altoMediaCancha * 0.35f * dirY)); 
            posiciones.Add(new Vector2(xCentro, altoMediaCancha * 0.35f * dirY));  
            posiciones.Add(new Vector2(xBanda*0.8f, altoMediaCancha * 0.3f * dirY));  
            posiciones.Add(new Vector2(0f, altoMediaCancha * 0.1f * dirY));    
        }
        foreach (Vector2 pos in posiciones) InstanciarFicha(prefab, pos);
    }

    private void InstanciarFicha(GameObject prefab, Vector2 pos)
    {
        if (prefab == null) return;
        GameObject ficha = Instantiate(prefab, Vector3.zero, Quaternion.identity);
        ficha.transform.SetParent(estadioRoot.transform); 
        ficha.transform.localPosition = new Vector3(pos.x, pos.y, -1f); 
        
        SpriteRenderer sr = ficha.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sortingOrder = 15;

        ficha.SetActive(true);
        elementosVisuales.Add(ficha);
    }

    public void MostrarFichas(bool mostrar)
    {
        foreach (var obj in elementosVisuales)
        {
            if (obj != null)
            {
                if (!obj.name.StartsWith("Pasto") && !obj.name.StartsWith("Bordes") && !obj.name.StartsWith("Linea") && !obj.name.StartsWith("Circulo") && !obj.name.StartsWith("Area") && !obj.name.StartsWith("Arco") && !obj.name.StartsWith("Banquillo"))
                {
                    obj.SetActive(mostrar);
                }
            }
        }
    }
}

public class PosteFisico : MonoBehaviour
{
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Pelota")) 
        {
            if (MatchCore.Instancia != null) MatchCore.Instancia.AgitarCamara();
            // CORRECCIÓN: El poste ya no cancela la jugada inmediatamente. Solo funciona como obstáculo para rebotar.
        }
    }
}

public class LineaGolFisica : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Pelota")) EventManager.TriggerOnGolAnotado();
    }
}