using UnityEngine;

public class DeathRingFX : MonoBehaviour
{
    public static void Spawn(Vector3 pos, Color color, float maxRadius = 2.5f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "DeathRing";
        go.transform.position = pos + Vector3.up * 0.08f;
        Destroy(go.GetComponent<Collider>());
        var fx = go.AddComponent<DeathRingFX>();
        fx.ringColor = color;
        fx.maxRadius = maxRadius;
    }

    public Color ringColor = Color.red;
    public float maxRadius = 2.5f;

    private float             elapsed;
    private MeshRenderer      mr;
    private MaterialPropertyBlock mpb;
    const float Duration = 0.55f;

    void Start()
    {
        mr  = GetComponent<MeshRenderer>();
        mpb = new MaterialPropertyBlock();
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= Duration) { Destroy(gameObject); return; }

        float t      = elapsed / Duration;
        float radius = Mathf.Lerp(0.15f, maxRadius, Mathf.Pow(t, 0.5f));
        transform.localScale = new Vector3(radius * 2f, 0.015f, radius * 2f);

        var c = ringColor;
        c.a = 1f - Mathf.Pow(t, 1.2f);
        mpb.SetColor("_BaseColor", c);
        mr.SetPropertyBlock(mpb);
    }
}
