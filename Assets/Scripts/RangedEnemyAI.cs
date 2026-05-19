using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class RangedEnemyAI : MonoBehaviour
{
    [Header("Detection")]
    public float detectionRange = 16f;
    public float shootRange     = 11f;
    public float preferredDist  = 7f;

    [Header("Attack")]
    public float shootCooldown   = 2.8f;
    public int   shootDamage     = 15;
    public float projectileSpeed = 9f;

    private NavMeshAgent agent;
    private Transform    player;
    private float        shootTimer;
    private float        repositionTimer;
    private bool         isDead;
    private LineRenderer aimLine;
    private Vector3      prevPlayerPos;
    private Vector3      playerVelocity;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.acceleration     = 12f;
        agent.angularSpeed     = 200f;
        agent.stoppingDistance = preferredDist - 0.5f;

        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { player = p.transform; prevPlayerPos = p.transform.position; }

        shootTimer = Random.Range(0.5f, shootCooldown);

        // Aim laser line renderer
        var go = new GameObject("AimLine");
        go.transform.SetParent(transform, false);
        aimLine              = go.AddComponent<LineRenderer>();
        aimLine.material     = new Material(Shader.Find("Sprites/Default"));
        aimLine.startWidth   = 0.04f;
        aimLine.endWidth     = 0.01f;
        aimLine.useWorldSpace = true;
        aimLine.positionCount = 2;
        aimLine.enabled      = false;
        aimLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        if (isDead || player == null) return;
        playerVelocity = (player.position - prevPlayerPos) / Time.deltaTime;
        prevPlayerPos  = player.position;

        float dist = Vector3.Distance(transform.position, player.position);
        if (shootTimer > 0f) shootTimer -= Time.deltaTime;

        if (dist <= shootRange)
        {
            FacePlayer();

            if (dist < preferredDist - 1.5f)
            {
                // Back away with a strafe component to be harder to catch
                Vector3 away   = (transform.position - player.position).normalized;
                Vector3 strafe = Vector3.Cross(away, Vector3.up) * (Mathf.Sin(Time.time * 2.2f) >= 0f ? 1f : -1f);
                Vector3 dir    = (away + strafe * 0.65f).normalized;
                NavMeshHit hitEsc;
                if (NavMesh.SamplePosition(transform.position + dir * 3f, out hitEsc, 4f, NavMesh.AllAreas))
                    agent.SetDestination(hitEsc.position);
                agent.isStopped = false;
                repositionTimer = 0f;
            }
            else
            {
                // Periodically reposition laterally to a flanking spot
                repositionTimer -= Time.deltaTime;
                if (repositionTimer <= 0f)
                {
                    repositionTimer = Random.Range(2.5f, 4.5f);
                    Vector3 toPlayer = (player.position - transform.position).normalized;
                    Vector3 lateral  = Vector3.Cross(toPlayer, Vector3.up) * (Random.value > 0.5f ? 1f : -1f);
                    Vector3 target   = transform.position + lateral * Random.Range(2f, 4f);
                    NavMeshHit hitFlank;
                    if (NavMesh.SamplePosition(target, out hitFlank, 5f, NavMesh.AllAreas))
                    {
                        agent.isStopped = false;
                        agent.SetDestination(hitFlank.position);
                    }
                }
                else if (agent.remainingDistance < 0.6f)
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                }
            }

            if (shootTimer <= 0f)
            {
                shootTimer = shootCooldown;
                StartCoroutine(FireWithWarning());
            }
        }
        else if (dist <= detectionRange)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else
        {
            agent.isStopped = true;
        }
    }

    void FacePlayer()
    {
        Vector3 dir = player.position - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
    }

    IEnumerator FireWithWarning()
    {
        if (aimLine == null || isDead) yield break;
        aimLine.enabled = true;

        float elapsed = 0f;
        const float warnDur = 0.45f;
        Vector3 origin = transform.position + Vector3.up * 1.3f;

        while (elapsed < warnDur && !isDead && player != null)
        {
            float  t     = elapsed / warnDur;
            float  flash = Mathf.PingPong(elapsed * 12f, 1f);
            Color  col   = Color.Lerp(new Color(1f, 0.3f, 0.2f, 0.5f), new Color(1f, 0.9f, 0.1f, 0.9f), flash);
            aimLine.startColor = col;
            aimLine.endColor   = new Color(col.r, col.g, col.b, 0f);
            aimLine.startWidth = Mathf.Lerp(0.04f, 0.09f, t);
            aimLine.SetPosition(0, origin);
            aimLine.SetPosition(1, player.position + Vector3.up * 0.9f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        aimLine.enabled = false;
        if (!isDead && player != null) ActualFire();
    }

    void ActualFire()
    {
        int  wave  = EnemySpawner.Instance?.CurrentWave ?? 0;
        bool burst = wave >= 4;
        bool lead  = wave >= 5;
        bool homing = wave >= 6 && Random.value < 0.35f;

        if (homing)
            FireHomingProjectile();
        else
        {
            FireProjectile(0f, lead);
            if (burst) FireProjectile(12f, false);
        }
        AudioManager.Instance?.PlayEnemyHurt();
    }

    void FireHomingProjectile()
    {
        if (player == null) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "HomingProjectile";
        go.transform.position   = transform.position + Vector3.up * 1.3f;
        go.transform.localScale = Vector3.one * 0.36f;

        Destroy(go.GetComponent<Collider>());
        var sc       = go.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius    = 1f;

        var mr  = go.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(1f, 0.3f, 0.05f));
        mr.SetPropertyBlock(mpb);

        // Add distinct orange trail
        var trail        = go.AddComponent<TrailRenderer>();
        trail.time       = 0.3f;
        trail.startWidth = 0.18f;
        trail.endWidth   = 0.02f;
        trail.material   = new Material(Shader.Find("Sprites/Default"));
        trail.startColor = new Color(1f, 0.4f, 0.1f, 0.9f);
        trail.endColor   = new Color(1f, 0.4f, 0.1f, 0f);
        trail.shadowCastingMode    = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows       = false;
        trail.generateLightingData = false;

        Vector3 dir  = (player.position + Vector3.up * 0.9f - go.transform.position).normalized;
        var proj     = go.AddComponent<EnemyProjectile>();
        proj.Init(dir);
        proj.damage         = Mathf.RoundToInt(shootDamage * 0.8f);
        proj.speed          = projectileSpeed * 0.65f;
        proj.homingStrength = 2.5f;
        proj.homingTarget   = player;
        proj.skipAutoTrail  = true;
        Destroy(go, 4f);
    }

    void FireProjectile(float yawOffset, bool predictive)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Projectile";
        go.transform.position   = transform.position + Vector3.up * 1.3f;
        go.transform.localScale = Vector3.one * 0.28f;

        Destroy(go.GetComponent<Collider>());
        var sc       = go.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius    = 1f;

        var mr  = go.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.85f, 0.2f, 1f));
        mr.SetPropertyBlock(mpb);

        Vector3 aimPos = player.position + Vector3.up * 0.9f;
        if (predictive)
        {
            float travelTime = Vector3.Distance(go.transform.position, aimPos) / Mathf.Max(1f, projectileSpeed);
            Vector3 leadPos  = aimPos + playerVelocity * travelTime * 0.7f;
            leadPos.y        = aimPos.y;
            aimPos           = leadPos;
        }

        Vector3 baseDir = (aimPos - go.transform.position).normalized;
        Vector3 dir     = yawOffset == 0f ? baseDir : Quaternion.Euler(0f, yawOffset, 0f) * baseDir;

        var proj    = go.AddComponent<EnemyProjectile>();
        proj.Init(dir);
        proj.damage = shootDamage;
        proj.speed  = projectileSpeed;
    }

    public void Stagger()
    {
        if (isDead) return;
        StartCoroutine(DoStagger());
    }

    IEnumerator DoStagger()
    {
        float orig = agent.speed;
        agent.speed = orig * 0.12f;
        yield return new WaitForSeconds(0.22f);
        if (!isDead) agent.speed = orig;
    }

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

    void OnLowHealth()
    {
        if (isDead) return;
        shootCooldown  = Mathf.Max(shootCooldown  * 0.65f, 1.0f);
        projectileSpeed *= 1.25f;
        preferredDist   = Mathf.Max(preferredDist - 2f, 3f);
        FloatingText.Spawn("ENRAGED!", transform.position + Vector3.up * 2f,
                           new Color(1f, 0.3f, 0.05f), 36f);
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        if (aimLine != null) aimLine.enabled = false;
        agent.isStopped = true;
        agent.ResetPath();

        var mr = GetComponent<MeshRenderer>();
        if (mr != null)
        {
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", new Color(0.25f, 0.25f, 0.25f));
            mr.SetPropertyBlock(mpb);
        }

        Destroy(gameObject, 3f);
    }
}
