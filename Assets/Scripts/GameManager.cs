using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance   { get; private set; }
    public static bool         IsGameEnded { get; private set; }

    private GameObject overlay;
    private GameObject clearOverlay;
    private bool       isGameOver;
    private Text       clearScoreText;
    private Text       gameOverScoreText;

    // Wave announce UI
    private Text          waveText;
    private Text          waveSubText;
    private RectTransform waveTextRect;
    private float         waveTextAlpha;
    private Coroutine     waveCoroutine;

    // Wave bonus popup
    private Text      bonusText;
    private Coroutine bonusCoroutine;

    // Best score
    private Text  gameOverBestText;
    private Text  gameOverDeathCauseText;
    private float survivalTime;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        IsGameEnded = false;
    }

    void OnEnable()  { PlayerHealth.OnDeath += HandleGameOver; }
    void OnDisable() { PlayerHealth.OnDeath -= HandleGameOver; }

    void Start() { BuildGameOverUI(); BuildWaveUI(); BuildClearUI(); BuildBonusUI(); }

    void Update()
    {
        if (!IsGameEnded && !(PauseManager.Instance?.IsPaused ?? false))
            survivalTime += Time.deltaTime;
    }

    void HandleGameOver()
    {
        if (isGameOver) return;
        isGameOver  = true;
        IsGameEnded = true;
        Time.timeScale = 0f;

        int score = ScoreManager.Instance?.Score      ?? 0;
        int kills = ScoreManager.Instance?.TotalKills ?? 0;
        int level = PlayerProgression.Instance?.Level ?? 1;

        int  wave     = EnemySpawner.Instance?.CurrentWave      ?? 0;
        int  mins     = (int)survivalTime / 60;
        int  secs     = (int)survivalTime % 60;
        int  maxCombo = ScoreManager.Instance?.MaxCombo         ?? 0;
        int  dmgDealt = ScoreManager.Instance?.TotalDamageDealt ?? 0;
        if (gameOverScoreText != null)
            gameOverScoreText.text = $"Wave {wave}  |  Kills {kills}  |  Score {score:N0}  |  Lv.{level}\n" +
                                     $"Survived  {mins:00}:{secs:00}  |  Best Combo  {maxCombo}x\n" +
                                     $"Damage Dealt  {dmgDealt:N0}";

        string deathCause = PlayerHealth.LastDeathCause;
        if (gameOverDeathCauseText != null)
            gameOverDeathCauseText.text = string.IsNullOrEmpty(deathCause) ? "" : $"Killed by  {deathCause}";

        if (gameOverBestText != null)
        {
            int bestScore = PlayerPrefs.GetInt("BestScore", 0);
            int bestWave  = PlayerPrefs.GetInt("BestWave",  0);
            int bestKills = PlayerPrefs.GetInt("BestKills", 0);

            bool newScore = score > bestScore;
            bool newWave  = wave  > bestWave;
            bool newKills = kills > bestKills;

            if (newScore) { PlayerPrefs.SetInt("BestScore", score); bestScore = score; }
            if (newWave)  { PlayerPrefs.SetInt("BestWave",  wave);  bestWave  = wave;  }
            if (newKills) { PlayerPrefs.SetInt("BestKills", kills); bestKills = kills; }

            if (newScore || newWave || newKills)
            {
                var tags = new System.Text.StringBuilder("NEW BEST  ");
                if (newScore) tags.Append("SCORE  ");
                if (newWave)  tags.Append("WAVE  ");
                if (newKills) tags.Append("KILLS");
                gameOverBestText.text  = tags.ToString().TrimEnd();
                gameOverBestText.color = new Color(1f, 0.9f, 0.1f);
            }
            else
            {
                gameOverBestText.text  = $"Best  Score:{bestScore:N0}  Wave:{bestWave}  Kills:{bestKills}";
                gameOverBestText.color = new Color(0.7f, 0.7f, 0.7f);
            }
        }

        overlay.SetActive(true);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void BuildGameOverUI()
    {
        // Root canvas
        var canvasGO = new GameObject("GameOver_Canvas");
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();
        overlay = canvasGO;

        // Dark backdrop
        var bg  = MakeChild("BG", canvasGO.transform);
        var bgI = bg.AddComponent<Image>();
        bgI.color = new Color(0f, 0f, 0f, 0.75f);
        Stretch(bg.GetComponent<RectTransform>());

        // "GAME OVER" text
        var textGO = MakeChild("Label", canvasGO.transform);
        var txt    = textGO.AddComponent<Text>();
        txt.text      = "GAME OVER";
        txt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize  = 96;
        txt.fontStyle = FontStyle.Bold;
        txt.color     = new Color(0.95f, 0.15f, 0.1f);
        txt.alignment = TextAnchor.MiddleCenter;
        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin        = new Vector2(0.5f, 0.55f);
        textRect.anchorMax        = new Vector2(0.5f, 0.55f);
        textRect.pivot            = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta        = new Vector2(800f, 150f);

        // Score/kills display
        var goScoreGO = MakeChild("GameOverScore", canvasGO.transform);
        gameOverScoreText = goScoreGO.AddComponent<Text>();
        gameOverScoreText.text      = "";
        gameOverScoreText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        gameOverScoreText.fontSize  = 32;
        gameOverScoreText.fontStyle = FontStyle.Bold;
        gameOverScoreText.color     = new Color(1f, 0.85f, 0.3f);
        gameOverScoreText.alignment = TextAnchor.MiddleCenter;
        var gosr = goScoreGO.GetComponent<RectTransform>();
        gosr.anchorMin        = new Vector2(0.5f, 0.45f);
        gosr.anchorMax        = new Vector2(0.5f, 0.45f);
        gosr.pivot            = new Vector2(0.5f, 0.5f);
        gosr.anchoredPosition = Vector2.zero;
        gosr.sizeDelta        = new Vector2(800f, 90f);

        // Best score line
        var bestGO = MakeChild("BestScore", canvasGO.transform);
        gameOverBestText = bestGO.AddComponent<Text>();
        gameOverBestText.text      = "";
        gameOverBestText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        gameOverBestText.fontSize  = 26;
        gameOverBestText.color     = new Color(0.7f, 0.7f, 0.7f);
        gameOverBestText.alignment = TextAnchor.MiddleCenter;
        var bsr = bestGO.GetComponent<RectTransform>();
        bsr.anchorMin        = new Vector2(0.5f, 0.42f);
        bsr.anchorMax        = new Vector2(0.5f, 0.42f);
        bsr.pivot            = new Vector2(0.5f, 0.5f);
        bsr.anchoredPosition = Vector2.zero;
        bsr.sizeDelta        = new Vector2(700f, 40f);

        // Death cause line
        var dcGO = MakeChild("DeathCause", canvasGO.transform);
        gameOverDeathCauseText = dcGO.AddComponent<Text>();
        gameOverDeathCauseText.text      = "";
        gameOverDeathCauseText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        gameOverDeathCauseText.fontSize  = 24;
        gameOverDeathCauseText.color     = new Color(1f, 0.45f, 0.35f);
        gameOverDeathCauseText.alignment = TextAnchor.MiddleCenter;
        var dcr = dcGO.GetComponent<RectTransform>();
        dcr.anchorMin        = new Vector2(0.5f, 0.37f);
        dcr.anchorMax        = new Vector2(0.5f, 0.37f);
        dcr.pivot            = new Vector2(0.5f, 0.5f);
        dcr.anchoredPosition = Vector2.zero;
        dcr.sizeDelta        = new Vector2(700f, 36f);

        // Restart button
        var btnGO = MakeChild("RestartBtn", canvasGO.transform);
        var btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.85f, 0.12f, 0.1f);
        var btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.anchorMin        = new Vector2(0.5f, 0.30f);
        btnRect.anchorMax        = new Vector2(0.5f, 0.30f);
        btnRect.pivot            = new Vector2(0.5f, 0.5f);
        btnRect.anchoredPosition = Vector2.zero;
        btnRect.sizeDelta        = new Vector2(320f, 70f);

        var btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        var cb = new ColorBlock
        {
            normalColor      = new Color(0.85f, 0.12f, 0.1f),
            highlightedColor = new Color(1f, 0.25f, 0.2f),
            pressedColor     = new Color(0.6f, 0.05f, 0.05f),
            selectedColor    = new Color(0.85f, 0.12f, 0.1f),
            disabledColor    = new Color(0.5f, 0.5f, 0.5f),
            colorMultiplier  = 1f,
            fadeDuration     = 0.1f
        };
        btn.colors = cb;
        btn.onClick.AddListener(Restart);

        var btnLabelGO = MakeChild("Label", btnGO.transform);
        var btnTxt     = btnLabelGO.AddComponent<Text>();
        btnTxt.text      = "RESTART";
        btnTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        btnTxt.fontSize  = 36;
        btnTxt.fontStyle = FontStyle.Bold;
        btnTxt.color     = Color.white;
        btnTxt.alignment = TextAnchor.MiddleCenter;
        Stretch(btnLabelGO.GetComponent<RectTransform>());

        // Main Menu button
        var menuBtnGO  = MakeChild("MenuBtn", canvasGO.transform);
        var menuBtnImg = menuBtnGO.AddComponent<Image>();
        menuBtnImg.color = new Color(0.18f, 0.18f, 0.22f);
        var menuBtnRect = menuBtnGO.GetComponent<RectTransform>();
        menuBtnRect.anchorMin        = new Vector2(0.5f, 0.20f);
        menuBtnRect.anchorMax        = new Vector2(0.5f, 0.20f);
        menuBtnRect.pivot            = new Vector2(0.5f, 0.5f);
        menuBtnRect.anchoredPosition = Vector2.zero;
        menuBtnRect.sizeDelta        = new Vector2(320f, 60f);
        var menuBtn    = menuBtnGO.AddComponent<Button>();
        menuBtn.targetGraphic = menuBtnImg;
        menuBtn.colors = new ColorBlock
        {
            normalColor      = new Color(0.18f, 0.18f, 0.22f),
            highlightedColor = new Color(0.3f, 0.3f, 0.36f),
            pressedColor     = new Color(0.1f, 0.1f, 0.14f),
            selectedColor    = new Color(0.18f, 0.18f, 0.22f),
            disabledColor    = new Color(0.5f, 0.5f, 0.5f),
            colorMultiplier  = 1f, fadeDuration = 0.1f
        };
        menuBtn.onClick.AddListener(() => { Time.timeScale = 1f; UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"); });
        var menuLblGO  = MakeChild("Label", menuBtnGO.transform);
        var menuLblTxt = menuLblGO.AddComponent<Text>();
        menuLblTxt.text      = "MAIN MENU";
        menuLblTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        menuLblTxt.fontSize  = 30;
        menuLblTxt.fontStyle = FontStyle.Bold;
        menuLblTxt.color     = Color.white;
        menuLblTxt.alignment = TextAnchor.MiddleCenter;
        Stretch(menuLblGO.GetComponent<RectTransform>());

        overlay.SetActive(false);
    }

    // ── Wave UI ──────────────────────────────────────────────
    public void OnWaveStart(int wave)
    {
        if (waveText == null) return;
        bool isBoss = EnemySpawner.Instance != null && wave == EnemySpawner.Instance.totalWaves;
        bool isEndlessBoss = GameSettings.EndlessMode && EnemySpawner.Instance != null
            && wave > EnemySpawner.Instance.totalWaves
            && (wave - EnemySpawner.Instance.totalWaves) % 5 == 0;
        bool bossWave = isBoss || isEndlessBoss;

        waveText.text     = bossWave ? "⚔  BOSS WAVE  ⚔" : $"WAVE  {wave}";
        waveText.fontSize = bossWave ? 100 : 72;
        waveText.color    = bossWave ? new Color(1f, 0.25f, 0.1f, 0f) : new Color(1f, 0.85f, 0.1f, 0f);

        if (waveSubText != null)
        {
            waveSubText.text  = bossWave ? "PREPARE YOURSELF" : "";
            var sc = waveSubText.color; sc.a = 0f; waveSubText.color = sc;
        }

        if (waveCoroutine != null) StopCoroutine(waveCoroutine);
        waveCoroutine = StartCoroutine(FadeWaveText(bossWave));
    }

    public void OnWaveCountdown(int seconds)
    {
        if (waveText == null) return;
        waveText.text = seconds > 0 ? $"Next Wave  {seconds}" : "";
        var c = waveText.color;
        c.a = seconds > 0 ? 1f : 0f;
        waveText.color = c;
    }

    public void OnWaveEnd(int wave)
    {
        int bonus      = wave * 300;
        int waveKills  = ScoreManager.Instance?.WaveKills       ?? 0;
        int waveDmg    = ScoreManager.Instance?.WaveDamageDealt ?? 0;
        bool flawless  = AchievementManager.Instance?.WasWaveFlawless ?? false;
        if (flawless)
        {
            bonus += 500;
            AudioManager.Instance?.PlayLevelUp();
            PlayerHUD.Instance?.TriggerLevelUpFlash();
        }
        ScoreManager.Instance?.AddWaveBonus(wave);
        string prefix = flawless ? "PERFECT!  " : "";
        ShowBonus($"{prefix}+{bonus}  WAVE {wave} CLEAR!  {waveKills}K · {waveDmg:N0}dmg");
        ScoreManager.Instance?.ResetWaveStats();
        AchievementManager.Instance?.OnWaveCleared(wave);
        SpawnWaveClearPotion();
    }

    void SpawnWaveClearPotion()
    {
        var p = GameObject.FindWithTag("Player");
        if (p == null) return;
        Vector3 pos = p.transform.position + p.transform.forward * 2.2f + Vector3.up * 0.4f;

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "WaveClearPotion";
        go.transform.position   = pos;
        go.transform.localScale = Vector3.one * 0.55f;

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.1f, 0.85f, 0.25f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

        var col = go.GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius    = 1.2f;

        var item       = go.AddComponent<ItemPickup>();
        item.healAmount = 40;
        item.bobHeight  = 0.15f;
        item.bobSpeed   = 1.8f;
        item.spinSpeed  = 60f;
    }

    public void OnAllWavesCleared()
    {
        if (isGameOver) return;
        IsGameEnded = true;
        AchievementManager.Instance?.OnAllWavesCleared();

        int wave  = EnemySpawner.Instance?.CurrentWave ?? 0;
        int score = ScoreManager.Instance?.Score      ?? 0;
        int kills = ScoreManager.Instance?.TotalKills ?? 0;
        if (wave  > PlayerPrefs.GetInt("BestWave",  0)) PlayerPrefs.SetInt("BestWave",  wave);
        if (score > PlayerPrefs.GetInt("BestScore", 0)) PlayerPrefs.SetInt("BestScore", score);
        if (kills > PlayerPrefs.GetInt("BestKills", 0)) PlayerPrefs.SetInt("BestKills", kills);

        StartCoroutine(ShowClearThenRestart());
    }

    IEnumerator ShowClearThenRestart()
    {
        if (clearScoreText != null)
        {
            int score  = ScoreManager.Instance?.Score      ?? 0;
            int kills  = ScoreManager.Instance?.TotalKills ?? 0;
            clearScoreText.text = $"Kills: {kills}   Score: {score:N0}";
        }
        clearOverlay.SetActive(true);
        yield return new WaitForSeconds(5f);
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    void BuildClearUI()
    {
        var canvasGO = new GameObject("Clear_Canvas");
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 190;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        clearOverlay = canvasGO;

        // Semi-dark backdrop
        var bg  = MakeChild("BG", canvasGO.transform);
        var bgI = bg.AddComponent<Image>();
        bgI.color = new Color(0f, 0f, 0f, 0.6f);
        Stretch(bg.GetComponent<RectTransform>());

        // "STAGE CLEAR!" text
        var textGO = MakeChild("Label", canvasGO.transform);
        var txt    = textGO.AddComponent<Text>();
        txt.text      = "STAGE CLEAR!";
        txt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize  = 96;
        txt.fontStyle = FontStyle.Bold;
        txt.color     = new Color(0.2f, 1f, 0.4f);
        txt.alignment = TextAnchor.MiddleCenter;
        var tr = textGO.GetComponent<RectTransform>();
        tr.anchorMin        = new Vector2(0.5f, 0.5f);
        tr.anchorMax        = new Vector2(0.5f, 0.5f);
        tr.pivot            = new Vector2(0.5f, 0.5f);
        tr.anchoredPosition = Vector2.zero;
        tr.sizeDelta        = new Vector2(900f, 150f);

        // Score text
        var scoreGO  = MakeChild("ScoreText", canvasGO.transform);
        clearScoreText = scoreGO.AddComponent<Text>();
        clearScoreText.text      = "";
        clearScoreText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        clearScoreText.fontSize  = 40;
        clearScoreText.fontStyle = FontStyle.Bold;
        clearScoreText.color     = new Color(1f, 0.9f, 0.3f);
        clearScoreText.alignment = TextAnchor.MiddleCenter;
        var scr = scoreGO.GetComponent<RectTransform>();
        scr.anchorMin        = new Vector2(0.5f, 0.42f);
        scr.anchorMax        = new Vector2(0.5f, 0.42f);
        scr.pivot            = new Vector2(0.5f, 0.5f);
        scr.anchoredPosition = Vector2.zero;
        scr.sizeDelta        = new Vector2(700f, 60f);

        // Sub-text
        var subGO  = MakeChild("Sub", canvasGO.transform);
        var subTxt = subGO.AddComponent<Text>();
        subTxt.text      = "Returning to menu in 5s...";
        subTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        subTxt.fontSize  = 28;
        subTxt.color     = new Color(0.7f, 0.7f, 0.7f);
        subTxt.alignment = TextAnchor.MiddleCenter;
        var sr = subGO.GetComponent<RectTransform>();
        sr.anchorMin        = new Vector2(0.5f, 0.34f);
        sr.anchorMax        = new Vector2(0.5f, 0.34f);
        sr.pivot            = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = Vector2.zero;
        sr.sizeDelta        = new Vector2(600f, 50f);

        // Instant return button
        var cbtnGO  = MakeChild("ClearMenuBtn", canvasGO.transform);
        var cbtnImg = cbtnGO.AddComponent<Image>();
        cbtnImg.color = new Color(0.1f, 0.45f, 0.1f);
        var cbr = cbtnGO.GetComponent<RectTransform>();
        cbr.anchorMin = new Vector2(0.5f, 0.24f); cbr.anchorMax = new Vector2(0.5f, 0.24f);
        cbr.pivot = new Vector2(0.5f, 0.5f); cbr.anchoredPosition = Vector2.zero;
        cbr.sizeDelta = new Vector2(280f, 56f);
        var cbtn = cbtnGO.AddComponent<Button>();
        cbtn.targetGraphic = cbtnImg;
        cbtn.colors = new ColorBlock {
            normalColor = new Color(0.1f, 0.45f, 0.1f), highlightedColor = new Color(0.2f, 0.7f, 0.2f),
            pressedColor = new Color(0.05f, 0.25f, 0.05f), selectedColor = new Color(0.1f, 0.45f, 0.1f),
            disabledColor = Color.gray, colorMultiplier = 1f, fadeDuration = 0.08f
        };
        cbtn.onClick.AddListener(() => { Time.timeScale = 1f; UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"); });
        var clbl = MakeChild("Lbl", cbtnGO.transform);
        var clt  = clbl.AddComponent<Text>();
        clt.text = "MAIN MENU"; clt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        clt.fontSize = 28; clt.fontStyle = FontStyle.Bold;
        clt.color = Color.white; clt.alignment = TextAnchor.MiddleCenter;
        Stretch(clbl.GetComponent<RectTransform>());

        clearOverlay.SetActive(false);
    }

    void BuildWaveUI()
    {
        var canvasGO = new GameObject("Wave_Canvas");
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        var waveGO = MakeChild("WaveLabel", canvasGO.transform);
        waveText      = waveGO.AddComponent<Text>();
        waveText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        waveText.fontSize  = 72;
        waveText.fontStyle = FontStyle.Bold;
        waveText.color     = new Color(1f, 0.85f, 0.1f, 0f);
        waveText.alignment = TextAnchor.MiddleCenter;

        waveTextRect               = waveGO.GetComponent<RectTransform>();
        waveTextRect.anchorMin     = new Vector2(0.5f, 0.65f);
        waveTextRect.anchorMax     = new Vector2(0.5f, 0.65f);
        waveTextRect.pivot         = new Vector2(0.5f, 0.5f);
        waveTextRect.anchoredPosition = Vector2.zero;
        waveTextRect.sizeDelta     = new Vector2(700f, 120f);

        var subGO  = MakeChild("WaveSub", canvasGO.transform);
        waveSubText = subGO.AddComponent<Text>();
        waveSubText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        waveSubText.fontSize  = 38;
        waveSubText.fontStyle = FontStyle.Bold;
        waveSubText.color     = new Color(1f, 0.6f, 0.2f, 0f);
        waveSubText.alignment = TextAnchor.MiddleCenter;
        var sr = subGO.GetComponent<RectTransform>();
        sr.anchorMin        = new Vector2(0.5f, 0.595f);
        sr.anchorMax        = new Vector2(0.5f, 0.595f);
        sr.pivot            = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = Vector2.zero;
        sr.sizeDelta        = new Vector2(600f, 56f);
    }

    IEnumerator FadeWaveText(bool boss = false)
    {
        float holdTime = boss ? 1.8f : 1.2f;
        float punchScale = boss ? 1.35f : 1.1f;

        // Scale punch in + fade in
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            float ratio = t / 0.4f;
            SetWaveAlpha(ratio);
            if (waveTextRect != null)
            {
                float s = Mathf.Lerp(punchScale, 1f, ratio);
                waveTextRect.localScale = new Vector3(s, s, 1f);
            }
            yield return null;
        }
        SetWaveAlpha(1f);
        if (waveTextRect != null) waveTextRect.localScale = Vector3.one;

        float elapsed = 0f;
        while (elapsed < holdTime)
        {
            if (waveSubText != null)
            {
                var sc = waveSubText.color;
                sc.a = elapsed < 0.3f ? elapsed / 0.3f : 1f;
                waveSubText.color = sc;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Fade out
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            float a = 1f - t / 0.6f;
            SetWaveAlpha(a);
            if (waveSubText != null)
            {
                var sc = waveSubText.color; sc.a = a; waveSubText.color = sc;
            }
            yield return null;
        }
        SetWaveAlpha(0f);
        if (waveSubText != null)
        {
            var sc = waveSubText.color; sc.a = 0f; waveSubText.color = sc;
        }
    }

    void SetWaveAlpha(float a)
    {
        if (waveText == null) return;
        var c = waveText.color; c.a = a; waveText.color = c;
    }

    // ── Wave Bonus Popup ─────────────────────────────────────
    void BuildBonusUI()
    {
        var cgo = new GameObject("Bonus_Canvas");
        cgo.transform.SetParent(transform, false);
        var cv = cgo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 160;
        var sc = cgo.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;

        var go = MakeChild("BonusLabel", cgo.transform);
        bonusText = go.AddComponent<Text>();
        bonusText.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        bonusText.fontSize  = 52;
        bonusText.fontStyle = FontStyle.Bold;
        bonusText.color     = new Color(1f, 0.9f, 0.2f, 0f);
        bonusText.alignment = TextAnchor.MiddleCenter;
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.55f);
        r.anchorMax = new Vector2(0.5f, 0.55f);
        r.pivot     = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = Vector2.zero;
        r.sizeDelta = new Vector2(860f, 80f);
    }

    public void ShowBonus(string msg)
    {
        if (bonusText == null) return;
        bonusText.text = msg;
        if (bonusCoroutine != null) StopCoroutine(bonusCoroutine);
        bonusCoroutine = StartCoroutine(FadeBonusText());
    }

    IEnumerator FadeBonusText()
    {
        void SetA(float a) { var c = bonusText.color; c.a = a; bonusText.color = c; }
        for (float t = 0f; t < 0.3f; t += Time.deltaTime) { SetA(t / 0.3f); yield return null; }
        SetA(1f);
        yield return new WaitForSeconds(1.0f);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime) { SetA(1f - t / 0.5f); yield return null; }
        SetA(0f);
    }

    // ─────────────────────────────────────────────────────────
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
