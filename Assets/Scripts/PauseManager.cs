using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }
    public bool IsPaused { get; private set; }

    private GameObject overlay;
    private Text        statsText;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        BuildUI();
    }

    void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
        if (GameManager.IsGameEnded) return;
        Toggle();
    }

    public void Toggle()
    {
        IsPaused = !IsPaused;
        Time.timeScale = IsPaused ? 0f : 1f;
        overlay.SetActive(IsPaused);
        if (IsPaused) UpdateStats();
    }

    void UpdateStats()
    {
        if (statsText == null) return;
        var p = GameObject.FindWithTag("Player");
        int hp       = p != null ? p.GetComponent<PlayerHealth>()?.currentHealth ?? 0 : 0;
        int maxHp    = p != null ? p.GetComponent<PlayerHealth>()?.maxHealth     ?? 0 : 0;
        int atk      = p != null ? p.GetComponent<PlayerAttack>()?.attackDamage  ?? 0 : 0;
        float spd    = p != null ? p.GetComponent<PlayerController>()?.moveSpeed ?? 0 : 0;
        int lv       = PlayerProgression.Instance?.Level       ?? 1;
        int kills    = ScoreManager.Instance?.TotalKills        ?? 0;
        int score    = ScoreManager.Instance?.Score             ?? 0;
        int wave     = EnemySpawner.Instance?.CurrentWave       ?? 0;
        int maxCombo = ScoreManager.Instance?.MaxCombo          ?? 0;
        int dmgDealt = ScoreManager.Instance?.TotalDamageDealt  ?? 0;
        string mode  = GameSettings.EndlessMode ? " [ENDLESS]" : "";
        statsText.text = $"Lv.{lv}  |  HP {hp}/{maxHp}  |  ATK {atk}  |  SPD {spd:F1}\n" +
                         $"Wave {wave}{mode}  |  Kills {kills}  |  Score {score:N0}\n" +
                         $"Max Combo {maxCombo}x  |  Dmg Dealt {dmgDealt:N0}";
    }

    void Resume()    { Toggle(); }
    void Restart()   { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    void ToMainMenu(){ Time.timeScale = 1f; SceneManager.LoadScene("MainMenu"); }

    void BuildUI()
    {
        var cgo = new GameObject("Pause_Canvas");
        cgo.transform.SetParent(transform, false);
        var cv = cgo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 250;
        var sc = cgo.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        overlay = cgo;

        // Backdrop
        var bg = Child("BG", cgo.transform);
        bg.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
        Stretch(bg.GetComponent<RectTransform>());

        // Title
        var title = Child("Title", cgo.transform);
        var txt = title.AddComponent<Text>();
        txt.text = "PAUSED"; txt.font = Builtin(); txt.fontSize = 90;
        txt.fontStyle = FontStyle.Bold; txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;
        Place(title.GetComponent<RectTransform>(), 0.5f, 0.62f, 600f, 120f);

        MakeBtn("Resume",    0.47f, Resume,    new Color(0.15f, 0.55f, 0.15f), new Color(0.2f, 0.75f, 0.2f), cgo.transform);
        MakeBtn("Restart",   0.37f, Restart,   new Color(0.6f, 0.4f, 0.05f),  new Color(0.8f, 0.6f, 0.1f),  cgo.transform);
        MakeBtn("Main Menu", 0.27f, ToMainMenu, new Color(0.18f, 0.18f, 0.22f), new Color(0.3f, 0.3f, 0.36f), cgo.transform);

        // Stats panel
        var statsPanel = Child("StatsPanel", cgo.transform);
        var spImg      = statsPanel.AddComponent<Image>();
        spImg.color    = new Color(0f, 0f, 0f, 0.5f);
        var spr = statsPanel.GetComponent<RectTransform>();
        spr.anchorMin = new Vector2(0.5f, 0.14f);
        spr.anchorMax = new Vector2(0.5f, 0.14f);
        spr.pivot     = new Vector2(0.5f, 0.5f);
        spr.anchoredPosition = Vector2.zero;
        spr.sizeDelta = new Vector2(640f, 96f);

        var statsTxtGO = Child("StatsText", statsPanel.transform);
        statsText      = statsTxtGO.AddComponent<Text>();
        statsText.font      = Builtin();
        statsText.fontSize  = 20;
        statsText.color     = new Color(0.85f, 0.85f, 0.85f);
        statsText.alignment = TextAnchor.MiddleCenter;
        statsText.text      = "";
        Stretch(statsTxtGO.GetComponent<RectTransform>());

        // Controls hint
        var hintGO = Child("Controls", cgo.transform);
        var ht     = hintGO.AddComponent<Text>();
        ht.text      = "WASD 이동  |  Shift 대시  |  Space 공격 (꾹 누르면 차징)  |  Q 에너지탄 (꾹 누르면 강화)  |  E 지진슬램  |  ESC 일시정지";
        ht.font      = Builtin();
        ht.fontSize  = 18;
        ht.color     = new Color(0.5f, 0.5f, 0.5f);
        ht.alignment = TextAnchor.MiddleCenter;
        var hr = hintGO.GetComponent<RectTransform>();
        hr.anchorMin = new Vector2(0.5f, 0.07f);
        hr.anchorMax = new Vector2(0.5f, 0.07f);
        hr.pivot     = new Vector2(0.5f, 0.5f);
        hr.anchoredPosition = Vector2.zero;
        hr.sizeDelta = new Vector2(1000f, 36f);

        overlay.SetActive(false);
    }

    void MakeBtn(string label, float anchorY, UnityEngine.Events.UnityAction cb,
                 Color normal, Color hover, Transform parent)
    {
        var go = Child(label + "Btn", parent);
        var img = go.AddComponent<Image>();
        img.color = normal;
        Place(go.GetComponent<RectTransform>(), 0.5f, anchorY, 280f, 64f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = new ColorBlock {
            normalColor      = normal,
            highlightedColor = hover,
            pressedColor     = normal * 0.7f,
            selectedColor    = normal,
            disabledColor    = new Color(0.5f, 0.5f, 0.5f),
            colorMultiplier  = 1f,
            fadeDuration     = 0.08f
        };
        btn.onClick.AddListener(cb);

        var lbl = Child("L", go.transform);
        var lt = lbl.AddComponent<Text>();
        lt.text = label; lt.font = Builtin(); lt.fontSize = 32;
        lt.fontStyle = FontStyle.Bold; lt.color = Color.white;
        lt.alignment = TextAnchor.MiddleCenter;
        Stretch(lbl.GetComponent<RectTransform>());
    }

    static GameObject Child(string n, Transform p) { var g = new GameObject(n); g.transform.SetParent(p, false); return g; }
    static Font Builtin() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    static void Place(RectTransform r, float ax, float ay, float w, float h) {
        r.anchorMin = r.anchorMax = new Vector2(ax, ay);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = Vector2.zero;
        r.sizeDelta = new Vector2(w, h);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        new GameObject("PauseManager").AddComponent<PauseManager>();
    }
}
