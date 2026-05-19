using UnityEngine;

public class FlameFlicker : MonoBehaviour
{
    private Transform      flame;
    private MeshRenderer   flameMR;
    private Light          pointLight;
    private MaterialPropertyBlock mpb;
    private float          offset;

    void Start()
    {
        flame   = transform.Find("Flame");
        if (flame != null) flameMR = flame.GetComponent<MeshRenderer>();
        mpb    = new MaterialPropertyBlock();
        offset = Random.Range(0f, Mathf.PI * 2f);

        // Add a dynamic point light for atmosphere
        var lightGO = new GameObject("FlameLight");
        lightGO.transform.SetParent(transform, false);
        lightGO.transform.localPosition = flame != null
            ? flame.localPosition + Vector3.up * 0.3f
            : Vector3.up * 1.5f;
        pointLight              = lightGO.AddComponent<Light>();
        pointLight.type         = LightType.Point;
        pointLight.color        = new Color(1f, 0.55f, 0.1f);
        pointLight.range        = 5f;
        pointLight.intensity    = 1.2f;
        pointLight.shadows      = LightShadows.None;
    }

    void Update()
    {
        if (flame == null) return;
        float t    = Time.time * 4f + offset;
        float flicker = 0.85f + 0.15f * Mathf.Sin(t) + 0.08f * Mathf.Sin(t * 2.3f);
        flame.localScale = new Vector3(2f * flicker, 2f * (flicker + 0.1f), 2f * flicker);

        if (flameMR != null)
        {
            float bright = flicker * 2f;
            mpb.SetColor("_EmissionColor", new Color(bright, bright * 0.4f, 0f));
            flameMR.SetPropertyBlock(mpb);
        }

        if (pointLight != null)
            pointLight.intensity = flicker * 1.4f;
    }
}
