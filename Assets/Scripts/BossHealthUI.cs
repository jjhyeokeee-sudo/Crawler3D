using UnityEngine;
using UnityEngine.UI;

public class BossHealthUI : MonoBehaviour
{
    private EnemyHealth   bossHealth;
    private GameObject    canvasGO;
    private RectTransform fillRect;
    private Image         fillImg;
    private Text          hpText;
    private Text          phase2Label;
    private bool          wasPhase2;

    void Start()
    {
        bossHealth = GetComponent<EnemyHealth>();
        BuildUI();
    }

    void BuildUI()
    {
        canvasGO = new GameObject("BossBar_Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 170;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        // Boss name label
        var labelGO = new GameObject("BossLabel");
        labelGO.transform.SetParent(canvasGO.transform, false);
        var labelTxt = labelGO.AddComponent<Text>();
        labelTxt.text      = "⚔  BOSS";
        labelTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelTxt.fontSize  = 28;
        labelTxt.fontStyle = FontStyle.Bold;
        labelTxt.color     = new Color(1f, 0.3f, 0.1f);
        labelTxt.alignment = TextAnchor.MiddleCenter;
        var lr = labelGO.GetComponent<RectTransform>();
        lr.anchorMin        = new Vector2(0.5f, 1f);
        lr.anchorMax        = new Vector2(0.5f, 1f);
        lr.pivot            = new Vector2(0.5f, 1f);
        lr.anchoredPosition = new Vector2(0f, -24f);
        lr.sizeDelta        = new Vector2(500f, 36f);

        // Bar background
        var barBgGO = new GameObject("BarBG");
        barBgGO.transform.SetParent(canvasGO.transform, false);
        var barBgImg = barBgGO.AddComponent<Image>();
        barBgImg.color = new Color(0.1f, 0.05f, 0.05f, 0.9f);
        var bgRect = barBgGO.GetComponent<RectTransform>();
        bgRect.anchorMin        = new Vector2(0.5f, 1f);
        bgRect.anchorMax        = new Vector2(0.5f, 1f);
        bgRect.pivot            = new Vector2(0.5f, 1f);
        bgRect.anchoredPosition = new Vector2(0f, -62f);
        bgRect.sizeDelta        = new Vector2(500f, 28f);

        // Fill
        var fillGO = new GameObject("Fill");
        fillGO.transform.SetParent(barBgGO.transform, false);
        fillImg       = fillGO.AddComponent<Image>();
        fillImg.color = new Color(0.85f, 0.15f, 0.05f);
        fillRect = fillGO.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);

        // Phase 2 midpoint marker (thin line at 50%)
        var midGO  = new GameObject("MidLine");
        midGO.transform.SetParent(barBgGO.transform, false);
        var midImg = midGO.AddComponent<Image>();
        midImg.color = new Color(1f, 1f, 1f, 0.3f);
        var midRect = midGO.GetComponent<RectTransform>();
        midRect.anchorMin = new Vector2(0.5f, 0f);
        midRect.anchorMax = new Vector2(0.5f, 1f);
        midRect.pivot     = new Vector2(0.5f, 0.5f);
        midRect.anchoredPosition = Vector2.zero;
        midRect.sizeDelta = new Vector2(2f, 0f);

        // HP text overlay
        var txtGO = new GameObject("HPText");
        txtGO.transform.SetParent(barBgGO.transform, false);
        hpText = txtGO.AddComponent<Text>();
        hpText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hpText.fontSize  = 16;
        hpText.fontStyle = FontStyle.Bold;
        hpText.color     = Color.white;
        hpText.alignment = TextAnchor.MiddleCenter;
        var tr = txtGO.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        // Phase 2 label (hidden until phase 2)
        var p2GO  = new GameObject("Phase2Label");
        p2GO.transform.SetParent(canvasGO.transform, false);
        phase2Label = p2GO.AddComponent<Text>();
        phase2Label.text      = "";
        phase2Label.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        phase2Label.fontSize  = 22;
        phase2Label.fontStyle = FontStyle.Bold;
        phase2Label.color     = new Color(1f, 0.5f, 0.05f);
        phase2Label.alignment = TextAnchor.MiddleCenter;
        var p2r = p2GO.GetComponent<RectTransform>();
        p2r.anchorMin        = new Vector2(0.5f, 1f);
        p2r.anchorMax        = new Vector2(0.5f, 1f);
        p2r.pivot            = new Vector2(0.5f, 1f);
        p2r.anchoredPosition = new Vector2(0f, -97f);
        p2r.sizeDelta        = new Vector2(500f, 28f);
    }

    void Update()
    {
        if (bossHealth == null || fillRect == null) { Destroy(canvasGO); Destroy(this); return; }

        if (bossHealth.currentHealth <= 0)
        {
            Destroy(canvasGO);
            Destroy(this);
            return;
        }

        float ratio = (float)bossHealth.currentHealth / Mathf.Max(1, bossHealth.maxHealth);
        var anchor  = fillRect.anchorMax;
        anchor.x    = Mathf.Lerp(anchor.x, ratio, Time.deltaTime * 10f);
        fillRect.anchorMax = anchor;

        if (hpText != null)
            hpText.text = $"{bossHealth.currentHealth} / {bossHealth.maxHealth}";

        if (!wasPhase2 && ratio <= 0.5f)
        {
            wasPhase2 = true;
            if (fillImg    != null) fillImg.color   = new Color(1f, 0.38f, 0.04f);
            if (phase2Label != null) phase2Label.text = "⚡  PHASE  2  —  ENRAGED";
        }

        // Low HP rapid flash when below 25%
        if (ratio <= 0.25f && fillImg != null)
        {
            float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
            fillImg.color = Color.Lerp(new Color(0.7f, 0f, 0f), new Color(1f, 0.4f, 0.05f), flash);
        }
    }

    void OnDestroy()
    {
        if (canvasGO != null) Destroy(canvasGO);
    }
}
