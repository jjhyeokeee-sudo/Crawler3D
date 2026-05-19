using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinimapUI : MonoBehaviour
{
    const float MapSize    = 130f;
    const float WorldRange = 22f;

    private Transform         playerTr;
    private RectTransform     mapPanel;
    private List<Image>       enemyDotPool = new();
    private List<Image>       itemDotPool  = new();

    void Awake()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) playerTr = p.transform;
        BuildMinimap();
    }

    void BuildMinimap()
    {
        var canvasGO = new GameObject("Minimap_Canvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        // Root panel — bottom-right
        var rootGO = new GameObject("MapRoot");
        rootGO.transform.SetParent(canvasGO.transform, false);
        var rootRect = rootGO.AddComponent<RectTransform>();
        rootRect.anchorMin        = new Vector2(1f, 0f);
        rootRect.anchorMax        = new Vector2(1f, 0f);
        rootRect.pivot            = new Vector2(1f, 0f);
        rootRect.anchoredPosition = new Vector2(-16f, 16f);
        rootRect.sizeDelta        = new Vector2(MapSize, MapSize);

        // Circular background (mask)
        var maskGO  = new GameObject("Mask");
        maskGO.transform.SetParent(rootGO.transform, false);
        var maskImg = maskGO.AddComponent<Image>();
        maskImg.color = new Color(0f, 0f, 0f, 0.6f);
        maskImg.raycastTarget = false;
        var maskRect = maskGO.GetComponent<RectTransform>();
        maskRect.anchorMin = Vector2.zero;
        maskRect.anchorMax = Vector2.one;
        maskRect.offsetMin = Vector2.zero;
        maskRect.offsetMax = Vector2.zero;
        maskGO.AddComponent<Mask>().showMaskGraphic = true;

        // Range circle outline
        var borderGO = new GameObject("Border");
        borderGO.transform.SetParent(rootGO.transform, false);
        var borderImg = borderGO.AddComponent<Image>();
        borderImg.color = new Color(0.4f, 0.4f, 0.5f, 0.5f);
        borderImg.raycastTarget = false;
        var bRect = borderGO.GetComponent<RectTransform>();
        bRect.anchorMin = Vector2.zero;
        bRect.anchorMax = Vector2.one;
        bRect.offsetMin = Vector2.zero;
        bRect.offsetMax = Vector2.zero;

        // Player dot (green, always at center)
        var pdGO  = new GameObject("PlayerDot");
        pdGO.transform.SetParent(rootGO.transform, false);
        var pdImg = pdGO.AddComponent<Image>();
        pdImg.color = new Color(0.2f, 1f, 0.3f);
        pdImg.raycastTarget = false;
        var pdRect = pdGO.GetComponent<RectTransform>();
        pdRect.anchorMin        = new Vector2(0.5f, 0.5f);
        pdRect.anchorMax        = new Vector2(0.5f, 0.5f);
        pdRect.pivot            = new Vector2(0.5f, 0.5f);
        pdRect.anchoredPosition = Vector2.zero;
        pdRect.sizeDelta        = new Vector2(10f, 10f);

        // Label
        var lblGO  = new GameObject("Label");
        lblGO.transform.SetParent(rootGO.transform, false);
        var lbl = lblGO.AddComponent<Text>();
        lbl.text      = "MAP";
        lbl.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        lbl.fontSize  = 11;
        lbl.color     = new Color(0.6f, 0.6f, 0.6f, 0.8f);
        lbl.alignment = TextAnchor.UpperLeft;
        lbl.raycastTarget = false;
        var lRect = lblGO.GetComponent<RectTransform>();
        lRect.anchorMin        = new Vector2(0f, 1f);
        lRect.anchorMax        = new Vector2(0f, 1f);
        lRect.pivot            = new Vector2(0f, 1f);
        lRect.anchoredPosition = new Vector2(4f, -2f);
        lRect.sizeDelta        = new Vector2(50f, 16f);

        mapPanel = rootRect;
    }

    void Update()
    {
        if (playerTr == null || mapPanel == null) return;
        UpdateDots();
    }

    void UpdateDots()
    {
        var spawner = EnemySpawner.Instance;
        var enemies = spawner != null ? spawner.AliveEnemies : null;
        int eCount  = enemies?.Count ?? 0;

        // Grow pool if needed
        while (enemyDotPool.Count < eCount) AddDot(enemyDotPool, new Color(1f, 0.2f, 0.1f), 8f);

        for (int i = 0; i < eCount; i++)
        {
            var go  = enemies[i];
            var dot = enemyDotPool[i];
            if (go == null) { dot.gameObject.SetActive(false); continue; }
            dot.gameObject.SetActive(true);
            dot.rectTransform.anchoredPosition = WorldToMap(go.transform.position);

            // Color and size by enemy type
            if (go.name == "BossEnemy")
            {
                dot.color = new Color(1f, 0.05f, 0.05f);
                dot.rectTransform.sizeDelta = new Vector2(13f, 13f);
            }
            else if (go.name == "HeavyEnemy" || go.name == "BossMinion")
            {
                dot.color = new Color(0.5f, 0.5f, 0.55f);
                dot.rectTransform.sizeDelta = new Vector2(9f, 9f);
            }
            else if (go.name == "RangedEnemy")
            {
                dot.color = new Color(0.75f, 0.2f, 1f);
                dot.rectTransform.sizeDelta = new Vector2(7f, 7f);
            }
            else if (go.name == "BomberEnemy")
            {
                dot.color = new Color(1f, 0.75f, 0.1f);
                dot.rectTransform.sizeDelta = new Vector2(8f, 8f);
            }
            else
            {
                dot.color = new Color(1f, 0.3f, 0.1f);
                dot.rectTransform.sizeDelta = new Vector2(7f, 7f);
            }
        }
        for (int i = eCount; i < enemyDotPool.Count; i++)
            enemyDotPool[i].gameObject.SetActive(false);

        // Items
        var items  = ItemPickup.All;
        int iCount = items.Count;
        while (itemDotPool.Count < iCount) AddDot(itemDotPool, new Color(0.2f, 0.9f, 0.4f), 7f);
        for (int i = 0; i < iCount; i++)
        {
            itemDotPool[i].gameObject.SetActive(true);
            itemDotPool[i].rectTransform.anchoredPosition = WorldToMap(items[i].transform.position);
        }
        for (int i = iCount; i < itemDotPool.Count; i++)
            itemDotPool[i].gameObject.SetActive(false);
    }

    void AddDot(List<Image> pool, Color color, float size)
    {
        var go = new GameObject("Dot");
        go.transform.SetParent(mapPanel, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        pool.Add(img);
    }

    Vector2 WorldToMap(Vector3 worldPos)
    {
        Vector3 delta = worldPos - playerTr.position;
        float half = MapSize * 0.5f;
        float x = Mathf.Clamp(delta.x / WorldRange * half, -half, half);
        float z = Mathf.Clamp(delta.z / WorldRange * half, -half, half);
        return new Vector2(x, z);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindObjectOfType<MinimapUI>() != null) return;
        new GameObject("MinimapUI").AddComponent<MinimapUI>();
    }
}
