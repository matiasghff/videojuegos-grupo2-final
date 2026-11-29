using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// arma el prefab Prefabs/UI/IndicadorTiro (menu Última Jugada)
public static class HerramientaIndicador
{
    public const string RutaPrefab = "Assets/Prefabs/UI/IndicadorTiro.prefab";

    [MenuItem("Última Jugada/Crear indicador de tiro")]
    public static void CrearDesdeMenu()
    {
        if (Crear() != null) EditorUtility.DisplayDialog("Listo", "Prefab en " + RutaPrefab + ". Ponlo como hijo de la Pelota.", "OK");
    }

    // devuelve el prefab (lo crea si no existe)
    public static GameObject Obtener()
    {
        GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab);
        return existente != null ? existente : Crear();
    }

    public static GameObject Crear()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MaterialLinea.mat");
        if (material == null)
        {
            EditorUtility.DisplayDialog("Falta material", "No encontré Assets/Materials/MaterialLinea.mat", "OK");
            return null;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");

        // se arma en una escena aparte para no ensuciar la escena abierta
        Scene temporal = EditorSceneManager.NewPreviewScene();
        GameObject raiz = new GameObject("IndicadorTiro");
        SceneManager.MoveGameObjectToScene(raiz, temporal);
        IndicadorTiro indicador = raiz.AddComponent<IndicadorTiro>();
        indicador.colorPorFuerza = IndicadorTiro.GradienteBase();
        indicador.guia = CrearLinea(raiz.transform, "Guia", material, 4, false);
        indicador.anillo = CrearLinea(raiz.transform, "Anillo", material, 6, false);
        indicador.cuerpo = CrearLinea(raiz.transform, "Cuerpo", material, 7, true);
        indicador.punta = CrearLinea(raiz.transform, "Punta", material, 8, false);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
        EditorSceneManager.ClosePreviewScene(temporal);
        return prefab;
    }

    private static LineRenderer CrearLinea(Transform padre, string nombre, Material material, int orden, bool bordesRedondos)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.sharedMaterial = material;
        lr.sortingOrder = orden;
        lr.numCapVertices = bordesRedondos ? 6 : 0;
        lr.numCornerVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.enabled = false;
        return lr;
    }
}
