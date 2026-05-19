using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBar : MonoBehaviour
{
    public float barHeightOffset = 2.5f;
    public float hideDelay       = 2.5f;

    private EnemyHealth   enemyHealth;
    private RectTransform fillRect;
    private Image         fillImg;
    private Color         typeColor  = new Color(0.85f, 0.12f, 0.1f);
    private Transform     barRoot;
    private float         hideTimer;
    private float         flashTimer;
    private int           lastHealth;

    void Awake()
    {
        enemyHealth = GetComponent<EnemyHealth>();
        BuildBar();
    }

    void Start()
    {
        if (barRoot == null) return;
        if (enemyHealth != null) lastHealth = enemyHealth.currentHealth;
        barRoot.gameObject.SetActive(false);
        AdjustForScale();
        AddTypeLabel();
        ApplyTypeColor();
    }

    void ApplyTypeColor()
    {
        fillImg = fillRect?.GetComponent<Image>();
        if (fillImg == null) return;

        if (GetComponent<RangedEnemyAI>() != null)
            typeColor = new Color(0.55f, 0.05f, 0.9f);
        else if (GetComponent<BomberAI>() != null)
            typeColor = new Color(1f, 0.45f, 0.05f);
        else if (name.Contains("Boss"))
            typeColor = new Color(1f, 0.42f, 0f);
        else if (name.Contains("Heavy"))
            typeColor = new Color(0.35f, 0.4f, 0.5f);
        else if (name.Contains("Berserker"))
            typeColor = new Color(0.85f, 0.15f, 0.02f);

        fillImg.color = typeColor;
    }

    void AddTypeLabel()
    {
        string label; Color col;
        if (GetComponent<RangedEnemyAI>() != null)
        { label = "RANGED";    col = new Color(1f, 0.35f, 0.2f); }
        else if (GetComponent<BomberAI>() != null)
        { label = "BOMBER";    col = new Color(1f, 0.65f, 0.1f); }
        else if (name.Contains("Boss"))
        { label = "BOSS";      col = new Color(1f, 0.2f, 0.05f); }
        else if (name.Contains("Heavy"))
        { label = "HEAVY";     col = new Color(0.6f, 0.6f, 0.7f); }
        else if (name.Contains("Berserker"))
        { label = "BERSERKER"; col = new Color(1f, 0.4f, 0.1f); }
        else return;

        int wave = EnemySpawner.Instance?.CurrentWave ?? 0;
        if (wave > 1 && !name.Contains("Boss")) label += $" Lv{wave}";
        else if (wave > 1 && name.Contains("Boss")) label += $" Wave{wave}";

        var go  = new GameObject("TypeLabel");
        go.transform.SetParent(barRoot, false);
        var txt = go.AddComponent<Text>();
        txt.text      = label;
        txt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize  = 14;
        txt.fontStyle = FontStyle.Bold;
        txt.color     = col;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0f, 1f);
        rt.anchorMax        = new Vector2(1f, 1f);
        rt.pivot            = new Vector2(0.5f, 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta        = new Vector2(0f, 20f);
    }

    void AdjustForScale()
    {
        float s = transform.lossyScale.x;
        if (s <= 0f) return;
        var rt = (RectTransform)barRoot;
        rt.localScale    = Vector3.one * (0.012f / s);
        rt.localPosition = new Vector3(0f, barHeightOffset / s, 0f);
    }

    void BuildBar()
    {
        var canvasGO = new GameObject("EnemyHP_Canvas");
        canvasGO.transform.SetParent(transform, false);

        var canvas         = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.WorldSpace;
        canvas.sortingOrder = 10;

        barRoot               = canvasGO.transform;
        barRoot.localPosition = new Vector3(0f, barHeightOffset, 0f);
        barRoot.localScale    = Vector3.one * 0.012f;

        var rect       = (RectTransform)barRoot;
        rect.sizeDelta = new Vector2(150f, 18f);

        // Background
        var bgGO  = new GameObject("BG");
        bgGO.transform.SetParent(canvasGO.transform, false);
        var bgImg         = bgGO.AddComponent<Image>();
        bgImg.color        = new Color(0.07f, 0.07f, 0.07f, 0.85f);
        bgImg.raycastTarget = false;
        FullStretch(bgGO.GetComponent<RectTransform>());

        // Fill — anchorMax.x로 너비를 직접 제어 (Image.Type.Filled 미사용)
        var fillGO  = new GameObject("Fill");
        fillGO.transform.SetParent(canvasGO.transform, false);
        var fillImg         = fillGO.AddComponent<Image>();
        fillImg.color        = new Color(0.85f, 0.12f, 0.1f);
        fillImg.raycastTarget = false;
        fillRect            = fillGO.GetComponent<RectTransform>();
        fillRect.anchorMin  = Vector2.zero;
        fillRect.anchorMax  = Vector2.one;
        fillRect.offsetMin  = Vector2.zero;
        fillRect.offsetMax  = Vector2.zero;
    }

    void Update()
    {
        if (barRoot == null || enemyHealth == null || fillRect == null) return;

        int   current = enemyHealth.currentHealth;
        float ratio   = (float)current / Mathf.Max(1, enemyHealth.maxHealth);

        // anchorMax.x를 비율로 설정 → 왼쪽에서 오른쪽으로 줄어드는 HP 바
        var anchorMax = fillRect.anchorMax;
        anchorMax.x   = ratio;
        fillRect.anchorMax = anchorMax;

        if (current < lastHealth)
        {
            barRoot.gameObject.SetActive(true);
            hideTimer  = hideDelay;
            flashTimer = 0.14f;
        }
        lastHealth = current;

        if (fillImg != null)
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                fillImg.color = flashTimer > 0.07f ? Color.white : typeColor;
            }
        }

        // 항상 카메라를 향해 회전 (빌보드)
        if (Camera.main != null)
            barRoot.rotation = Camera.main.transform.rotation;

        if (barRoot.gameObject.activeSelf)
        {
            hideTimer -= Time.deltaTime;
            if (hideTimer <= 0f)
                barRoot.gameObject.SetActive(false);
        }
    }

    static void FullStretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
