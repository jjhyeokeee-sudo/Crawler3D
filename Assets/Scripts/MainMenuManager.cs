using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class MainMenuManager : MonoBehaviour
{
    const string GAME_SCENE = "SampleScene";

    private Image[] diffBtns = new Image[3];
    private Image endlessBtnImg;
    private Text  endlessLabel;
    private Image muteBtnImg;
    private Text  muteLabel;

    void Start()
    {
        SetupCamera();
        SetupEventSystem();
        BuildUI();
    }

    void SetupCamera()
    {
        var camGO = new GameObject("MainCamera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.04f, 0.08f);
        cam.cullingMask     = 0; // UI는 ScreenSpaceOverlay라 카메라 렌더링 불필요
    }

    void SetupEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<StandaloneInputModule>();
    }

    void BuildUI()
    {
        // Root canvas
        var canvasGO = new GameObject("MainMenu_Canvas");
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // Background
        var bg = MakeChild("BG", canvasGO.transform);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.04f, 0.04f, 0.08f);
        Stretch(bg.GetComponent<RectTransform>());

        // Accent stripe (horizontal center bar)
        var stripe = MakeChild("Stripe", canvasGO.transform);
        var stripeImg = stripe.AddComponent<Image>();
        stripeImg.color = new Color(0.85f, 0.12f, 0.1f, 0.18f);
        var stripeRect = stripe.GetComponent<RectTransform>();
        stripeRect.anchorMin        = new Vector2(0f, 0.42f);
        stripeRect.anchorMax        = new Vector2(1f, 0.62f);
        stripeRect.offsetMin        = Vector2.zero;
        stripeRect.offsetMax        = Vector2.zero;

        // Title
        var titleGO = MakeChild("Title", canvasGO.transform);
        var titleTxt = titleGO.AddComponent<Text>();
        titleTxt.text      = "CRAWLER 3D";
        titleTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleTxt.fontSize  = 120;
        titleTxt.fontStyle = FontStyle.Bold;
        titleTxt.color     = Color.white;
        titleTxt.alignment = TextAnchor.MiddleCenter;
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin        = new Vector2(0.5f, 0.58f);
        titleRect.anchorMax        = new Vector2(0.5f, 0.58f);
        titleRect.pivot            = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = Vector2.zero;
        titleRect.sizeDelta        = new Vector2(1000f, 160f);

        // Sub-title
        var subGO  = MakeChild("Sub", canvasGO.transform);
        var subTxt = subGO.AddComponent<Text>();
        subTxt.text      = "DUNGEON CRAWLER";
        subTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        subTxt.fontSize  = 32;
        subTxt.color     = new Color(0.85f, 0.12f, 0.1f);
        subTxt.alignment = TextAnchor.MiddleCenter;
        var subRect = subGO.GetComponent<RectTransform>();
        subRect.anchorMin        = new Vector2(0.5f, 0.52f);
        subRect.anchorMax        = new Vector2(0.5f, 0.52f);
        subRect.pivot            = new Vector2(0.5f, 0.5f);
        subRect.anchoredPosition = Vector2.zero;
        subRect.sizeDelta        = new Vector2(600f, 50f);

        // Best run stats
        int bestScore = PlayerPrefs.GetInt("BestScore", 0);
        int bestWave  = PlayerPrefs.GetInt("BestWave",  0);
        int bestKills = PlayerPrefs.GetInt("BestKills", 0);
        if (bestScore > 0 || bestWave > 0 || bestKills > 0)
        {
            var bestGO  = MakeChild("BestStats", canvasGO.transform);
            var bestTxt = bestGO.AddComponent<Text>();
            bestTxt.text      = $"BEST RUN  ·  Score: {bestScore:N0}   Wave: {bestWave}   Kills: {bestKills}";
            bestTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bestTxt.fontSize  = 24;
            bestTxt.color     = new Color(1f, 0.82f, 0.25f);
            bestTxt.alignment = TextAnchor.MiddleCenter;
            var br = bestGO.GetComponent<RectTransform>();
            br.anchorMin        = new Vector2(0.5f, 0.47f);
            br.anchorMax        = new Vector2(0.5f, 0.47f);
            br.pivot            = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = Vector2.zero;
            br.sizeDelta        = new Vector2(800f, 38f);
        }

        // Difficulty buttons
        GameSettings.Load();
        string[] diffs   = { "EASY", "NORMAL", "HARD" };
        Color[]  normCol = { new Color(0.1f, 0.5f, 0.1f), new Color(0.3f, 0.3f, 0.6f), new Color(0.6f, 0.1f, 0.1f) };
        Color[]  selCol  = { new Color(0.2f, 0.9f, 0.25f), new Color(0.4f, 0.5f, 1f), new Color(1f, 0.2f, 0.15f) };
        float[]  anchors = { 0.355f, 0.5f, 0.645f };

        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var ggo  = MakeChild($"Diff{diffs[i]}", canvasGO.transform);
            var gimg = ggo.AddComponent<Image>();
            diffBtns[idx] = gimg;
            bool selected = (int)GameSettings.Current == idx;
            gimg.color = selected ? selCol[idx] : normCol[idx];
            var gr = ggo.GetComponent<RectTransform>();
            gr.anchorMin        = new Vector2(anchors[i], 0.365f);
            gr.anchorMax        = new Vector2(anchors[i], 0.365f);
            gr.pivot            = new Vector2(0.5f, 0.5f);
            gr.anchoredPosition = Vector2.zero;
            gr.sizeDelta        = new Vector2(118f, 42f);
            var gbtn = ggo.AddComponent<Button>();
            gbtn.targetGraphic = gimg;
            gbtn.colors = new ColorBlock
            {
                normalColor      = selected ? selCol[idx] : normCol[idx],
                highlightedColor = selCol[idx],
                pressedColor     = normCol[idx],
                selectedColor    = selCol[idx],
                disabledColor    = Color.gray,
                colorMultiplier  = 1f, fadeDuration = 0.08f
            };
            gbtn.onClick.AddListener(() => OnDifficulty(idx, normCol, selCol));
            var lbl = MakeChild("Lbl", ggo.transform);
            var lt  = lbl.AddComponent<Text>();
            lt.text      = diffs[idx];
            lt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            lt.fontSize  = 18;
            lt.fontStyle = FontStyle.Bold;
            lt.color     = Color.white;
            lt.alignment = TextAnchor.MiddleCenter;
            Stretch(lbl.GetComponent<RectTransform>());
        }

        // Endless Mode toggle
        bool endless = GameSettings.EndlessMode;
        var endlessGO  = MakeChild("EndlessBtn", canvasGO.transform);
        endlessBtnImg  = endlessGO.AddComponent<Image>();
        endlessBtnImg.color = endless ? new Color(0.9f, 0.65f, 0.05f) : new Color(0.18f, 0.15f, 0.06f);
        var er = endlessGO.GetComponent<RectTransform>();
        er.anchorMin        = new Vector2(0.5f, 0.322f);
        er.anchorMax        = new Vector2(0.5f, 0.322f);
        er.pivot            = new Vector2(0.5f, 0.5f);
        er.anchoredPosition = Vector2.zero;
        er.sizeDelta        = new Vector2(280f, 38f);
        var eb = endlessGO.AddComponent<Button>();
        eb.targetGraphic = endlessBtnImg;
        eb.colors = new ColorBlock
        {
            normalColor      = endless ? new Color(0.9f, 0.65f, 0.05f) : new Color(0.18f, 0.15f, 0.06f),
            highlightedColor = new Color(1f, 0.82f, 0.15f),
            pressedColor     = new Color(0.55f, 0.4f, 0.03f),
            selectedColor    = endless ? new Color(0.9f, 0.65f, 0.05f) : new Color(0.18f, 0.15f, 0.06f),
            disabledColor    = Color.gray,
            colorMultiplier  = 1f, fadeDuration = 0.08f
        };
        eb.onClick.AddListener(OnEndlessToggle);
        var elbl = MakeChild("Lbl", endlessGO.transform);
        endlessLabel = elbl.AddComponent<Text>();
        endlessLabel.text      = endless ? "✓ ENDLESS MODE" : "ENDLESS MODE";
        endlessLabel.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        endlessLabel.fontSize  = 20;
        endlessLabel.fontStyle = FontStyle.Bold;
        endlessLabel.color     = Color.white;
        endlessLabel.alignment = TextAnchor.MiddleCenter;
        Stretch(elbl.GetComponent<RectTransform>());

        // Play button
        MakeButton("PlayBtn", canvasGO.transform,
            "PLAY",
            new Vector2(0.5f, 0.255f), new Vector2(280f, 64f),
            new Color(0.85f, 0.12f, 0.1f),
            new Color(1f, 0.25f, 0.2f),
            new Color(0.6f, 0.05f, 0.05f),
            OnPlay);

        // Quit button
        MakeButton("QuitBtn", canvasGO.transform,
            "QUIT",
            new Vector2(0.5f, 0.165f), new Vector2(280f, 64f),
            new Color(0.18f, 0.18f, 0.22f),
            new Color(0.28f, 0.28f, 0.34f),
            new Color(0.10f, 0.10f, 0.14f),
            OnQuit);

        // BGM mute toggle (top-right corner)
        bool muted = PlayerPrefs.GetInt("BGMMuted", 0) == 1;
        var muteGO = MakeChild("MuteBtn", canvasGO.transform);
        muteBtnImg = muteGO.AddComponent<Image>();
        muteBtnImg.color = muted ? new Color(0.3f, 0.1f, 0.1f) : new Color(0.1f, 0.2f, 0.1f);
        var mr = muteGO.GetComponent<RectTransform>();
        mr.anchorMin = new Vector2(1f, 1f); mr.anchorMax = new Vector2(1f, 1f);
        mr.pivot     = new Vector2(1f, 1f);
        mr.anchoredPosition = new Vector2(-20f, -20f);
        mr.sizeDelta = new Vector2(110f, 36f);
        var mbtn = muteGO.AddComponent<Button>();
        mbtn.targetGraphic = muteBtnImg;
        mbtn.colors = new ColorBlock {
            normalColor      = muted ? new Color(0.3f, 0.1f, 0.1f) : new Color(0.1f, 0.2f, 0.1f),
            highlightedColor = new Color(0.25f, 0.35f, 0.25f),
            pressedColor     = new Color(0.05f, 0.1f, 0.05f),
            selectedColor    = new Color(0.1f, 0.2f, 0.1f),
            disabledColor    = Color.gray, colorMultiplier = 1f, fadeDuration = 0.08f
        };
        mbtn.onClick.AddListener(OnMuteToggle);
        var mlGO = MakeChild("Lbl", muteGO.transform);
        muteLabel = mlGO.AddComponent<Text>();
        muteLabel.text      = muted ? "BGM: OFF" : "BGM: ON";
        muteLabel.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        muteLabel.fontSize  = 17;
        muteLabel.fontStyle = FontStyle.Bold;
        muteLabel.color     = Color.white;
        muteLabel.alignment = TextAnchor.MiddleCenter;
        Stretch(mlGO.GetComponent<RectTransform>());

        // Controls hint
        var hintGO  = MakeChild("Hint", canvasGO.transform);
        var hintTxt = hintGO.AddComponent<Text>();
        hintTxt.text      = "WASD  이동     Shift  대시     Space  공격     Q  회오리     E  지진슬램";
        hintTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hintTxt.fontSize  = 24;
        hintTxt.color     = new Color(0.5f, 0.5f, 0.5f);
        hintTxt.alignment = TextAnchor.MiddleCenter;
        var hintRect = hintGO.GetComponent<RectTransform>();
        hintRect.anchorMin        = new Vector2(0.5f, 0.12f);
        hintRect.anchorMax        = new Vector2(0.5f, 0.12f);
        hintRect.pivot            = new Vector2(0.5f, 0.5f);
        hintRect.anchoredPosition = Vector2.zero;
        hintRect.sizeDelta        = new Vector2(800f, 40f);
    }

    void MakeButton(string name, Transform parent,
        string label, Vector2 anchor, Vector2 size,
        Color normal, Color hover, Color pressed,
        UnityEngine.Events.UnityAction onClick)
    {
        var btnGO  = MakeChild(name, parent);
        var btnImg = btnGO.AddComponent<Image>();
        btnImg.color = normal;
        var btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.anchorMin        = anchor;
        btnRect.anchorMax        = anchor;
        btnRect.pivot            = new Vector2(0.5f, 0.5f);
        btnRect.anchoredPosition = Vector2.zero;
        btnRect.sizeDelta        = size;

        var btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        btn.colors = new ColorBlock
        {
            normalColor      = normal,
            highlightedColor = hover,
            pressedColor     = pressed,
            selectedColor    = normal,
            disabledColor    = new Color(0.5f, 0.5f, 0.5f),
            colorMultiplier  = 1f,
            fadeDuration     = 0.08f
        };
        btn.onClick.AddListener(onClick);

        var lblGO  = MakeChild("Label", btnGO.transform);
        var lblTxt = lblGO.AddComponent<Text>();
        lblTxt.text      = label;
        lblTxt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        lblTxt.fontSize  = 36;
        lblTxt.fontStyle = FontStyle.Bold;
        lblTxt.color     = Color.white;
        lblTxt.alignment = TextAnchor.MiddleCenter;
        Stretch(lblGO.GetComponent<RectTransform>());
    }

    void OnPlay() => SceneManager.LoadScene(GAME_SCENE);
    void OnQuit() => Application.Quit();

    void OnMuteToggle()
    {
        bool nowMuted = PlayerPrefs.GetInt("BGMMuted", 0) == 0;
        PlayerPrefs.SetInt("BGMMuted", nowMuted ? 1 : 0);
        AudioListener.volume = nowMuted ? 0f : 1f;
        muteBtnImg.color = nowMuted ? new Color(0.3f, 0.1f, 0.1f) : new Color(0.1f, 0.2f, 0.1f);
        muteLabel.text   = nowMuted ? "BGM: OFF" : "BGM: ON";
    }

    void OnEndlessToggle()
    {
        GameSettings.EndlessMode = !GameSettings.EndlessMode;
        bool active = GameSettings.EndlessMode;
        endlessBtnImg.color = active ? new Color(0.9f, 0.65f, 0.05f) : new Color(0.18f, 0.15f, 0.06f);
        endlessLabel.text   = active ? "✓ ENDLESS MODE" : "ENDLESS MODE";
    }

    void OnDifficulty(int idx, Color[] normCol, Color[] selCol)
    {
        GameSettings.Current = (GameSettings.Difficulty)idx;
        for (int i = 0; i < diffBtns.Length; i++)
            if (diffBtns[i] != null)
                diffBtns[i].color = (i == idx) ? selCol[i] : normCol[i];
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
