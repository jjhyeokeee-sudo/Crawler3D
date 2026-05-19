using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class SkillTreeUI : MonoBehaviour
{
    public static SkillTreeUI Instance { get; private set; }

    bool isOpen;

    Canvas        canvas;
    GameObject    panel;
    Text          pointsText;
    Text          tooltipName;
    Text          tooltipDesc;
    GameObject    tooltipPanel;
    Text          resetBtnText;

    Dictionary<string, GameObject> nodeObjects = new();
    List<GameObject>               lines       = new();

    static Texture2D circleTexture;
    static Texture2D lineTexture;

    const float TreeScale  = 1f;
    const float NodeRadius = 26f;
    const float NotableRadius = 34f;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        MakeTextures();
        BuildUI();
        SetVisible(false);
        SkillTreeManager.OnTreeChanged += RefreshNodes;
        PlayerHealth.OnDeath += OnGameEnd;
    }

    void OnDestroy()
    {
        SkillTreeManager.OnTreeChanged -= RefreshNodes;
        PlayerHealth.OnDeath -= OnGameEnd;
    }

    void OnGameEnd()
    {
        if (isOpen)
        {
            isOpen = false;
            panel.SetActive(false);
            // Time.timeScale은 GameManager가 처리하므로 건드리지 않음
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            Toggle();
    }

    void Toggle()
    {
        if (GameManager.IsGameEnded)
        {
            if (isOpen) OnGameEnd();
            return;
        }
        SetVisible(!isOpen);
    }

    void SetVisible(bool v)
    {
        isOpen = v;
        panel.SetActive(v);
        if (!GameManager.IsGameEnded)
            Time.timeScale = v ? 0f : 1f;
        if (v) RefreshNodes();
    }

    // ── Texture generation ────────────────────────────────────────────────────

    static void MakeTextures()
    {
        if (circleTexture == null)
        {
            int size = 64;
            circleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f - 1f;
            Vector2 c = Vector2.one * (size * 0.5f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    float a = Mathf.Clamp01((r - d) / 1.5f);
                    circleTexture.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            circleTexture.Apply();
        }

        if (lineTexture == null)
        {
            lineTexture = new Texture2D(1, 1);
            lineTexture.SetPixel(0, 0, Color.white);
            lineTexture.Apply();
        }
    }

    // ── UI construction ───────────────────────────────────────────────────────

    void BuildUI()
    {
        // Canvas
        var canvasGO = new GameObject("SkillTreeCanvas");
        DontDestroyOnLoad(canvasGO);
        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var cs = canvasGO.AddComponent<CanvasScaler>();
        cs.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        // EventSystem (if missing)
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
            DontDestroyOnLoad(es);
        }

        // Background panel
        panel = MakeImage(canvasGO, "STPanel", new Color(0f, 0f, 0f, 0.88f));
        Stretch(panel.GetComponent<RectTransform>());

        // Title
        var title = MakeText(panel, "SKILL TREE", 42, Color.white, FontStyle.Bold);
        var titleRT = title.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.5f, 1f);
        titleRT.anchorMax = new Vector2(0.5f, 1f);
        titleRT.pivot     = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector2(0, -24);
        titleRT.sizeDelta = new Vector2(400, 60);

        // Points counter
        var ptGO = MakeText(panel, "...", 28, new Color(0.9f, 0.85f, 0.3f), FontStyle.Bold);
        pointsText = ptGO.GetComponent<Text>();
        var ptRT = ptGO.GetComponent<RectTransform>();
        ptRT.anchorMin = new Vector2(0.5f, 1f);
        ptRT.anchorMax = new Vector2(0.5f, 1f);
        ptRT.pivot     = new Vector2(0.5f, 1f);
        ptRT.anchoredPosition = new Vector2(0, -76);
        ptRT.sizeDelta = new Vector2(400, 40);

        // Tab hint
        var hint = MakeText(panel, "[TAB] 닫기    [RESET] 초기화", 20, new Color(0.6f, 0.6f, 0.6f));
        var hintRT = hint.GetComponent<RectTransform>();
        hintRT.anchorMin = new Vector2(0.5f, 0f);
        hintRT.anchorMax = new Vector2(0.5f, 0f);
        hintRT.pivot     = new Vector2(0.5f, 0f);
        hintRT.anchoredPosition = new Vector2(0, 18);
        hintRT.sizeDelta = new Vector2(500, 30);

        // Reset button
        var resetGO = new GameObject("ResetBtn");
        resetGO.transform.SetParent(panel.transform, false);
        var resetBtn = resetGO.AddComponent<Button>();
        var resetImg = resetGO.AddComponent<Image>();
        resetImg.color = new Color(0.6f, 0.15f, 0.15f, 0.9f);
        var resetRT = resetGO.GetComponent<RectTransform>();
        resetRT.anchorMin = new Vector2(1f, 0f);
        resetRT.anchorMax = new Vector2(1f, 0f);
        resetRT.pivot     = new Vector2(1f, 0f);
        resetRT.anchoredPosition = new Vector2(-24, 18);
        resetRT.sizeDelta = new Vector2(140, 40);
        var resetLbl = MakeText(resetGO, "초기화", 22, Color.white, FontStyle.Bold);
        Stretch(resetLbl.GetComponent<RectTransform>());
        resetBtn.onClick.AddListener(() => SkillTreeManager.Instance?.ResetTree());

        // Tooltip panel
        tooltipPanel = MakeImage(panel, new Color(0.08f, 0.08f, 0.18f, 0.95f));
        var ttpRT = tooltipPanel.GetComponent<RectTransform>();
        ttpRT.anchorMin = new Vector2(0f, 0f);
        ttpRT.anchorMax = new Vector2(0f, 0f);
        ttpRT.pivot     = new Vector2(0f, 0f);
        ttpRT.sizeDelta = new Vector2(280, 100);
        ttpRT.anchoredPosition = new Vector2(24, 60);

        tooltipName = MakeText(tooltipPanel, "", 22, Color.white, FontStyle.Bold).GetComponent<Text>();
        var tnRT = tooltipName.GetComponent<RectTransform>();
        tnRT.anchorMin = new Vector2(0f, 1f); tnRT.anchorMax = new Vector2(1f, 1f);
        tnRT.pivot = new Vector2(0.5f, 1f);
        tnRT.anchoredPosition = new Vector2(0, -8);
        tnRT.sizeDelta = new Vector2(0, 30);

        tooltipDesc = MakeText(tooltipPanel, "", 18, new Color(0.8f, 0.8f, 0.8f)).GetComponent<Text>();
        var tdRT = tooltipDesc.GetComponent<RectTransform>();
        tdRT.anchorMin = new Vector2(0f, 0f); tdRT.anchorMax = new Vector2(1f, 1f);
        tdRT.pivot = new Vector2(0.5f, 0.5f);
        tdRT.offsetMin = new Vector2(8, 8); tdRT.offsetMax = new Vector2(-8, -40);

        tooltipPanel.SetActive(false);

        // Tree root container (centered)
        var treeGO = new GameObject("TreeContainer");
        treeGO.transform.SetParent(panel.transform, false);
        var treeRT = treeGO.AddComponent<RectTransform>();
        treeRT.anchorMin = new Vector2(0.5f, 0.5f);
        treeRT.anchorMax = new Vector2(0.5f, 0.5f);
        treeRT.pivot     = new Vector2(0.5f, 0.5f);
        treeRT.anchoredPosition = new Vector2(0, -20);
        treeRT.sizeDelta = new Vector2(0, 0);

        // Lines first (under nodes)
        BuildLines(treeGO);
        // Nodes on top
        BuildNodeButtons(treeGO);
    }

    void BuildLines(GameObject parent)
    {
        foreach (var go in lines) if (go != null) Destroy(go);
        lines.Clear();

        if (SkillTreeManager.Instance == null) return;

        var drawn = new HashSet<string>();
        foreach (var node in SkillTreeManager.Instance.AllNodes)
        {
            foreach (var pre in node.prerequisites)
            {
                string key = pre + ">" + node.id;
                if (drawn.Contains(key)) continue;
                drawn.Add(key);

                SkillNode other = null;
                foreach (var n in SkillTreeManager.Instance.AllNodes) if (n.id == pre) { other = n; break; }
                if (other == null) continue;

                var lineGO = new GameObject("Line_" + key);
                lineGO.transform.SetParent(parent.transform, false);
                var img = lineGO.AddComponent<RawImage>();
                img.texture = lineTexture;
                img.color   = new Color(0.35f, 0.35f, 0.45f, 0.7f);

                Vector2 a = node.uiPos;
                Vector2 b = other.uiPos;
                Vector2 dir = a - b;
                float dist  = dir.magnitude;

                var rt = lineGO.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot     = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(dist, 3f);
                rt.anchoredPosition = (a + b) * 0.5f;
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                lines.Add(lineGO);
            }
        }
    }

    void BuildNodeButtons(GameObject parent)
    {
        foreach (var kv in nodeObjects) if (kv.Value != null) Destroy(kv.Value);
        nodeObjects.Clear();

        if (SkillTreeManager.Instance == null) return;

        foreach (var node in SkillTreeManager.Instance.AllNodes)
        {
            float r = node.isNotable ? NotableRadius : (node.id == "root" ? 30f : NodeRadius);

            var go = new GameObject("Node_" + node.id);
            go.transform.SetParent(parent.transform, false);

            var img = go.AddComponent<Image>();
            img.sprite = Sprite.Create(circleTexture,
                                       new Rect(0, 0, circleTexture.width, circleTexture.height),
                                       Vector2.one * 0.5f);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot     = Vector2.one * 0.5f;
            rt.sizeDelta = Vector2.one * (r * 2f);
            rt.anchoredPosition = node.uiPos;

            var btn = go.AddComponent<Button>();
            var captured = node;
            btn.onClick.AddListener(() =>
            {
                if (SkillTreeManager.Instance.TryActivate(captured.id))
                    AudioManager.Instance?.PlayLevelUp();
            });

            // Tooltip events
            var et = go.AddComponent<EventTrigger>();
            var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener(_ => ShowTooltip(captured));
            et.triggers.Add(enterEntry);
            var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exitEntry.callback.AddListener(_ => tooltipPanel.SetActive(false));
            et.triggers.Add(exitEntry);

            // Label
            var lbl = MakeText(go, node.id == "root" ? "○" : (node.isNotable ? "★" : "●"),
                               node.isNotable ? 22 : 16, Color.white, FontStyle.Bold);
            Stretch(lbl.GetComponent<RectTransform>());

            nodeObjects[node.id] = go;
        }
    }

    void ShowTooltip(SkillNode node)
    {
        if (node.id == "root") { tooltipPanel.SetActive(false); return; }
        tooltipName.text = node.displayName;

        var sb = new System.Text.StringBuilder(node.description);
        bool canActivate = SkillTreeManager.Instance.CanActivate(node.id);
        bool isActive    = SkillTreeManager.Instance.IsActive(node.id);

        if (isActive)
            sb.Append("\n<color=#44ff88>[ 활성화됨 ]</color>");
        else if (canActivate)
            sb.Append($"\n<color=#ffee44>[ 클릭하여 활성화 | 비용: {node.cost}pt ]</color>");
        else
            sb.Append($"\n<color=#ff6644>[ 잠금 ]</color>");

        tooltipDesc.text = sb.ToString();
        tooltipDesc.supportRichText = true;

        // Resize tooltip
        float h = 55f + tooltipDesc.preferredHeight;
        tooltipPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(280, Mathf.Max(h, 80));
        tooltipPanel.SetActive(true);
    }

    void RefreshNodes()
    {
        if (pointsText != null && SkillTreeManager.Instance != null)
            pointsText.text = $"스킬 포인트: {SkillTreeManager.Instance.SkillPoints}";

        foreach (var kv in nodeObjects)
        {
            if (kv.Value == null) continue;
            var img  = kv.Value.GetComponent<Image>();
            if (img == null) continue;
            img.color = GetNodeColor(kv.Key);
        }

        // Refresh line colors
        // (lines are static visual, no color update needed)
    }

    Color GetNodeColor(string id)
    {
        if (SkillTreeManager.Instance == null) return Color.grey;
        bool active   = SkillTreeManager.Instance.IsActive(id);
        bool canDo    = SkillTreeManager.Instance.CanActivate(id);
        SkillNode node = null;
        foreach (var n in SkillTreeManager.Instance.AllNodes) if (n.id == id) { node = n; break; }
        if (node == null) return Color.grey;

        Color branch = BranchColor(node.branch);

        if (active)  return branch;
        if (canDo)   return Color.Lerp(branch, Color.grey, 0.55f);
        return new Color(0.18f, 0.18f, 0.22f, 1f);
    }

    static Color BranchColor(NodeBranch b) => b switch
    {
        NodeBranch.Root      => new Color(1f, 1f, 1f),
        NodeBranch.Strength  => new Color(1f, 0.45f, 0.1f),
        NodeBranch.Fire      => new Color(1f, 0.2f, 0.05f),
        NodeBranch.Agility   => new Color(0.1f, 0.9f, 0.85f),
        NodeBranch.Lightning => new Color(1f, 0.95f, 0.1f),
        NodeBranch.Magic     => new Color(0.7f, 0.2f, 1f),
        NodeBranch.Water     => new Color(0.15f, 0.55f, 1f),
        NodeBranch.Luck      => new Color(1f, 0.85f, 0.1f),
        NodeBranch.Dark      => new Color(0.45f, 0.1f, 0.7f),
        NodeBranch.Cross     => new Color(0.75f, 0.75f, 0.75f),
        _                    => Color.white
    };

    // ── UI helpers ────────────────────────────────────────────────────────────

    static GameObject MakeImage(GameObject parent, Color col)
    {
        var go  = new GameObject("Img");
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<Image>().color = col;
        return go;
    }

    static GameObject MakeImage(GameObject parent, string name, Color col)
    {
        var go = MakeImage(parent, col);
        go.name = name;
        return go;
    }

    static GameObject MakeText(GameObject parent, string txt, int size, Color col,
                               FontStyle style = FontStyle.Normal)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent.transform, false);
        var t = go.AddComponent<Text>();
        t.text      = txt;
        t.fontSize  = size;
        t.color     = col;
        t.fontStyle = style;
        t.alignment = TextAnchor.MiddleCenter;
        t.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        new GameObject("SkillTreeUI").AddComponent<SkillTreeUI>();
    }
}
