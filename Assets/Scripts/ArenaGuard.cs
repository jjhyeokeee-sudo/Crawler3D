using UnityEngine;
using UnityEngine.UI;

public class ArenaGuard : MonoBehaviour
{
    const float WarnRadius  = 17f;
    const float PushRadius  = 21f;
    const float PushForce   = 8f;

    private Transform player;
    private Image     warnOverlay;
    private Text      warnText;
    private float     warnAlpha;
    private bool      warnAchTriggered;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p == null) return;
        player = p.transform;
        BuildUI();
    }

    void BuildUI()
    {
        var cgo = new GameObject("ArenaWarn_Canvas");
        cgo.transform.SetParent(transform, false);
        var cv = cgo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 130;
        var sc = cgo.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;

        var ogo = new GameObject("WarnOverlay");
        ogo.transform.SetParent(cgo.transform, false);
        warnOverlay = ogo.AddComponent<Image>();
        warnOverlay.color = new Color(1f, 0.3f, 0f, 0f);
        warnOverlay.raycastTarget = false;
        var or_ = ogo.GetComponent<RectTransform>();
        or_.anchorMin = Vector2.zero; or_.anchorMax = Vector2.one;
        or_.offsetMin = Vector2.zero; or_.offsetMax = Vector2.zero;

        var tgo = new GameObject("WarnText");
        tgo.transform.SetParent(cgo.transform, false);
        warnText = tgo.AddComponent<Text>();
        warnText.text = "RETURN TO ARENA";
        warnText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        warnText.fontSize  = 52;
        warnText.fontStyle = FontStyle.Bold;
        warnText.color     = new Color(1f, 0.35f, 0.05f, 0f);
        warnText.alignment = TextAnchor.MiddleCenter;
        warnText.raycastTarget = false;
        var tr = tgo.GetComponent<RectTransform>();
        tr.anchorMin = new Vector2(0.5f, 0.72f); tr.anchorMax = new Vector2(0.5f, 0.72f);
        tr.pivot     = new Vector2(0.5f, 0.5f);
        tr.anchoredPosition = Vector2.zero;
        tr.sizeDelta = new Vector2(700f, 80f);
    }

    void Update()
    {
        if (player == null || warnOverlay == null) return;

        float dist = new Vector2(player.position.x, player.position.z).magnitude;
        bool  warn = dist > WarnRadius;
        if (warn && !warnAchTriggered)
        {
            warnAchTriggered = true;
            AchievementManager.Instance?.OnArenaWarning();
        }

        float target = warn ? 0.12f + 0.08f * Mathf.Sin(Time.time * 5f) : 0f;
        warnAlpha = Mathf.Lerp(warnAlpha, target, Time.deltaTime * 8f);

        warnOverlay.color = new Color(1f, 0.3f, 0f, warnAlpha);
        if (warnText != null) warnText.color = new Color(1f, 0.35f, 0.05f, warnAlpha * 2.5f);

        // Gently push player back when past PushRadius
        if (dist > PushRadius)
        {
            var ctrl = player.GetComponent<CharacterController>();
            if (ctrl != null)
            {
                Vector3 inward = -new Vector3(player.position.x, 0f, player.position.z).normalized;
                ctrl.Move(inward * PushForce * Time.deltaTime);
            }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindObjectOfType<ArenaGuard>() != null) return;
        new GameObject("ArenaGuard").AddComponent<ArenaGuard>();
    }
}
