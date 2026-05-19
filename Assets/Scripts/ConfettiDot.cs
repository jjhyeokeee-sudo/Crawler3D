using UnityEngine;

public class ConfettiDot : MonoBehaviour
{
    public Vector3 vel;
    private float elapsed;
    private MeshRenderer mr;
    private MaterialPropertyBlock mpb;
    const float Lifetime = 1.4f;
    const float Gravity  = -12f;

    void Start()
    {
        mr  = GetComponent<MeshRenderer>();
        mpb = new MaterialPropertyBlock();
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= Lifetime) { Destroy(gameObject); return; }

        vel.y += Gravity * Time.deltaTime;
        transform.position += vel * Time.deltaTime;
        transform.Rotate(vel.normalized * 360f * Time.deltaTime, Space.World);

        float t = elapsed / Lifetime;
        mr.GetPropertyBlock(mpb);
        var c = mpb.GetColor("_BaseColor");
        c.a = 1f - t;
        mpb.SetColor("_BaseColor", c);
        mr.SetPropertyBlock(mpb);
    }
}
