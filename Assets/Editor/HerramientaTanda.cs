using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// arma el prefab de la tanda y la escena de prueba (menu Última Jugada)
public static class HerramientaTanda
{
    private const string RutaPrefab = "Assets/Prefabs/Tanda/TandaPenales.prefab";
    private const string RutaEscena = "Assets/Pruebas/PruebaTanda.unity";

    [MenuItem("Última Jugada/Crear tanda de penales (prefab + escena de prueba)")]
    public static void Crear()
    {
        Scene activa = SceneManager.GetActiveScene();
        if (activa.isDirty &&
            !EditorUtility.DisplayDialog("Ojo",
                $"Hay cambios sin guardar en {activa.name}, se van a perder. ¿Seguir?",
                "Seguir", "Cancelar"))
        {
            return;
        }

        GameObject pelotaPrefab = Cargar<GameObject>("Assets/Prefabs/Pelota.prefab");
        GameObject penalPrefab = Cargar<GameObject>("Assets/Prefabs/Jugadas/Jugada_Penal.prefab");
        GameObject arcoPrefab = Cargar<GameObject>("Assets/Prefabs/Jugadas/Arco.prefab");
        GameObject selectorPrefab = Cargar<GameObject>("Assets/Prefabs/UI/SelectorGolpeo.prefab");
        if (pelotaPrefab == null || penalPrefab == null || arcoPrefab == null || selectorPrefab == null) return;

        JugadaPreparada penal = penalPrefab.GetComponent<JugadaPreparada>();
        if (penal == null)
        {
            EditorUtility.DisplayDialog("Falta componente", "Jugada_Penal no tiene JugadaPreparada.", "OK");
            return;
        }

        CrearCarpeta("Assets/Prefabs", "Tanda");
        CrearCarpeta("Assets", "Pruebas");

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // cámara y luz
        GameObject camaraGO = new GameObject("Main Camera");
        camaraGO.tag = "MainCamera";
        camaraGO.transform.position = new Vector3(0f, 2.3f, -10f); // centrada en el area
        Camera camara = camaraGO.AddComponent<Camera>();
        camara.orthographic = true;
        camara.orthographicSize = 3.4f;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = new Color(0.12f, 0.36f, 0.18f);
        camaraGO.AddComponent<AudioListener>();

        Light2D luz = new GameObject("Global Light 2D").AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Global;

        // pelota
        GameObject pelota = (GameObject)PrefabUtility.InstantiatePrefab(pelotaPrefab, escena);
        pelota.name = "Pelota";
        pelota.tag = "Pelota";
        pelota.transform.position = new Vector3(0f, 3.3f, 0f);
        pelota.transform.localScale = Vector3.one * 0.3f;
        Rigidbody2D rb = pelota.GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearDamping = 1.5f;
        BallInput input = pelota.AddComponent<BallInput>();
        input.potenciaMultiplicador = 6f;
        input.fuerzaMaxima = 12f;
        input.velocidadDribbling = 3f;
        BallPhysics fisica = pelota.AddComponent<BallPhysics>();

        GameObject indicadorPrefab = HerramientaIndicador.Crear(); // lo rehace con los valores actuales
        if (indicadorPrefab != null) PrefabUtility.InstantiatePrefab(indicadorPrefab, pelota.transform);

        // arco y ancla
        PrefabUtility.InstantiatePrefab(arcoPrefab, escena);
        GameObject ancla = new GameObject("AnclaPenal");
        ancla.transform.position = Vector3.zero;

        // ui de la escena: canvas, selector de golpeo, texto de prueba
        Canvas canvas = CrearCanvas("Canvas", 0);
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        GameObject selector = (GameObject)PrefabUtility.InstantiatePrefab(selectorPrefab, canvas.transform);
        RectTransform rtSelector = selector.GetComponent<RectTransform>();
        rtSelector.anchorMin = rtSelector.anchorMax = new Vector2(0.5f, 0.5f);
        rtSelector.anchoredPosition = new Vector2(500f, 0f);
        ImpactSelectorWidget widget = selector.GetComponent<ImpactSelectorWidget>();
        widget.ballInputRef = input;
        widget.ballPhysicsRef = fisica;
        input.widgetImpactoPanel = selector;
        selector.SetActive(false);

        TextMeshProUGUI textoInfo = CrearTexto(canvas.transform, "TextoPrueba", 22, TextAlignmentOptions.TopLeft);
        Anclar(textoInfo.rectTransform, new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(620f, 300f));

        // prefab de la tanda
        GameObject raiz = new GameObject("TandaPenales");
        TandaPenalesJugable tanda = raiz.AddComponent<TandaPenalesJugable>();
        tanda.prefabPenal = penal;

        Canvas canvasTanda = CrearCanvas("CanvasTanda", 20);
        canvasTanda.transform.SetParent(raiz.transform, false);

        GameObject panel = new GameObject("PanelTanda", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasTanda.transform, false);
        Image fondo = panel.GetComponent<Image>();
        fondo.color = new Color(0f, 0f, 0f, 0.75f);
        fondo.raycastTarget = false; // si no tapa los clicks del selector
        Anclar((RectTransform)panel.transform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(900f, 230f)); // abajo, para no tapar el arco

        TextMeshProUGUI marcador = CrearTexto(panel.transform, "TextoMarcador", 40, TextAlignmentOptions.Center);
        Anclar(marcador.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -15f), new Vector2(860f, 110f));
        TextMeshProUGUI estado = CrearTexto(panel.transform, "TextoEstado", 30, TextAlignmentOptions.Center);
        Anclar(estado.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(860f, 90f));

        tanda.panelTanda = panel;
        tanda.textoMarcador = marcador;
        tanda.textoEstado = estado;

        PrefabUtility.SaveAsPrefabAssetAndConnect(raiz, RutaPrefab, InteractionMode.AutomatedAction);
        TandaPenalesJugable tandaEscena = tanda;
        tandaEscena.pelota = input;
        tandaEscena.ancla = ancla.transform;
        EditorUtility.SetDirty(tandaEscena);

        // controlador de prueba
        PruebaTandaController prueba = new GameObject("ControladorPruebaTanda").AddComponent<PruebaTandaController>();
        prueba.tanda = tandaEscena;
        prueba.textoInfo = textoInfo;

        pelota.SetActive(false);

        EditorSceneManager.SaveScene(escena, RutaEscena);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Tanda creada",
            "Listo. Dale Play y T.", "OK");
    }

    private static T Cargar<T>(string ruta) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(ruta);
        if (asset == null) EditorUtility.DisplayDialog("Falta un asset", "No encontré " + ruta, "OK");
        return asset;
    }

    private static void CrearCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre)) AssetDatabase.CreateFolder(padre, nombre);
    }

    private static Canvas CrearCanvas(string nombre, int orden)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = orden;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        return canvas;
    }

    private static TextMeshProUGUI CrearTexto(Transform padre, string nombre, float tamano, TextAlignmentOptions alineacion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        TextMeshProUGUI texto = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) texto.font = TMP_Settings.defaultFontAsset;
        texto.fontSize = tamano;
        texto.alignment = alineacion;
        texto.color = Color.white;
        texto.raycastTarget = false;
        texto.richText = true;
        return texto;
    }

    private static void Anclar(RectTransform rt, Vector2 anclaje, Vector2 posicion, Vector2 tamano)
    {
        rt.anchorMin = rt.anchorMax = anclaje;
        rt.pivot = anclaje;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamano;
    }
}
