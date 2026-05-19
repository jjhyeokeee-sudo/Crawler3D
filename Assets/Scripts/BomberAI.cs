using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class BomberAI : MonoBehaviour
{
    public float detectionRange  = 22f;
    public float explosionRadius = 3.5f;
    public int   explosionDamage = 40;
    public float fuseRange       = 1.8f;

    private NavMeshAgent agent;
    private Transform    player;
    private PlayerHealth playerHealth;
    private bool         isDead;
    private bool         exploded;
    private MeshRenderer mr;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.acceleration     = 22f;
        agent.angularSpeed     = 360f;
        agent.stoppingDistance = 0f;
        mr = GetComponent<MeshRenderer>();

        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player       = p.transform;
            playerHealth = p.GetComponent<PlayerHealth>();
        }
    }

    void Update()
    {
        if (isDead || player == null) return;
        float dist = Vector3.Distance(transform.position, player.position);

        if (dist <= detectionRange)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else
            agent.isStopped = true;

        // Orange-to-yellow pulsing blink – faster as it closes in
        if (mr != null)
        {
            float freq = Mathf.Lerp(3f, 14f, 1f - Mathf.Clamp01(dist / 10f));
            float t    = 0.5f + 0.5f * Mathf.Sin(Time.time * freq);
            Color col  = Color.Lerp(new Color(1f, 0.2f, 0f), new Color(1f, 0.92f, 0.05f), t);
            var mpb    = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", col);
            mr.SetPropertyBlock(mpb);
        }

        if (!exploded && dist <= fuseRange)
            DoExplode();
    }

    void DoExplode()
    {
        if (exploded || isDead) return;
        exploded = true;
        isDead   = true;
        agent.isStopped = true;

        Vector3 pos = transform.position;

        if (player != null && playerHealth != null)
        {
            float dx   = player.position.x - pos.x;
            float dz   = player.position.z - pos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist <= explosionRadius && !playerHealth.IsInvincible)
            {
                Vector3 dir = new Vector3(dx, 0f, dz).normalized;
                playerHealth.TakeDamage(explosionDamage, dir, gameObject.name);
            }
        }

        DeathRingFX.Spawn(pos,                    new Color(1f, 0.45f, 0.05f), explosionRadius);
        DeathRingFX.Spawn(pos + Vector3.up * 0.5f, new Color(1f, 0.85f, 0.1f), explosionRadius * 0.6f);
        CameraShake.Instance?.Shake(0.65f, 0.5f);
        FloatingText.Spawn("BOOM!", pos + Vector3.up * 2.5f, new Color(1f, 0.4f, 0.05f), 76f);

        for (int i = 0; i < 8; i++)
        {
            var go  = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BomberParticle";
            go.transform.position   = pos + Vector3.up * 0.8f;
            go.transform.localScale = Vector3.one * Random.Range(0.1f, 0.26f);
            Destroy(go.GetComponent<Collider>());
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", Random.value < 0.5f
                ? new Color(1f, 0.35f, 0.05f)
                : new Color(1f, 0.88f, 0.08f));
            go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = true;
            Vector3 d = Random.onUnitSphere;
            d.y = Mathf.Abs(d.y) * 0.5f + 0.3f;
            rb.AddForce(d.normalized * Random.Range(6f, 14f), ForceMode.Impulse);
            Destroy(go, 0.65f);
        }

        AudioManager.Instance?.PlayExplosion();

        if (mr != null) mr.enabled = false;
        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;
        Destroy(gameObject, 0.3f);
    }

    public void Stagger() { }

    public void ApplyKnockback(Vector3 dir, float force)
    {
        if (isDead) return;
        StartCoroutine(KnockbackCoroutine(dir, force));
    }

    IEnumerator KnockbackCoroutine(Vector3 dir, float force)
    {
        agent.isStopped = true;
        agent.enabled   = false;
        float elapsed   = 0f;
        const float dur = 0.22f;
        while (elapsed < dur)
        {
            float speed = Mathf.Lerp(force, 0f, elapsed / dur);
            transform.position += dir * speed * Time.deltaTime;
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (!isDead)
        {
            agent.enabled   = true;
            agent.isStopped = false;
        }
    }

    public void Die()
    {
        if (!exploded && !isDead)
            DoExplode();
        else if (!isDead)
        {
            isDead = true;
            Destroy(gameObject, 0.3f);
        }
    }

    void OnLowHealth()
    {
        if (!exploded && !isDead) DoExplode();
    }
}
