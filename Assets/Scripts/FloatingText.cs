using UnityEngine;
using UnityEngine.UI;

public class FloatingText : MonoBehaviour
{
    public static void Spawn(string text, Vector3 worldPos, Color color, float size = 52f)
    {
        var go = new GameObject("FloatTxt");
        go.transform.position   = worldPos + Vector3.up * 1.8f;
        go.transform.localScale = Vector3.one * 0.016f;

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var txtGO = new GameObject("T");
        txtGO.transform.SetParent(go.transform, false);
        var t = txtGO.AddComponent<Text>();
        t.text          = text;
        t.font          = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize      = (int)size;
        t.fontStyle     = FontStyle.Bold;
        t.color         = color;
        t.alignment     = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        var rt = txtGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(260f, 80f);

        var ft = go.AddComponent<FloatingText>();
        ft.textComp = t;
    }

    private Text  textComp;
    private float elapsed;
    private const float Duration = 1.1f;
    private const float Rise     = 1.6f;

    void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= Duration) { Destroy(gameObject); return; }

        transform.position += Vector3.up * (Rise * Time.deltaTime);

        // 카메라 방향으로 빌보드
        if (Camera.main != null)
            transform.rotation = Camera.main.transform.rotation;

        float t = elapsed / Duration;
        var c = textComp.color;
        c.a = 1f - Mathf.Pow(t, 1.5f);
        textComp.color = c;
    }
}
