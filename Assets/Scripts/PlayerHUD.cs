using UnityEngine;
using UnityEngine.UI;

public class PlayerHUD : MonoBehaviour
{
    public static PlayerHUD Instance { get; private set; }

    private PlayerHealth     playerHealth;
    private PlayerAttack     playerAttack;
    private PlayerController playerCtrl;
    private RectTransform    hpFillRect;
    private Text             hpText;
    private Image            damageOverlay;
    private Image            critFlashOverlay;
    private Image            levelUpFlashOverlay;
    private Image            slamFlashOverlay;
    private Image            skillCooldownFill;
    private Text             skillCooldownText;
    private Image            dashCooldownFill;
    private Text             dashCooldownText;
    private Image            slamCooldownFill;
    private Text             slamCooldownText;
    private float            overlayAlpha;
    private float            critFlashAlpha;
    private float            levelUpFlashAlpha;
    private float            slamFlashAlpha;
    private int              lastHealth;
    private Image[]          dirOverlays  = new Image[4];
    private float[]          dirAlphas    = new float[4];
    private Image            shieldBorder;
    private Image            waveProgressFill;
    private Image            lowHpOverlay;
    private Image            scorePanelGlow;
    private RectTransform    xpFillRect;
    private Image            comboGlow;
    private float            displayScore;

    // 상단 정보 패널
    private Text infoWave;
    private Text infoEnemies;
    private Text infoScore;
    private Text infoKills;

    // 콤보 카운터
    private Text comboText;

    // 차징 공격 바
    private RectTransform chargeBarFill;
    private Image         chargeBarImg;

    // 보스 경고 텍스트
    private Text bossWarningText;

