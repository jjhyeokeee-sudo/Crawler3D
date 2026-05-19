using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyState { Idle, Patrol, Chase, Attack, Dead }

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class EnemyAI : MonoBehaviour
{
    [Header("Detection")]
    public float detectionRange = 12f;
    public float attackRange   = 3.0f;
    public float loseRange     = 18f;

    [Header("Movement")]
    public float patrolSpeed = 2f;
    public float chaseSpeed  = 5f;

    [Header("Patrol")]
    public float patrolRadius   = 8f;
    public float patrolWaitTime = 2f;

    [Header("Attack")]
    public float attackCooldown  = 2f;
    public int   attackDamage    = 15;
    [Tooltip("공격 애니메이션 재생 속도 (1=기본, 0.5=절반 속도)")]
    public float attackAnimSpeed = 0.9f;

    [Header("Sweep Hitbox")]
    public float sweepStartAngle     =  55f;
    public float sweepEndAngle       = -25f;
    public float sweepRange          = 2.8f;
    public float sweepHitWindowStart = 0.22f;
    public float sweepHitWindowEnd   = 0.40f;
    [Tooltip("주먹 본에서 플레이어까지 피격 허용 거리(m)")]
    public float fistHitRadius = 1.8f;
    [Tooltip("공격에 사용되는 본 이름 (RightHand / LeftHand 등)")]
    public string attackBoneName = "RightHand";

    [Header("Debug (파인튜닝용)")]
    public bool showDebugOverlay = false;

    private NavMeshAgent agent;
    private Animator     anim;
    private Transform    player;
    private EnemyState   state;
    private float        patrolTimer;
    private float        atkTimer;
    private Vector3      startPos;
    private float        smoothSpeed;
    private EnemyHitbox  hitbox;
    private bool         hitboxWindowActive;
    private bool         swingHit;
    private float        prevSweepN;
    private bool         phase2Active;
    private bool         isEnraged;
    private PlayerHealth playerHealth;
    private Transform    rightHandBone;
    private TrailRenderer berserkerTrail;

#if UNITY_EDITOR
    private float  currentHandAngle;
    private float  recordedMinAngle    =  999f;
    private float  recordedMaxAngle    = -999f;
    private float  recordedWindowStart = -1f;
    private float  recordedWindowEnd   = -1f;
    private bool   wasInWindow;
    private string lastMeasurement     = "아직 공격 없음";
#endif

    // ── LineRenderer 시각화 ──────────────────────────────────
    private LineRenderer lrArc;
    private LineRenderer lrEdge1;
    private LineRenderer lrEdge2;
    private LineRenderer lrSweepIndicator;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int AtkHash   = Animator.StringToHash("Attack");
    static readonly int DeadHash  = Animator.StringToHash("IsDead");

    void Start()
    {
        agent    = GetComponent<NavMeshAgent>();
        anim     = GetComponent<Animator>();
        startPos = transform.position;

        agent.acceleration   = 20f;
        agent.angularSpeed   = 240f;
        agent.autoBraking    = false;
        anim.applyRootMotion = false;

        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player       = p.transform;
            playerHealth = p.GetComponent<PlayerHealth>();
        }
        hitbox        = GetComponentInChildren<EnemyHitbox>(true);
        rightHandBone = FindBoneContains(transform, attackBoneName);
        if (rightHandBone == null)
            Debug.LogWarning($"[EnemyAI] '{attackBoneName}' 본을 찾지 못했습니다. Inspector에서 attackBoneName을 확인하세요.");

        SetupSweepVisuals();
        ChangeState(EnemyState.Patrol);
    }

    // ── LineRenderer 초기화 ──────────────────────────────────
    void SetupSweepVisuals()
    {
        const int arcSeg = 20;

        lrArc            = MakeLine("SweepArc",       new Color(1f, 1f, 0f, 0.7f), 0.03f);
        lrArc.positionCount = arcSeg + 1;

        lrEdge1          = MakeLine("SweepEdge1",     new Color(1f, 1f, 0f, 0.7f), 0.03f);
        lrEdge2          = MakeLine("SweepEdge2",     new Color(1f, 1f, 0f, 0.7f), 0.03f);
        lrSweepIndicator = MakeLine("SweepIndicator", Color.red,                   0.06f);
        lrSweepIndicator.enabled = false;
    }

    LineRenderer MakeLine(string goName, Color color, float width)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(transform, true);
        var lr = go.AddComponent<LineRenderer>();
        lr.material      = new Material(Shader.Find("Sprites/Default"));
        lr.startColor    = color;
        lr.endColor      = color;
        lr.startWidth    = width;
        lr.endWidth      = width;
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        return lr;
    }

    // RightHand 본의 XZ 수평 각도를 계산 (팔 실제 위치 기준)
    float GetHandAngle()
    {
        if (rightHandBone == null) return SweepAngle(prevSweepN);
        Vector3 toHand = rightHandBone.position - transform.position;
        toHand.y = 0f;
        if (toHand.sqrMagnitude < 0.001f) return 0f;
        return Vector3.SignedAngle(transform.forward, toHand.normalized, Vector3.up);
    }

    void Update()
    {
        if (player == null || state == EnemyState.Dead) return;
        float dist = Vector3.Distance(transform.position, player.position);

        // Boss phase 2 enrage
        if (!phase2Active && name == "BossEnemy")
        {
            var hp = GetComponent<EnemyHealth>();
            if (hp != null && hp.currentHealth > 0 && hp.currentHealth <= hp.maxHealth / 2)
                EnterPhase2();
        }

#if UNITY_EDITOR
        currentHandAngle = GetHandAngle();
#endif
        UpdateSweepVisuals();

        float targetSpeed = state switch
        {
            EnemyState.Patrol => 1.0f,
            EnemyState.Chase  => 2.0f,
            _                 => 0.0f,
        };
        smoothSpeed = Mathf.Lerp(smoothSpeed, targetSpeed, Time.deltaTime * 8f);
        anim.SetFloat(SpeedHash, smoothSpeed);

        switch (state)
        {
            case EnemyState.Idle:
                patrolTimer -= Time.deltaTime;
                if (patrolTimer <= 0f)      ChangeState(EnemyState.Patrol);
                if (dist <= detectionRange) ChangeState(EnemyState.Chase);
                break;

            case EnemyState.Patrol:
                if (!agent.pathPending && agent.remainingDistance < 0.5f)
                { patrolTimer = patrolWaitTime; ChangeState(EnemyState.Idle); }
                if (dist <= detectionRange) ChangeState(EnemyState.Chase);
                break;

            case EnemyState.Chase:
                if (dist > loseRange)    { ChangeState(EnemyState.Patrol); return; }
                if (dist <= attackRange) { ChangeState(EnemyState.Attack);  return; }
                agent.SetDestination(GetChaseTarget(dist));
                if (berserkerTrail != null) berserkerTrail.emitting = true;
                break;

            case EnemyState.Attack:
                var atkInfo    = anim.GetCurrentAnimatorStateInfo(0);
                bool inAtkAnim = atkInfo.IsName("Attack") || anim.GetNextAnimatorStateInfo(0).IsName("Attack");

                if (!inAtkAnim)
                    FaceTarget(player.position);

                if (dist > attackRange + 1.0f && !inAtkAnim)
                {
                    hitboxWindowActive = false;
                    hitbox?.Deactivate();
                    ChangeState(EnemyState.Chase);
                    break;
                }

                // 공격 애니메이션이 끝나면 속도 원복
                if (!inAtkAnim && anim.speed != 1f)
                    anim.speed = 1f;

                atkTimer -= Time.deltaTime;
                if (atkTimer <= 0f && !inAtkAnim)
                {
                    atkTimer   = attackCooldown;
                    swingHit   = false;
                    anim.speed = attackAnimSpeed;
                    anim.SetTrigger(AtkHash);
                }

                if (atkInfo.IsName("Attack"))
                {
                    float n        = atkInfo.normalizedTime % 1f;
                    bool  inWindow = n >= sweepHitWindowStart && n <= sweepHitWindowEnd;

#if UNITY_EDITOR
                    if (n < 0.95f)
                    {
                        if (currentHandAngle < recordedMinAngle) recordedMinAngle = currentHandAngle;
                        if (currentHandAngle > recordedMaxAngle) recordedMaxAngle = currentHandAngle;
                    }
#endif

                    if (inWindow)
                    {
                        if (!hitboxWindowActive)
                        {
                            hitboxWindowActive = true;
                            prevSweepN         = sweepHitWindowStart;
                        }

#if UNITY_EDITOR
                        if (!wasInWindow) { recordedWindowStart = n; wasInWindow = true; }
                        recordedWindowEnd = n;
#endif

                        if (!swingHit && player != null && rightHandBone != null)
                        {
                            float fistDist = Vector3.Distance(rightHandBone.position, player.position);
                            if (fistDist <= fistHitRadius)
                            {
                                swingHit = true;
                                DealAttackDamage(playerHealth);
                            }
                        }

                        prevSweepN = n;
                    }
                    else if (hitboxWindowActive)
                    {
                        hitboxWindowActive = false;
                    }
                }
                else if (hitboxWindowActive)
                {
                    hitboxWindowActive = false;
                }

#if UNITY_EDITOR
                if (!atkInfo.IsName("Attack") && wasInWindow)
                {
                    lastMeasurement = $"팔 각도: {recordedMinAngle:F1}° ~ {recordedMaxAngle:F1}°\n" +
                                      $"실제 윈도우: {recordedWindowStart:F2} ~ {recordedWindowEnd:F2}";
                    recordedMinAngle   =  999f;
                    recordedMaxAngle   = -999f;
                    wasInWindow        = false;
                }
#endif
                break;
        }
    }

    // ── 매 프레임 LineRenderer 갱신 ──────────────────────────
    void UpdateSweepVisuals()
    {
        Vector3 origin   = transform.position + Vector3.up * 1.1f;
        const int arcSeg = 20;

        // 부채꼴 호
        for (int i = 0; i <= arcSeg; i++)
        {
            float t     = (float)i / arcSeg;
            float angle = Mathf.Lerp(sweepStartAngle, sweepEndAngle, t);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            lrArc.SetPosition(i, origin + dir * sweepRange);
        }

        // 좌우 테두리
        Vector3 e1 = Quaternion.Euler(0f, sweepStartAngle, 0f) * transform.forward;
        Vector3 e2 = Quaternion.Euler(0f, sweepEndAngle,   0f) * transform.forward;
        lrEdge1.SetPosition(0, origin); lrEdge1.SetPosition(1, origin + e1 * sweepRange);
        lrEdge2.SetPosition(0, origin); lrEdge2.SetPosition(1, origin + e2 * sweepRange);

        // 빨간 선 = 손 방향을 XZ 투영 → 노란 호와 같은 평면·같은 반경으로 표시
        if (hitboxWindowActive && !swingHit && rightHandBone != null)
        {
            Vector3 toHand = rightHandBone.position - transform.position;
            toHand.y = 0f;
            if (toHand.sqrMagnitude > 0.001f)
            {
                lrSweepIndicator.enabled = true;
                lrSweepIndicator.SetPosition(0, origin);
                lrSweepIndicator.SetPosition(1, origin + toHand.normalized * sweepRange);
            }
        }
        else
        {
            lrSweepIndicator.enabled = false;
        }
    }

    void ChangeState(EnemyState next)
    {
        if (next == EnemyState.Chase && state != EnemyState.Chase && state != EnemyState.Attack)
            FloatingText.Spawn("!", transform.position + Vector3.up * 2.8f, Color.yellow, 80f);

        state = next;
        switch (next)
        {
            case EnemyState.Patrol:
                agent.updateRotation   = true;
                agent.speed            = patrolSpeed;
                agent.isStopped        = false;
                agent.stoppingDistance = 0.3f;
                if (berserkerTrail != null) berserkerTrail.emitting = false;
                GoPatrol();
                break;

            case EnemyState.Idle:
                agent.updateRotation = false;
                agent.isStopped      = true;
                agent.ResetPath();
                if (berserkerTrail != null) berserkerTrail.emitting = false;
                break;

            case EnemyState.Chase:
                agent.updateRotation   = true;
                agent.speed            = chaseSpeed;
                agent.isStopped        = false;
                agent.stoppingDistance = 2.0f;
                anim.ResetTrigger(AtkHash);
                break;

            case EnemyState.Attack:
                agent.updateRotation = false;
                agent.isStopped      = true;
                agent.ResetPath();
                atkTimer = 0.5f;
                break;

            case EnemyState.Dead:
                agent.updateRotation = false;
                agent.isStopped      = true;
                agent.ResetPath();
                anim.SetBool(DeadHash, true);
                if (berserkerTrail != null) berserkerTrail.emitting = false;
                foreach (var col in GetComponentsInChildren<Collider>())
                    col.enabled = false;
                Destroy(gameObject, 4f);
                break;
        }
    }

    void GoPatrol()
    {
        for (int i = 0; i < 15; i++)
        {
            var r = Random.insideUnitCircle * patrolRadius;
            var t = startPos + new Vector3(r.x, 0f, r.y);
            NavMeshHit hit;
            if (NavMesh.SamplePosition(t, out hit, 4f, NavMesh.AllAreas))
            { agent.SetDestination(hit.position); return; }
        }
    }

    Vector3 GetChaseTarget(float distToPlayer)
    {
        // Every other enemy (by instance ID) flanks to one side
        int id = GetInstanceID();
        if (id % 3 == 0) return player.position; // direct approach
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        Vector3 right = Vector3.Cross(Vector3.up, toPlayer.normalized);
        float flankDist = Mathf.Clamp(distToPlayer * 0.35f, 1.5f, 4f);
        float side = (id % 3 == 1) ? 1f : -1f;
        return player.position + right * (flankDist * side);
    }

    void FaceTarget(Vector3 t)
    {
        Vector3 dir = t - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(
                transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
    }

    public void EnableHitbox()  { }
    public void DisableHitbox() { }

    public void SetBerserkerTrail(TrailRenderer trail) { berserkerTrail = trail; }

    bool phase3Active;
    public bool IsPhase3Active => phase3Active;

    void EnterPhase3()
    {
        if (phase3Active || state == EnemyState.Dead) return;
        phase3Active   = true;
        chaseSpeed     = Mathf.Max(chaseSpeed, 8f);
        attackCooldown = Mathf.Min(attackCooldown, 1.0f);
        attackDamage   = Mathf.RoundToInt(attackDamage * 1.2f);

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.5f, 0f, 0.05f));
        foreach (var r in GetComponentsInChildren<Renderer>())
            r.SetPropertyBlock(mpb);

        FloatingText.Spawn("FINAL RAGE!", transform.position + Vector3.up * 4.5f,
                           new Color(1f, 0.05f, 0.05f), 80f);
        GameManager.Instance?.ShowBonus("☠ BOSS: FINAL RAGE ☠");
        CameraShake.Instance?.Shake(0.9f, 0.6f);
        StartCoroutine(Phase3RingLoop());
    }

    IEnumerator Phase3RingLoop()
    {
        yield return new WaitForSeconds(2f);
        while (phase3Active && state != EnemyState.Dead)
        {
            yield return StartCoroutine(Phase3ShockwaveBurst());
            yield return new WaitForSeconds(Random.Range(5f, 8f));
        }
    }

    IEnumerator Phase3ShockwaveBurst()
    {
        if (state == EnemyState.Dead || player == null) yield break;
        FloatingText.Spawn("SHOCKWAVE!", transform.position + Vector3.up * 5f,
                           new Color(1f, 0.1f, 0.1f), 60f);
        CameraShake.Instance?.Shake(0.45f, 0.35f);

        for (int i = 0; i < 3; i++)
        {
            StartCoroutine(Phase3Ring(i * 0.25f));
        }
        yield return new WaitForSeconds(0.9f);
    }

    IEnumerator Phase3Ring(float startDelay)
    {
        yield return new WaitForSeconds(startDelay);
        if (state == EnemyState.Dead) yield break;

        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Phase3Ring";
        ring.transform.position = transform.position + Vector3.up * 0.05f;
        Destroy(ring.GetComponent<Collider>());

        var mr  = ring.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        bool hitPlayer = false;
        float elapsed = 0f;
        const float duration  = 0.75f;
        const float maxRadius = 8f;
        Vector3 center = transform.position;

        while (elapsed < duration)
        {
            float t      = elapsed / duration;
            float radius = Mathf.Lerp(0.3f, maxRadius, t);
            ring.transform.localScale = new Vector3(radius * 2f, 0.06f, radius * 2f);
            mpb.SetColor("_BaseColor", new Color(1f, 0.08f, 0.05f, (1f - t) * 0.75f));
            mr.SetPropertyBlock(mpb);

            if (!hitPlayer && player != null && playerHealth != null)
            {
                float dx   = player.position.x - center.x;
                float dz   = player.position.z - center.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (dist >= radius - 1.2f && dist <= radius + 0.6f)
                {
                    hitPlayer = true;
                    Vector3 dir = new Vector3(dx, 0f, dz).normalized;
                    playerHealth.TakeDamage(Mathf.RoundToInt(attackDamage * 0.45f), dir, gameObject.name);
                }
            }

            elapsed += Time.deltaTime;
            yield return null;
        }
        Destroy(ring);
    }

    void EnterPhase2()
    {
        phase2Active   = true;
        chaseSpeed     = Mathf.Max(chaseSpeed, 6.0f);
        attackCooldown = Mathf.Min(attackCooldown, 1.5f);
        attackDamage   = Mathf.RoundToInt(attackDamage * 1.3f);

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.65f, 0.05f, 0.05f));
        foreach (var r in GetComponentsInChildren<Renderer>())
            r.SetPropertyBlock(mpb);

        FloatingText.Spawn("PHASE 2!", transform.position + Vector3.up * 4f,
                           new Color(1f, 0.1f, 0.1f), 72f);
        GameManager.Instance?.ShowBonus("⚔ BOSS ENRAGED! ⚔");
        CameraShake.Instance?.Shake(0.65f, 0.45f);
        AchievementManager.Instance?.OnBossPhase2();
        StartCoroutine(Phase2ChargeLoop());
        StartCoroutine(Phase2StompLoop());
        StartCoroutine(Phase2MinionLoop());
    }

    IEnumerator Phase2ChargeLoop()
    {
        yield return new WaitForSeconds(3.5f);
        while (phase2Active && state != EnemyState.Dead)
        {
            yield return StartCoroutine(Phase2Charge());
            yield return new WaitForSeconds(Random.Range(5f, 8f));
        }
    }

    IEnumerator Phase2Charge()
    {
        if (player == null || state == EnemyState.Dead) yield break;

        FloatingText.Spawn("CHARGE!", transform.position + Vector3.up * 3.5f,
                           new Color(1f, 0.3f, 0f), 52f);
        CameraShake.Instance?.Shake(0.3f, 0.22f);

        Vector3 chargeDir = player.position - transform.position;
        chargeDir.y = 0f;
        chargeDir   = chargeDir.sqrMagnitude > 0.01f ? chargeDir.normalized : transform.forward;
        transform.rotation = Quaternion.LookRotation(chargeDir);

        agent.isStopped = true;
        agent.ResetPath();
        yield return new WaitForSeconds(0.4f);

        if (state == EnemyState.Dead) yield break;

        float origSpeed = agent.speed;
        agent.isStopped = false;
        agent.speed     = 15f;
        agent.SetDestination(transform.position + chargeDir * 12f);

        bool  hitPlayer = false;
        float elapsed   = 0f;
        while (elapsed < 0.55f && state != EnemyState.Dead)
        {
            if (!hitPlayer && playerHealth != null)
            {
                if (Vector3.Distance(transform.position, player.position) <= 2.5f)
                {
                    hitPlayer = true;
                    playerHealth.TakeDamage(Mathf.RoundToInt(attackDamage * 1.5f), chargeDir, gameObject.name);
                    CameraShake.Instance?.Shake(0.55f, 0.4f);
                }
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        agent.speed = origSpeed;
        if (state == EnemyState.Chase || state == EnemyState.Attack)
            agent.SetDestination(player.position);
    }

    IEnumerator Phase2MinionLoop()
    {
        yield return new WaitForSeconds(8f);
        while (phase2Active && state != EnemyState.Dead)
        {
            FloatingText.Spawn("SUMMONING!", transform.position + Vector3.up * 4.2f,
                               new Color(0.8f, 0.2f, 0.8f), 50f);
            for (int i = 0; i < 2; i++)
                EnemySpawner.Instance?.SpawnMinion(transform.position);
            yield return new WaitForSeconds(Random.Range(12f, 18f));
        }
    }

    IEnumerator Phase2StompLoop()
    {
        yield return new WaitForSeconds(5f);
        while (phase2Active && state != EnemyState.Dead)
        {
            yield return StartCoroutine(Phase2Stomp());
            yield return new WaitForSeconds(Random.Range(6f, 10f));
        }
    }

    IEnumerator Phase2Stomp()
    {
        if (state == EnemyState.Dead) yield break;
        CameraShake.Instance?.Shake(0.3f, 0.2f);
        StartCoroutine(StompRingVFX());

        const float stompRange = 5f;
        if (playerHealth != null && player != null)
        {
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist <= stompRange)
            {
                Vector3 dir = (player.position - transform.position).normalized;
                playerHealth.TakeDamage(Mathf.RoundToInt(attackDamage * 0.6f), dir, gameObject.name);
                CameraShake.Instance?.Shake(0.45f, 0.32f);
            }
        }
    }

    IEnumerator StompRingVFX()
    {
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "StompVFX";
        ring.transform.position = transform.position + Vector3.up * 0.04f;
        Destroy(ring.GetComponent<Collider>());
        var mr  = ring.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        float elapsed = 0f;
        const float duration = 0.5f;
        const float range    = 5f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float r = Mathf.Lerp(0.3f, range * 2f, t);
            ring.transform.localScale = new Vector3(r, 0.05f, r);
            mpb.SetColor("_BaseColor", new Color(0.9f, 0.1f, 0.05f, (1f - t) * 0.8f));
            mr.SetPropertyBlock(mpb);
            elapsed += Time.deltaTime;
            yield return null;
        }
        Destroy(ring);
    }

    public void Stagger()
    {
        if (state == EnemyState.Dead) return;
        StartCoroutine(DoStagger());
    }

    IEnumerator DoStagger()
    {
        float orig = agent.speed;
        agent.speed = orig * 0.12f;
        yield return new WaitForSeconds(0.22f);
        if (state != EnemyState.Dead) agent.speed = orig;
    }

    public void ApplyKnockback(Vector3 dir, float force)
    {
        if (state == EnemyState.Dead) return;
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
        if (state != EnemyState.Dead)
        {
            agent.enabled   = true;
            agent.isStopped = false;
        }
    }

    float SweepAngle(float n) =>
        Mathf.Lerp(sweepStartAngle, sweepEndAngle,
                   Mathf.InverseLerp(sweepHitWindowStart, sweepHitWindowEnd, n));

    public void DealAttackDamage(PlayerHealth ph)
    {
        if (state == EnemyState.Dead) return;
        Vector3 dir = (ph.transform.position - transform.position).normalized;
        ph.TakeDamage(attackDamage, dir, gameObject.name);

        if (name.Contains("Heavy"))
            StartCoroutine(HeavyStompVFX());
    }

    IEnumerator HeavyStompVFX()
    {
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "HeavyStompVFX";
        ring.transform.position = transform.position + Vector3.up * 0.04f;
        Destroy(ring.GetComponent<Collider>());
        var mr  = ring.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        float elapsed = 0f;
        const float dur = 0.35f;
        while (elapsed < dur)
        {
            float t = elapsed / dur;
            float r = Mathf.Lerp(0.2f, 3f, Mathf.Sqrt(t));
            ring.transform.localScale = new Vector3(r, 0.04f, r);
            mpb.SetColor("_BaseColor", new Color(0.4f, 0.45f, 0.55f, (1f - t) * 0.7f));
            mr.SetPropertyBlock(mpb);
            elapsed += Time.deltaTime;
            yield return null;
        }
        Destroy(ring);
    }

    public void Die() { ChangeState(EnemyState.Dead); }

    void OnLowHealth()
    {
        if (state == EnemyState.Dead) return;
        if (name.Contains("Boss")) { EnterPhase3(); return; }
        if (isEnraged) return;
        isEnraged      = true;
        chaseSpeed     = Mathf.Min(chaseSpeed * 1.35f, 7f);
        attackCooldown = Mathf.Max(attackCooldown * 0.75f, 0.8f);
        attackDamage   = Mathf.RoundToInt(attackDamage * 1.15f);

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.78f, 0.08f, 0.08f));
        foreach (var r in GetComponentsInChildren<Renderer>())
            r.SetPropertyBlock(mpb);

        FloatingText.Spawn("ENRAGED!", transform.position + Vector3.up * 2.5f,
                           new Color(1f, 0.3f, 0.05f), 40f);

        if (name.Contains("Berserker"))
            StartCoroutine(BerserkerChargeLoop());
    }

    IEnumerator BerserkerChargeLoop()
    {
        yield return new WaitForSeconds(0.8f);
        while (isEnraged && state != EnemyState.Dead)
        {
            if (player != null && state == EnemyState.Chase)
            {
                yield return StartCoroutine(BerserkerDash());
            }
            yield return new WaitForSeconds(Random.Range(2.5f, 4f));
        }
    }

    IEnumerator BerserkerDash()
    {
        if (player == null || state == EnemyState.Dead) yield break;
        FloatingText.Spawn("RUSH!", transform.position + Vector3.up * 2f,
                           new Color(1f, 0.2f, 0.05f), 36f);

        Vector3 dir = (player.position - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) yield break;
        dir = dir.normalized;
        transform.rotation = Quaternion.LookRotation(dir);

        float origSpeed = agent.speed;
        agent.speed     = 14f;
        agent.isStopped = false;
        agent.SetDestination(transform.position + dir * 8f);

        bool  hitPlayer = false;
        float elapsed   = 0f;
        while (elapsed < 0.35f && state != EnemyState.Dead)
        {
            if (!hitPlayer && playerHealth != null && player != null)
            {
                if (Vector3.Distance(transform.position, player.position) <= 1.8f)
                {
                    hitPlayer = true;
                    playerHealth.TakeDamage(Mathf.RoundToInt(attackDamage * 1.3f), dir, gameObject.name);
                    CameraShake.Instance?.Shake(0.35f, 0.28f);
                }
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        agent.speed = origSpeed;
    }

    // RightHand 본 탐색 (mixamorig:RightHand 등 접두사 포함)
    static Transform FindBoneContains(Transform t, string keyword)
    {
        if (t.name.Contains(keyword)) return t;
        foreach (Transform child in t)
        {
            var found = FindBoneContains(child, keyword);
            if (found != null) return found;
        }
        return null;
    }

#if UNITY_EDITOR
    void OnGUI()
    {
        if (!showDebugOverlay || !Application.isPlaying) return;

        var style = new GUIStyle(GUI.skin.box)
        {
            fontSize  = 13,
            alignment = TextAnchor.UpperLeft,
            richText  = true,
        };
        style.normal.textColor = Color.white;

        string current = state == EnemyState.Attack
            ? $"<color=#ffff00>현재 팔 각도: {currentHandAngle:F1}°</color>\n" +
              $"normalizedTime: {(anim.GetCurrentAnimatorStateInfo(0).IsName("Attack") ? (anim.GetCurrentAnimatorStateInfo(0).normalizedTime % 1f).ToString("F2") : "-")}\n" +
              $"히트윈도우 활성: {hitboxWindowActive}"
            : $"상태: {state}";

        string settings = $"\n--- 현재 세팅 ---\n" +
                          $"sweepStart/End: {sweepStartAngle}° ~ {sweepEndAngle}°\n" +
                          $"hitWindow: {sweepHitWindowStart:F2} ~ {sweepHitWindowEnd:F2}";

        string measured = $"\n--- 직전 공격 측정값 ---\n{lastMeasurement}";

        string hint = "\n→ 팔 각도 범위로 sweepStart/End 조정\n→ 실제 윈도우로 hitWindow 조정";

        GUI.Box(new Rect(10, 10, 320, 200), current + settings + measured + hint, style);
    }
#endif

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 1f, 0f, 0.15f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (!Application.isPlaying)
        {
            Vector3 origin = transform.position + Vector3.up * 1.1f;
            Gizmos.color = new Color(1f, 0f, 0f, 0.35f);
            const int steps = 16;
            Vector3 prev = origin + Quaternion.Euler(0f, sweepStartAngle, 0f)
                                    * transform.forward * sweepRange;
            for (int i = 1; i <= steps; i++)
            {
                float t    = (float)i / steps;
                float ang  = Mathf.Lerp(sweepStartAngle, sweepEndAngle, t);
                Vector3 pt = origin + Quaternion.Euler(0f, ang, 0f)
                                      * transform.forward * sweepRange;
                Gizmos.DrawLine(prev, pt);
                prev = pt;
            }
            Gizmos.DrawLine(origin, origin + Quaternion.Euler(0f, sweepStartAngle, 0f)
                                             * transform.forward * sweepRange);
            Gizmos.DrawLine(origin, origin + Quaternion.Euler(0f, sweepEndAngle, 0f)
                                             * transform.forward * sweepRange);
        }
    }
}
