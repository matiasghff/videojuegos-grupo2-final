using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Menú: Última Jugada > Crear escena de prueba IA
// Crea Assets/Pruebas/PruebaIA.unity desde cero con la pelota, la cámara y el controlador
// de prueba, usando los prefabs reales del proyecto. NO abre ni guarda SampleScene.
public static class CrearEscenaPruebaIA
{
    private const string Carpeta = "Assets/Pruebas";
    private const string RutaEscena = Carpeta + "/PruebaIA.unity";

    [MenuItem("Última Jugada/Crear escena de prueba IA")]
    public static void Crear()
    {
        Scene activa = SceneManager.GetActiveScene();
        if (activa.isDirty &&
            !EditorUtility.DisplayDialog("Cambios sin guardar",
                $"La escena '{activa.name}' tiene cambios sin guardar. Se van a DESCARTAR (no se guarda nada).\n\n¿Continuar?",
                "Descartar y continuar", "Cancelar"))
        {
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(RutaEscena) != null &&
            !EditorUtility.DisplayDialog("La escena ya existe", "¿Reemplazar " + RutaEscena + "?", "Reemplazar", "Cancelar"))
        {
            return;
        }

        GameObject pelotaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pelota.prefab");
        GameObject defensorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Defensor.prefab");
        GameObject companeroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Companero.prefab");
        if (pelotaPrefab == null || defensorPrefab == null || companeroPrefab == null)
        {
            EditorUtility.DisplayDialog("Faltan prefabs",
                "No encontré Pelota.prefab, Defensor.prefab o Companero.prefab en Assets/Prefabs.", "OK");
            return;
        }

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Cámara ortográfica centrada en la cancha (mismo tamaño que la vista general)
        GameObject camaraGO = new GameObject("Main Camera");
        camaraGO.tag = "MainCamera";
        camaraGO.transform.position = new Vector3(0f, 0f, -10f);
        Camera camara = camaraGO.AddComponent<Camera>();
        camara.orthographic = true;
        camara.orthographicSize = 5.4f;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = new Color(0.12f, 0.36f, 0.18f);
        camaraGO.AddComponent<AudioListener>();

        // Luz global 2D (URP 2D: sin luz los sprites se ven negros)
        GameObject luzGO = new GameObject("Global Light 2D");
        Light2D luz = luzGO.AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Global;
        luz.intensity = 1f;

        // Pelota con los mismos valores que en SampleScene
        GameObject pelota = (GameObject)PrefabUtility.InstantiatePrefab(pelotaPrefab, escena);
        pelota.name = "Pelota";
        pelota.tag = "Pelota";
        pelota.transform.position = new Vector3(0f, -3f, 0f);
        pelota.transform.localScale = Vector3.one * 0.3f;
        Rigidbody2D rb = pelota.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.linearDamping = 1.5f;
        }
        BallInput input = pelota.AddComponent<BallInput>();
        input.potenciaMultiplicador = 6f;
        input.fuerzaMaxima = 12f;
        input.velocidadDribbling = 3f;
        pelota.AddComponent<BallPhysics>();

        // Controlador de escenarios
        GameObject controladorGO = new GameObject("PruebaIA");
        PruebaIAController controlador = controladorGO.AddComponent<PruebaIAController>();
        controlador.pelota = input;
        controlador.defensorPrefab = defensorPrefab;
        controlador.companeroPrefab = companeroPrefab;
        controlador.materialLinea = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MaterialLinea.mat");

        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets", "Pruebas");
        EditorSceneManager.SaveScene(escena, RutaEscena);
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Escena de prueba creada",
            "Se creó " + RutaEscena + ".\n\nPresiona Play y usa las teclas 1-4 para cambiar de escenario, R para repetir y N para una nueva semilla.",
            "OK");
    }
}