    void Awake()
    {
        Instance = this;
        GameSettings.Load();
        var p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            playerHealth = p.GetComponent<PlayerHealth>();
            playerAttack = p.GetComponent<PlayerAttack>();
            playerCtrl   = p.GetComponent<PlayerController>();
        }
        BuildUI();
    }

    void Start()
    {
        if (playerHealth != null)
            lastHealth = playerHealth.currentHealth;
    }

    void BuildUI()
    {
        var canvasGO = new GameObject("HUD_Canvas");
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // ── 상단 우측 정보 패널 ───────────────────────────────
        var infoRoot = MakeChild("InfoPanel", canvasGO.transform);
        var infoRect = infoRoot.AddComponent<RectTransform>();
        infoRect.anchorMin        = new Vector2(1f, 1f);
        infoRect.anchorMax        = new Vector2(1f, 1f);
        infoRect.pivot            = new Vector2(1f, 1f);
        infoRect.anchoredPosition = new Vector2(-24f, -20f);
        infoRect.sizeDelta        = new Vector2(220f, 120f);

        var infoBg = MakeChild("BG", infoRoot.transform);
        infoBg.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
        Stretch(infoBg.GetComponent<RectTransform>());

        // Score multiplier golden glow border
        var glowGO = MakeChild("ScoreGlow", infoRoot.transform);
        scorePanelGlow = glowGO.AddComponent<Image>();
        scorePanelGlow.color = new Color(1f, 0.85f, 0.1f, 0f);
        scorePanelGlow.raycastTarget = false;
        var glowRect = glowGO.GetComponent<RectTransform>();
        glowRect.anchorMin = Vector2.zero; glowRect.anchorMax = Vector2.one;
        glowRect.offsetMin = new Vector2(-3f, -3f); glowRect.offsetMax = new Vector2(3f, 3f);

        infoWave    = MakeInfoLine("Wave",    infoRoot.transform, 0, 4);
        infoEnemies = MakeInfoLine("Enemies", infoRoot.transform, 1, 4);
        infoScore   = MakeInfoLine("Score",   infoRoot.transform, 2, 4);
        infoKills   = MakeInfoLine("Kills",   infoRoot.transform, 3, 4);

        // Full-screen damage vignette
        var overlayGO = MakeChild("DamageOverlay", canvasGO.transform);
        damageOverlay             = overlayGO.AddComponent<Image>();
        damageOverlay.color       = new Color(1f, 0f, 0f, 0f);
        damageOverlay.raycastTarget = false;
        Stretch(overlayGO.GetComponent<RectTransform>());

        // Low HP pulsing overlay
        var lowHpGO = MakeChild("LowHpOverlay", canvasGO.transform);
        lowHpOverlay              = lowHpGO.AddComponent<Image>();
        lowHpOverlay.color        = new Color(1f, 0f, 0f, 0f);
        lowHpOverlay.raycastTarget = false;
        Stretch(lowHpGO.GetComponent<RectTransform>());

        // Critical hit white flash
        var critGO = MakeChild("CritFlash", canvasGO.transform);
        critFlashOverlay             = critGO.AddComponent<Image>();
        critFlashOverlay.color       = new Color(1f, 1f, 0.8f, 0f);
        critFlashOverlay.raycastTarget = false;
        Stretch(critGO.GetComponent<RectTransform>());

        // Level-up cyan flash
        var lvlGO = MakeChild("LevelUpFlash", canvasGO.transform);
        levelUpFlashOverlay             = lvlGO.AddComponent<Image>();
        levelUpFlashOverlay.color       = new Color(0.2f, 0.8f, 1f, 0f);
        levelUpFlashOverlay.raycastTarget = false;
        Stretch(lvlGO.GetComponent<RectTransform>());

        // Ground Slam purple flash
        var slamFlashGO = MakeChild("SlamFlash", canvasGO.transform);
        slamFlashOverlay             = slamFlashGO.AddComponent<Image>();
        slamFlashOverlay.color       = new Color(0.6f, 0.1f, 0.9f, 0f);
        slamFlashOverlay.raycastTarget = false;
        Stretch(slamFlashGO.GetComponent<RectTransform>());

        // ── HP Bar (bottom-left) ──────────────────────────
        var hpRoot = MakeChild("HPBar", canvasGO.transform);
        var hpRect = hpRoot.AddComponent<RectTransform>();
        hpRect.anchorMin        = Vector2.zero;
        hpRect.anchorMax        = Vector2.zero;
        hpRect.pivot            = Vector2.zero;
        hpRect.anchoredPosition = new Vector2(48f, 48f);
        hpRect.sizeDelta        = new Vector2(300f, 26f);

        var bgGO  = MakeChild("BG", hpRoot.transform);
        var bgImg = bgGO.AddComponent<Image>();
        bgImg.color         = new Color(0.07f, 0.07f, 0.07f, 0.85f);
        bgImg.raycastTarget = false;
        Stretch(bgGO.GetComponent<RectTransform>());

        var fillGO   = MakeChild("Fill", hpRoot.transform);
        var fillImg  = fillGO.AddComponent<Image>();
        fillImg.color        = new Color(0.85f, 0.12f, 0.1f);
        fillImg.raycastTarget = false;
        hpFillRect           = fillGO.GetComponent<RectTransform>();
        hpFillRect.anchorMin = Vector2.zero;
        hpFillRect.anchorMax = Vector2.one;
        hpFillRect.offsetMin = Vector2.zero;
        hpFillRect.offsetMax = Vector2.zero;

        var hpTextGO = MakeChild("HPText", hpRoot.transform);
        hpText = hpTextGO.AddComponent<Text>();
        hpText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hpText.fontSize  = 16;
        hpText.fontStyle = FontStyle.Bold;
        hpText.color     = Color.white;
        hpText.alignment = TextAnchor.MiddleCenter;
        hpText.raycastTarget = false;
        Stretch(hpTextGO.GetComponent<RectTransform>());

        var shineGO  = MakeChild("Shine", hpRoot.transform);
        var shineImg = shineGO.AddComponent<Image>();
        shineImg.color         = new Color(1f, 1f, 1f, 0.12f);
        shineImg.raycastTarget = false;
        var shineRect          = shineGO.GetComponent<RectTransform>();
        shineRect.anchorMin    = new Vector2(0f, 1f);
        shineRect.anchorMax    = Vector2.one;
        shineRect.pivot        = new Vector2(0.5f, 1f);
        shineRect.offsetMin    = Vector2.zero;
        shineRect.offsetMax    = Vector2.zero;
        shineRect.sizeDelta    = new Vector2(0f, 4f);

        // XP progress bar (4px tall strip below HP bar)
        var xpRoot = MakeChild("XPBar", canvasGO.transform);
        var xpRect = xpRoot.AddComponent<RectTransform>();
        xpRect.anchorMin        = Vector2.zero;
        xpRect.anchorMax        = Vector2.zero;
        xpRect.pivot            = Vector2.zero;
        xpRect.anchoredPosition = new Vector2(48f, 45f);
        xpRect.sizeDelta        = new Vector2(300f, 5f);

        var xpBg = MakeChild("BG", xpRoot.transform);
        xpBg.AddComponent<Image>().color = new Color(0.07f, 0.07f, 0.07f, 0.7f);
        Stretch(xpBg.GetComponent<RectTransform>());

        var xpFillGO = MakeChild("Fill", xpRoot.transform);
        var xpFill   = xpFillGO.AddComponent<Image>();
        xpFill.color = new Color(0.2f, 0.75f, 1f, 0.9f);
        xpFill.raycastTarget = false;
        xpFillRect = xpFillGO.GetComponent<RectTransform>();
        xpFillRect.anchorMin = Vector2.zero;
        xpFillRect.anchorMax = Vector2.one;
        xpFillRect.offsetMin = Vector2.zero;
        xpFillRect.offsetMax = Vector2.zero;

        // Combo glow overlay
        var cgGO = MakeChild("ComboGlow", canvasGO.transform);
        comboGlow = cgGO.AddComponent<Image>();
        comboGlow.color = new Color(1f, 0.85f, 0.1f, 0f);
        comboGlow.raycastTarget = false;
        Stretch(cgGO.GetComponent<RectTransform>());

        // Shield border around HP bar (hidden when no shield)
        var shieldGO = MakeChild("ShieldBorder", hpRoot.transform);
        shieldBorder             = shieldGO.AddComponent<Image>();
        shieldBorder.color       = new Color(0.3f, 0.6f, 1f, 0f);
        shieldBorder.raycastTarget = false;
        var sbr = shieldGO.GetComponent<RectTransform>();
        sbr.anchorMin  = Vector2.zero;
        sbr.anchorMax  = Vector2.one;
        sbr.offsetMin  = new Vector2(-3f, -3f);
        sbr.offsetMax  = new Vector2(3f, 3f);

        // Wave progress bar — thin strip at top of screen
        var wpRoot = MakeChild("WaveProgress", canvasGO.transform);
        var wpRect = wpRoot.AddComponent<RectTransform>();
        wpRect.anchorMin        = Vector2.zero;
        wpRect.anchorMax        = new Vector2(1f, 0f);
        wpRect.pivot            = Vector2.zero;
        wpRect.anchoredPosition = new Vector2(0f, 0f);
        wpRect.sizeDelta        = new Vector2(0f, 5f);

        var wpBg = MakeChild("BG", wpRoot.transform);
        wpBg.AddComponent<Image>().color = new Color(0.06f, 0.06f, 0.08f, 0.7f);
        Stretch(wpBg.GetComponent<RectTransform>());

        var wpFillGO = MakeChild("Fill", wpRoot.transform);
        waveProgressFill = wpFillGO.AddComponent<Image>();
        waveProgressFill.color = new Color(0.85f, 0.12f, 0.1f, 0.8f);
        waveProgressFill.raycastTarget = false;
        var wpfr = wpFillGO.GetComponent<RectTransform>();
        wpfr.anchorMin = Vector2.zero;
        wpfr.anchorMax = Vector2.one;
        wpfr.offsetMin = Vector2.zero;
        wpfr.offsetMax = Vector2.zero;

        // ── Combo Counter (center-bottom) ────────────────────
        var comboGO = MakeChild("ComboCounter", canvasGO.transform);
        comboText = comboGO.AddComponent<Text>();
        comboText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        comboText.fontSize  = 40;
        comboText.fontStyle = FontStyle.Bold;
        comboText.color     = new Color(0.4f, 0.9f, 1f);
        comboText.alignment = TextAnchor.MiddleCenter;
        comboText.text      = "";
        comboText.raycastTarget = false;
        var comboRect = comboGO.GetComponent<RectTransform>();
        comboRect.anchorMin        = new Vector2(0.5f, 0f);
        comboRect.anchorMax        = new Vector2(0.5f, 0f);
        comboRect.pivot            = new Vector2(0.5f, 0f);
        comboRect.anchoredPosition = new Vector2(0f, 160f);
        comboRect.sizeDelta        = new Vector2(500f, 60f);

        // ── Dash Icon (Shift) bottom-left, above HP bar ──
        BuildSkillIcon("DashIcon",  canvasGO.transform, 48f,  90f, "⇧", new Color(0.3f, 1f,   0.5f),   new Color(0.2f, 0.8f, 0.4f, 0.7f),
                       out dashCooldownFill, out dashCooldownText);

        // ── Skill Icon (Q) bottom-left, right of Dash icon ─
        BuildSkillIcon("SkillIcon", canvasGO.transform, 112f, 90f, "Q", new Color(0.3f, 0.7f, 1f),    new Color(0.1f, 0.3f, 0.8f, 0.7f),
                       out skillCooldownFill, out skillCooldownText);

        // ── Slam Icon (E) bottom-left, right of Q icon ──────
        BuildSkillIcon("SlamIcon",  canvasGO.transform, 176f, 90f, "E", new Color(0.8f, 0.4f, 1f),    new Color(0.6f, 0.1f, 0.9f, 0.7f),
                       out slamCooldownFill, out slamCooldownText);

        // Charge bar — thin strip above skill icons, only visible when charging
        var chargeRoot = MakeChild("ChargeBar", canvasGO.transform);
        var chargeRt   = chargeRoot.AddComponent<RectTransform>();
        chargeRt.anchorMin        = Vector2.zero;
        chargeRt.anchorMax        = Vector2.zero;
        chargeRt.pivot            = Vector2.zero;
        chargeRt.anchoredPosition = new Vector2(48f, 152f);
        chargeRt.sizeDelta        = new Vector2(180f, 6f);
        var chargeBg = MakeChild("BG", chargeRoot.transform);
        chargeBg.AddComponent<Image>().color = new Color(0.07f, 0.07f, 0.07f, 0.7f);
        Stretch(chargeBg.GetComponent<RectTransform>());
        var chargeFillGO = MakeChild("Fill", chargeRoot.transform);
        chargeBarImg = chargeFillGO.AddComponent<Image>();
        chargeBarImg.raycastTarget = false;
        chargeBarFill = chargeFillGO.GetComponent<RectTransform>();
        chargeBarFill.anchorMin = Vector2.zero;
        chargeBarFill.anchorMax = Vector2.one;
        chargeBarFill.offsetMin = Vector2.zero;
        chargeBarFill.offsetMax = Vector2.zero;

        // Boss alive warning text — top-center
        var bossWarnGO = MakeChild("BossWarn", canvasGO.transform);
        bossWarningText = bossWarnGO.AddComponent<Text>();
        bossWarningText.text      = "⚔ BOSS";
        bossWarningText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        bossWarningText.fontSize  = 38;
        bossWarningText.fontStyle = FontStyle.Bold;
        bossWarningText.alignment = TextAnchor.MiddleCenter;
        bossWarningText.raycastTarget = false;
        var bwrt = bossWarnGO.GetComponent<RectTransform>();
        bwrt.anchorMin        = new Vector2(0.5f, 1f);
        bwrt.anchorMax        = new Vector2(0.5f, 1f);
        bwrt.pivot            = new Vector2(0.5f, 1f);
        bwrt.anchoredPosition = new Vector2(0f, -18f);
        bwrt.sizeDelta        = new Vector2(300f, 55f);

        // Directional damage edge overlays: left, right, top, bottom
        dirOverlays[0] = BuildEdgeOverlay("DirLeft",   canvasGO.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f,   0.5f), new Vector2(110f, 0f));
        dirOverlays[1] = BuildEdgeOverlay("DirRight",  canvasGO.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f,   0.5f), new Vector2(110f, 0f));
        dirOverlays[2] = BuildEdgeOverlay("DirTop",    canvasGO.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),   new Vector2(0f, 110f));
        dirOverlays[3] = BuildEdgeOverlay("DirBottom", canvasGO.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),   new Vector2(0f, 110f));
    }

    Image BuildEdgeOverlay(string goName, Transform parent, Vector2 ancMin, Vector2 ancMax, Vector2 pivot, Vector2 sizeDelta)
    {
        var go  = MakeChild(goName, parent);
        var img = go.AddComponent<Image>();
        img.color         = new Color(1f, 0f, 0f, 0f);
        img.raycastTarget = false;
        var rt             = go.GetComponent<RectTransform>();
        rt.anchorMin       = ancMin;
        rt.anchorMax       = ancMax;
        rt.pivot           = pivot;
        rt.anchoredPosition = Vector2.zero;
        rt.offsetMin       = Vector2.zero;
        rt.offsetMax       = Vector2.zero;
        rt.sizeDelta       = sizeDelta;
        return img;
    }

    void BuildSkillIcon(string iconName, Transform parent, float posX, float posY,
                        string keyLabel, Color labelColor, Color fillColor,
                        out Image cdFill, out Text cdText)
    {
        var root = MakeChild(iconName, parent);
        var rect = root.AddComponent<RectTransform>();
        rect.anchorMin        = Vector2.zero;
        rect.anchorMax        = Vector2.zero;
        rect.pivot            = Vector2.zero;
        rect.anchoredPosition = new Vector2(posX, posY);
        rect.sizeDelta        = new Vector2(56f, 56f);

        var bg    = MakeChild("BG", root.transform);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color         = new Color(0.07f, 0.07f, 0.07f, 0.9f);
        bgImg.raycastTarget = false;
        Stretch(bg.GetComponent<RectTransform>());

        var fillGO = MakeChild("CooldownFill", root.transform);
        cdFill             = fillGO.AddComponent<Image>();
        cdFill.color         = fillColor;
        cdFill.type          = Image.Type.Filled;
        cdFill.fillMethod    = Image.FillMethod.Radial360;
        cdFill.fillOrigin    = (int)Image.Origin360.Top;
        cdFill.fillClockwise = false;
        cdFill.fillAmount    = 0f;
        cdFill.raycastTarget = false;
        Stretch(fillGO.GetComponent<RectTransform>());

        var keyGO  = MakeChild("Key", root.transform);
        var keyTxt = keyGO.AddComponent<Text>();
        keyTxt.text      = keyLabel;
        keyTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        keyTxt.fontSize  = 22;
        keyTxt.fontStyle = FontStyle.Bold;
        keyTxt.color     = labelColor;
        keyTxt.alignment = TextAnchor.LowerRight;
        var keyRect      = keyGO.GetComponent<RectTransform>();
        keyRect.anchorMin = Vector2.zero;
        keyRect.anchorMax = Vector2.one;
        keyRect.offsetMin = new Vector2(0f, 2f);
        keyRect.offsetMax = new Vector2(-4f, 0f);

        var cdGO = MakeChild("CDText", root.transform);
        cdText             = cdGO.AddComponent<Text>();
        cdText.font        = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        cdText.fontSize    = 20;
        cdText.fontStyle   = FontStyle.Bold;
        cdText.color       = Color.white;
        cdText.alignment   = TextAnchor.MiddleCenter;
        cdText.text        = "";
        Stretch(cdGO.GetComponent<RectTransform>());
    }

    public void TriggerCritFlash()    { critFlashAlpha   = 0.28f; }
    public void TriggerLevelUpFlash() { levelUpFlashAlpha = 0.40f; }
    public void TriggerSlamFlash()    { slamFlashAlpha   = 0.25f; }

    public void ShowDirectionalHit(Vector3 worldHitDir)
    {
        if (Camera.main == null || worldHitDir == Vector3.zero) return;
        Vector3 toAttacker = -worldHitDir.normalized;
        float h = Vector3.Dot(toAttacker, Camera.main.transform.right);
        float v = Vector3.Dot(toAttacker, Vector3.Cross(Camera.main.transform.right, Vector3.up).normalized);
        int idx = Mathf.Abs(h) > Mathf.Abs(v) ? (h > 0 ? 1 : 0) : (v > 0 ? 2 : 3);
        dirAlphas[idx] = 0.55f;
    }

    void Update()
    {
        UpdateHP();
        UpdateSkillCD();
        UpdateDashCD();
        UpdateSlamCD();
        UpdateInfoPanel();
        UpdateCritFlash();
        UpdateLevelUpFlash();
        UpdateSlamFlash();
        UpdateCombo();
        UpdateDirOverlays();
        UpdateShieldBorder();
        UpdateWaveProgress();
        UpdateXPBar();
        UpdateComboGlow();
        UpdateChargeBar();
        UpdateBossWarning();
    }

    void UpdateDirOverlays()
    {
        for (int i = 0; i < 4; i++)
        {
            if (dirAlphas[i] <= 0f) continue;
            dirAlphas[i] = Mathf.Max(0f, dirAlphas[i] - Time.deltaTime * 4f);
            if (dirOverlays[i] != null)
                dirOverlays[i].color = new Color(1f, 0f, 0f, dirAlphas[i]);
        }
    }

    void UpdateShieldBorder()
    {
        if (shieldBorder == null || playerHealth == null) return;
        bool shielded = playerHealth.IsShielded;
        float pulse = shielded ? 0.35f + 0.25f * Mathf.Sin(Time.time * 6f) : 0f;
        shieldBorder.color = new Color(0.3f, 0.6f, 1f, pulse);
    }

    void UpdateXPBar()
    {
        if (xpFillRect == null) return;
        float prog = PlayerProgression.Instance?.LevelProgress ?? 0f;
        var a = xpFillRect.anchorMax;
        a.x = Mathf.Lerp(a.x, prog, Time.deltaTime * 5f);
        xpFillRect.anchorMax = a;
    }

    void UpdateComboGlow()
    {
        if (comboGlow == null || ScoreManager.Instance == null) return;
        float mult = ScoreManager.Instance.ComboMultiplier;
        int   cnt  = ScoreManager.Instance.ComboCount;
        float a    = cnt >= 5 ? (mult >= 2f ? 0.08f + 0.05f * Mathf.Sin(Time.time * 5f) : 0.04f) : 0f;
        comboGlow.color = new Color(1f, 0.85f, 0.1f, a);
    }

    void UpdateWaveProgress()
    {
        if (waveProgressFill == null) return;
        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;
        int total = Mathf.Max(1, spawner.totalWaves);
        float ratio = GameSettings.EndlessMode ? 1f : (float)spawner.CurrentWave / total;
        var a = waveProgressFill.rectTransform.anchorMax;
        a.x = Mathf.Lerp(a.x, ratio, Time.deltaTime * 3f);
        waveProgressFill.rectTransform.anchorMax = a;
        bool boss = spawner.CurrentWave == total && !GameSettings.EndlessMode;
        waveProgressFill.color = boss ? new Color(1f, 0.25f, 0.05f, 0.85f) : new Color(0.85f, 0.12f, 0.1f, 0.8f);
    }

    void UpdateCritFlash()
    {
        if (critFlashAlpha <= 0f || critFlashOverlay == null) return;
        critFlashAlpha = Mathf.Max(0f, critFlashAlpha - Time.deltaTime * 5f);
        critFlashOverlay.color = new Color(1f, 1f, 0.8f, critFlashAlpha);
    }

    void UpdateLevelUpFlash()
    {
        if (levelUpFlashAlpha <= 0f || levelUpFlashOverlay == null) return;
        levelUpFlashAlpha = Mathf.Max(0f, levelUpFlashAlpha - Time.deltaTime * 2f);
        levelUpFlashOverlay.color = new Color(0.2f, 0.8f, 1f, levelUpFlashAlpha);
    }

    void UpdateSlamFlash()
    {
        if (slamFlashAlpha <= 0f || slamFlashOverlay == null) return;
        slamFlashAlpha = Mathf.Max(0f, slamFlashAlpha - Time.deltaTime * 4f);
        slamFlashOverlay.color = new Color(0.6f, 0.1f, 0.9f, slamFlashAlpha);
    }

    void UpdateCombo()
    {
        if (comboText == null || ScoreManager.Instance == null) return;
        int   count     = ScoreManager.Instance.ComboCount;
        float mult      = ScoreManager.Instance.ComboMultiplier;
        int   streak    = ScoreManager.Instance.KillStreak;
        float streakT   = ScoreManager.Instance.StreakTimeRemaining;
        if (count < 2 && streak <= 1) { comboText.text = ""; return; }

        string streakPart = streak > 1 && streakT > 0.2f ? $"  {streak}x ×{streakT:F1}s" : "";
        comboText.text = mult >= 2f   ? $"COMBO x{count}  [x2.0]{streakPart}" :
                         mult >= 1.5f ? $"COMBO x{count}  [x1.5]{streakPart}" :
                         count >= 2   ? $"COMBO x{count}{streakPart}" :
                                        streakPart.TrimStart();
        comboText.color = mult >= 2f   ? new Color(1f, 0.3f, 0.1f) :
                          mult >= 1.5f ? new Color(1f, 0.85f, 0.1f) :
                                         new Color(0.4f, 0.9f, 1f);
    }

    void UpdateHP()
    {
        if (playerHealth == null || hpFillRect == null) return;

        int   current = playerHealth.currentHealth;
        float target  = (float)current / Mathf.Max(1, playerHealth.maxHealth);

        var anchor    = hpFillRect.anchorMax;
        anchor.x      = Mathf.Lerp(anchor.x, target, Time.deltaTime * 8f);
        hpFillRect.anchorMax = anchor;

        if (hpText != null) hpText.text = $"{current} / {playerHealth.maxHealth}";

        if (current < lastHealth) overlayAlpha = 0.4f;
        lastHealth = current;

        if (overlayAlpha > 0f)
        {
            overlayAlpha = Mathf.Max(0f, overlayAlpha - Time.deltaTime * 3.5f);
            damageOverlay.color = new Color(1f, 0f, 0f, overlayAlpha);
        }

        // Low HP pulsing vignette (more intense below 10%)
        if (lowHpOverlay != null)
        {
            float hpRatio = playerHealth.maxHealth > 0 ? (float)current / playerHealth.maxHealth : 1f;
            float pulse;
            if (current > 0 && hpRatio < 0.1f)
                pulse = 0.22f + 0.14f * Mathf.Sin(Time.time * 7f);
            else if (current > 0 && hpRatio < 0.25f)
                pulse = 0.10f + 0.08f * Mathf.Sin(Time.time * 3.8f);
            else
                pulse = 0f;
            lowHpOverlay.color = new Color(1f, 0f, 0f, pulse);
        }
    }

    void UpdateSkillCD()
    {
        if (playerAttack == null || skillCooldownFill == null) return;

        float ratio = playerAttack.SkillCooldownRatio;
        skillCooldownFill.fillAmount = ratio;

        if (skillCooldownText != null)
            skillCooldownText.text = ratio > 0f
                ? Mathf.CeilToInt(ratio * playerAttack.skillCooldown).ToString()
                : "";
    }

    void UpdateDashCD()
    {
        if (playerCtrl == null || dashCooldownFill == null) return;

        float ratio = playerCtrl.DashCooldownRatio;
        dashCooldownFill.fillAmount = ratio;

        if (dashCooldownText != null)
            dashCooldownText.text = ratio > 0f
                ? Mathf.CeilToInt(ratio * playerCtrl.dashCooldown).ToString()
                : "";
    }

    void UpdateSlamCD()
    {
        if (playerAttack == null || slamCooldownFill == null) return;

        float ratio = playerAttack.SlamCooldownRatio;
        slamCooldownFill.fillAmount = ratio;

        if (slamCooldownText != null)
            slamCooldownText.text = ratio > 0f
                ? Mathf.CeilToInt(ratio * playerAttack.slamCooldown).ToString()
                : "";
    }

    void UpdateInfoPanel()
    {
        var spawner = EnemySpawner.Instance;
        int wave    = spawner?.CurrentWave ?? 0;
        int total   = spawner?.totalWaves  ?? 5;
        int enemies = spawner?.AliveEnemyCount ?? 0;
        int score   = ScoreManager.Instance?.Score ?? 0;
        int kills   = ScoreManager.Instance?.TotalKills ?? 0;

        int   level    = PlayerProgression.Instance?.Level ?? 1;
        float multTime = ScoreManager.Instance?.GlobalMultiplierTimer ?? 0f;
        displayScore = Mathf.Lerp(displayScore, score, Time.deltaTime * 6f);
        int dispScore = Mathf.RoundToInt(displayScore);
        string scoreStr = multTime > 0f
            ? $"Score  {dispScore}  [2x {multTime:F0}s]"
            : $"Score  {dispScore}";

        if (scorePanelGlow != null)
        {
            float glowA = multTime > 0f ? 0.18f + 0.12f * Mathf.Sin(Time.time * 4f) : 0f;
            scorePanelGlow.color = new Color(1f, 0.85f, 0.1f, glowA);
        }

        string waveStr = GameSettings.EndlessMode
            ? $"Wave  {wave}  [ENDLESS · {GameSettings.DifficultyLabel}]"
            : $"Wave  {wave} / {total}  [{GameSettings.DifficultyLabel}]";

        bool spawning = spawner?.IsSpawning ?? false;
        if (infoWave    != null) infoWave.text    = waveStr;
        if (infoEnemies != null)
        {
            infoEnemies.text  = spawning ? $"Enemies  {enemies}  [spawning...]" : $"Enemies  {enemies}";
            infoEnemies.color = enemies == 0 ? new Color(0.3f, 1f, 0.4f) :
                                spawning     ? new Color(1f, 0.7f, 0.2f) :
                                               new Color(0.9f, 0.9f, 0.9f);
        }
        if (infoScore != null)
        {
            infoScore.text  = scoreStr;
            infoScore.color = multTime > 0f ? new Color(1f, 0.85f, 0.1f) : new Color(0.9f, 0.9f, 0.9f);
        }
        // Buff timers appended to kills line when active
        float spdT = playerCtrl?.SpeedBoostTimer  ?? 0f;
        float atkT = playerAttack?.AttackBoostTimer ?? 0f;
        float regT = playerHealth?.RegenTimer       ?? 0f;
        string buffStr = "";
        if (spdT > 0f) buffStr += $"  SPD {spdT:F1}s";
        if (atkT > 0f) buffStr += $"  ATK {atkT:F1}s";
        if (regT > 0f) buffStr += $"  REG {regT:F1}s";
        if (infoKills != null)
        {
            infoKills.text  = $"Kills  {kills}  Lv.{level}{buffStr}";
            infoKills.color = buffStr.Length > 0 ? new Color(1f, 0.8f, 0.2f) : new Color(0.9f, 0.9f, 0.9f);
        }
    }

    void UpdateBossWarning()
    {
        if (bossWarningText == null) return;
        bool bossAlive = false;
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            foreach (var e in spawner.AliveEnemies)
            {
                if (e != null && e.name == "BossEnemy") { bossAlive = true; break; }
            }
        }
        float pulse = bossAlive ? 0.75f + 0.25f * Mathf.Sin(Time.time * 3.5f) : 0f;
        bossWarningText.color = new Color(1f, 0.2f, 0.05f, pulse);
    }

    void UpdateChargeBar()
    {
        if (chargeBarFill == null || chargeBarImg == null || playerAttack == null) return;
        float ratio = playerAttack.ChargeRatio;
        var a = chargeBarFill.anchorMax;
        a.x = ratio;
        chargeBarFill.anchorMax = a;
        Color col = Color.Lerp(new Color(1f, 0.9f, 0.1f), new Color(1f, 0.35f, 0.05f), ratio);
        chargeBarImg.color = new Color(col.r, col.g, col.b, ratio > 0f ? 1f : 0f);
    }

    Text MakeInfoLine(string label, Transform parent, int index, int total = 3)
    {
        var go = MakeChild(label, parent);
        var txt = go.AddComponent<Text>();
        txt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize  = 18;
        txt.color     = new Color(0.9f, 0.9f, 0.9f);
        txt.alignment = TextAnchor.MiddleRight;
        txt.text      = label;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f - (float)(index + 1) / total);
        rt.anchorMax = new Vector2(1f, 1f - (float)index        / total);
        rt.offsetMin = new Vector2(8f, 0f);
        rt.offsetMax = new Vector2(-8f, 0f);
        return txt;
    }

    static GameObject MakeChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
