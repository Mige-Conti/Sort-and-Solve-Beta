using TMPro;
using UnityEditor;
using UnityEngine;

public static class BalizaPrefabBuilder
{
    private const string PrefabsFolder = "Assets/Prefabs";
    private const string PrefabPath = PrefabsFolder + "/BalizaPista.prefab";

    [MenuItem("Tools/Sort & Solve/Crear Prefab Baliza")]
    public static void CrearPrefabBaliza()
    {
        AsegurarCarpeta(PrefabsFolder);

        GameObject raiz = new GameObject("BalizaPista");

        try
        {
            // 1. Componentes de la raíz (BalizaPista)
            SpriteRenderer spriteRenderer = raiz.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingOrder = 2;

            CircleCollider2D collider = raiz.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.85f;

            BalizaPista baliza = raiz.AddComponent<BalizaPista>();

            // 2. Hijo Indicador_E (World Space TextMeshPro + FlotarIndicador)
            GameObject indicador = new GameObject("Indicador_E");

            TextMeshPro textoTMP = indicador.AddComponent<TextMeshPro>();
            indicador.transform.SetParent(raiz.transform, false);
            indicador.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            RectTransform rectTransform = indicador.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.sizeDelta = new Vector2(2f, 1f);
            }

            textoTMP.text = "[E]";
            textoTMP.fontSize = 4f;
            textoTMP.alignment = TextAlignmentOptions.Center;
            textoTMP.fontStyle = FontStyles.Bold;

            if (ColorUtility.TryParseHtmlString("#5BC0BE", out Color colorCian))
            {
                textoTMP.color = colorCian;
            }
            else
            {
                textoTMP.color = new Color(91f / 255f, 192f / 255f, 190f / 255f, 1f);
            }

            MeshRenderer meshRenderer = indicador.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                meshRenderer.sortingOrder = 15;
            }

            FlotarIndicador flotar = indicador.AddComponent<FlotarIndicador>();
            flotar.amplitud = 0.08f;
            flotar.velocidad = 3f;

            // 3. Vincular indicadorVisual y desactivarlo por defecto
            baliza.indicadorVisual = indicador;
            indicador.SetActive(false);

            // 4. Guardar como prefab
            GameObject prefabGuardado = PrefabUtility.SaveAsPrefabAsset(raiz, PrefabPath, out bool exito);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (exito && prefabGuardado != null)
            {
                EditorGUIUtility.PingObject(prefabGuardado);
                Debug.Log($"[BalizaPrefabBuilder] Prefab creado y guardado correctamente en '{PrefabPath}'.");
            }
            else
            {
                Debug.LogError($"[BalizaPrefabBuilder] No se pudo guardar el prefab en '{PrefabPath}'.");
            }
        }
        finally
        {
            Object.DestroyImmediate(raiz);
        }
    }

    private static void AsegurarCarpeta(string rutaCarpeta)
    {
        if (AssetDatabase.IsValidFolder(rutaCarpeta)) return;

        string[] partes = rutaCarpeta.Split('/');
        string rutaActual = partes[0];

        for (int i = 1; i < partes.Length; i++)
        {
            string siguienteRuta = $"{rutaActual}/{partes[i]}";
            if (!AssetDatabase.IsValidFolder(siguienteRuta))
            {
                AssetDatabase.CreateFolder(rutaActual, partes[i]);
            }
            rutaActual = siguienteRuta;
        }
    }
}
