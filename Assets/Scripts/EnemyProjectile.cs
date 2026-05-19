using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    public int     damage          = 15;
    public float   speed           = 9f;
    public float   lifetime        = 5f;
    public float   homingStrength  = 0f;
    public Transform homingTarget  = null;
    public bool    skipAutoTrail   = false;
    public string  source          = "Ranged Enemy";

    private Vector3 dir;

    public void Init(Vector3 direction) { dir = direction.normalized; }

    void Start()
    {
        Destroy(gameObject, lifetime);
        if (skipAutoTrail) return;
        var trail = gameObject.AddComponent<TrailRenderer>();
        trail.time       = 0.22f;
        trail.startWidth = 0.14f;
        trail.endWidth   = 0.01f;
        trail.material   = new Material(Shader.Find("Sprites/Default"));
        trail.startColor = new Color(0.85f, 0.2f, 1f, 0.9f);
        trail.endColor   = new Color(0.85f, 0.2f, 1f, 0f);
        trail.shadowCastingMode        = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows           = false;
        trail.generateLightingData     = false;
    }

    void Update()
    {
        if (homingStrength > 0f && homingTarget != null)
        {
            Vector3 toTarget = (homingTarget.position + Vector3.up * 0.9f - transform.position).normalized;
            dir = Vector3.Slerp(dir, toTarget, homingStrength * Time.deltaTime).normalized;
        }
        transform.position += dir * speed * Time.deltaTime;
    }

    void OnTriggerEnter(Collider other)
    {
        var ph = other.GetComponent<PlayerHealth>()
              ?? other.GetComponentInParent<PlayerHealth>();
        if (ph == null) return;
        ph.TakeDamage(damage, dir, source);
        SpawnHitBurst(transform.position);
        Destroy(gameObject);
    }

    static void SpawnHitBurst(Vector3 pos)
    {
        for (int i = 0; i < 5; i++)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "ProjHit";
            p.transform.position   = pos;
            p.transform.localScale = Vector3.one * Random.Range(0.06f, 0.13f);
            Destroy(p.GetComponent<Collider>());

            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", new Color(0.85f, 0.2f, 1f));
            p.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

            var rb = p.AddComponent<Rigidbody>();
            rb.AddForce(Random.onUnitSphere * Random.Range(3f, 6f), ForceMode.Impulse);
            Destroy(p, 0.35f);
        }
    }
}
