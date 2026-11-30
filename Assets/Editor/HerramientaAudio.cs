using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ajusta la importacion de los audios, arma el prefab AudioJuego y la escena de prueba (menu Última Jugada)
public static class HerramientaAudio
{
    private const string Carpeta = "Assets/Audios/";
    private const string RutaPrefab = "Assets/Prefabs/Audio/AudioJuego.prefab";
    private const string RutaEscena = "Assets/Pruebas/PruebaAudio.unity";

    [MenuItem("Última Jugada/Armar audio (prefab + escena de prueba)")]
    public static void Armar()
    {
        Scene activa = SceneManager.GetActiveScene();
        if (activa.isDirty && !EditorUtility.DisplayDialog("Ojo",
                $"Hay cambios sin guardar en {activa.name}, se van a perder. ¿Seguir?", "Seguir", "Cancelar"))
            return;

        // largos: streaming + vorbis. cortos: en memoria + adpcm
        Importar("MusicaPartido.wav", true);
        Importar("AmbienteEstadio.wav", true);
        Importar("HinchadaGol.wav", false);
        Importar("HinchadaLamento.wav", false);
        Importar("Patada.wav", false);
        Importar("Silbato.wav", false);

        GameObject prefab = CrearPrefab();
        if (prefab == null) return;

        if (!AssetDatabase.IsValidFolder("Assets/Pruebas")) AssetDatabase.CreateFolder("Assets", "Pruebas");
        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camaraGO = new GameObject("Main Camera");
        camaraGO.tag = "MainCamera";
        camaraGO.transform.position = new Vector3(0f, 0f, -10f);
        Camera camara = camaraGO.AddComponent<Camera>();
        camara.orthographic = true;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = new Color(0.12f, 0.36f, 0.18f);
        camaraGO.AddComponent<AudioListener>();

        PrefabUtility.InstantiatePrefab(prefab, escena);

        GameObject canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject textoGO = new GameObject("Texto", typeof(RectTransform));
        textoGO.transform.SetParent(canvasGO.transform, false);
        TextMeshProUGUI texto = textoGO.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) texto.font = TMP_Settings.defaultFontAsset;
        texto.fontSize = 28;
        texto.alignment = TextAlignmentOptions.Center;
        texto.raycastTarget = false;
        RectTransform rt = texto.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1200f, 400f);

        new GameObject("ControladorPruebaAudio").AddComponent<PruebaAudioController>().texto = texto;

        EditorSceneManager.SaveScene(escena, RutaEscena);
        EditorUtility.DisplayDialog("Listo", "Dale Play en PruebaAudio.", "OK");
    }

    private static GameObject CrearPrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Audio")) AssetDatabase.CreateFolder("Assets/Prefabs", "Audio");

        Scene temporal = EditorSceneManager.NewPreviewScene();
        GameObject raiz = new GameObject("AudioJuego");
        SceneManager.MoveGameObjectToScene(raiz, temporal);

        AudioJuego audio = raiz.AddComponent<AudioJuego>();
        audio.fuenteMusica = raiz.AddComponent<AudioSource>();
        audio.fuenteAmbiente = raiz.AddComponent<AudioSource>();
        audio.fuenteEfectos = raiz.AddComponent<AudioSource>();
        foreach (AudioSource f in raiz.GetComponents<AudioSource>()) f.playOnAwake = false;
        audio.fuenteMusica.loop = true;
        audio.fuenteAmbiente.loop = true;

        audio.musica = Clip("MusicaPartido.wav");
        audio.ambiente = Clip("AmbienteEstadio.wav");
        audio.hinchadaGol = Clip("HinchadaGol.wav");
        audio.hinchadaLamento = Clip("HinchadaLamento.wav");
        audio.patada = Clip("Patada.wav");
        audio.silbato = Clip("Silbato.wav");

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
        EditorSceneManager.ClosePreviewScene(temporal);
        return prefab;
    }

    private static AudioClip Clip(string archivo)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Carpeta + archivo);
        if (clip == null) Debug.LogWarning("Falta " + Carpeta + archivo);
        return clip;
    }

    private static void Importar(string archivo, bool largo)
    {
        AudioImporter imp = AssetImporter.GetAtPath(Carpeta + archivo) as AudioImporter;
        if (imp == null) return;
        AudioImporterSampleSettings s = imp.defaultSampleSettings;
        s.loadType = largo ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = largo ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        s.quality = 0.6f;
        imp.defaultSampleSettings = s;
        imp.forceToMono = true;
        imp.loadInBackground = largo;
        imp.SaveAndReimport();
    }
}
