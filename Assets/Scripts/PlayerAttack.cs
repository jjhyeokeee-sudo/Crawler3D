using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    [Header("Basic Attack (Space)")]
    public float     attackRange    = 2.5f;
    public int       attackDamage   = 25;
    public float     attackCooldown = 0.8f;
    public LayerMask enemyLayer     = ~0;

    [Header("Critical Hit")]
    public float critChance     = 0.2f;
    public float critMultiplier = 2f;

    [Header("Skill: Whirlwind (Q)")]
    public float skillRange    = 5f;
    public int   skillDamage   = 30;
    public float skillCooldown = 5f;

    [Header("Skill: Ground Slam (E)")]
    public float slamRange    = 4.5f;
    public float slamAngle    = 360f;
    public int   slamDamage   = 45;
    public float slamCooldown = 8f;

    private float cooldownTimer;
    private float skillCooldownTimer;
    private float slamCooldownTimer;
    private Animator anim;

    private float chargeTimer;
    private bool  isCharging;
    private GameObject chargeVFX;
    const float ChargeThreshold = 0.65f;

    public float ChargeRatio => isCharging ? Mathf.Clamp01(chargeTimer / ChargeThreshold) : 0f;
    public bool  IsCharging  => isCharging;

    static readonly int AtkHash = Animator.StringToHash("Attack");

    public float SkillCooldownRatio => skillCooldownTimer > 0f ? skillCooldownTimer / skillCooldown : 0f;
    public float SlamCooldownRatio  => slamCooldownTimer  > 0f ? slamCooldownTimer  / slamCooldown  : 0f;
    public float AttackBoostTimer   { get; private set; }

    // Base inspector values (snapshotted once in Start)
    private int   _baseAtk;
    private float _baseCrit;
    private float _baseCritMult;
    private int   _baseSkillDmg;
    private float _baseSkillCd;
    private int   _baseSlam;
    private float _baseAtkCd;

    void Start()
    {
        anim          = GetComponent<Animator>();
        _baseAtk      = attackDamage;
        _baseCrit     = critChance;
        _baseCritMult = critMultiplier;
        _baseSkillDmg = skillDamage;
        _baseSkillCd  = skillCooldown;
        _baseSlam     = slamDamage;
        _baseAtkCd    = attackCooldown;
        SkillTreeManager.OnTreeChanged += RefreshTreeBonuses;
        RefreshTreeBonuses();
    }

    void OnDestroy()
    {
        SkillTreeManager.OnTreeChanged -= RefreshTreeBonuses;
    }

    public void RefreshTreeBonuses()
    {
        var st = SkillTreeManager.Instance;
        if (st == null) return;

        attackDamage   = _baseAtk      + Mathf.RoundToInt(st.GetTotalBonus(StatType.AttackDamage));
        critChance     = _baseCrit     + st.GetTotalBonus(StatType.CritChance);
        critMultiplier = _baseCritMult + st.GetTotalBonus(StatType.CritMultiplier);
        skillDamage    = _baseSkillDmg + Mathf.RoundToInt(st.GetTotalBonus(StatType.SkillDamage));
        skillCooldown  = Mathf.Max(0.5f,  _baseSkillCd + st.GetTotalBonus(StatType.SkillCooldown));
        slamDamage     = _baseSlam     + Mathf.RoundToInt(st.GetTotalBonus(StatType.SlamDamage));
        attackCooldown = Mathf.Max(0.15f, _baseAtkCd   + st.GetTotalBonus(StatType.AttackCooldown));
    }

    void Update()
    {
        if (cooldownTimer > 0f)      cooldownTimer      -= Time.deltaTime;
        if (skillCooldownTimer > 0f) skillCooldownTimer -= Time.deltaTime;
        if (slamCooldownTimer  > 0f) slamCooldownTimer  -= Time.deltaTime;

        var kb = Keyboard.current;
        if (kb == null) return;

        // Basic attack — tap for instant, hold for charged
        if (kb.spaceKey.wasPressedThisFrame && cooldownTimer <= 0f)
        {
            chargeTimer = 0f;
            isCharging  = true;
            BeginChargeVFX();
        }

        if (isCharging && cooldownTimer <= 0f)
        {
            chargeTimer += Time.deltaTime;
            UpdateChargeVFX(chargeTimer / ChargeThreshold);

            if (kb.spaceKey.wasReleasedThisFrame)
            {
                isCharging = false;
                DestroyChargeVFX();
                cooldownTimer = attackCooldown;

                if (chargeTimer >= ChargeThreshold)
                    ReleaseChargedAttack();
                else
                {
                    if (anim != null) anim.SetTrigger(AtkHash);
                    DoAttack(transform.position, attackRange, attackDamage);
                    AudioManager.Instance?.PlayPlayerAttack();
                }
                chargeTimer = 0f;
            }
        }
        else if (isCharging && cooldownTimer > 0f)
        {
            isCharging = false;
            DestroyChargeVFX();
        }

        // Whirlwind skill
        if (kb.qKey.wasPressedThisFrame && skillCooldownTimer <= 0f)
        {
            skillCooldownTimer = skillCooldown;
            if (anim != null) anim.SetTrigger(AtkHash);
            DoAttack(transform.position, skillRange, skillDamage);
            SpawnWhirlwindVFX();
            AudioManager.Instance?.PlayPlayerSkill();
        }

        // Ground Slam skill
        if (kb.eKey.wasPressedThisFrame && slamCooldownTimer <= 0f)
        {
            slamCooldownTimer = slamCooldown;
            StartCoroutine(DoGroundSlam());
        }
    }

    void DoAttack(Vector3 origin, float range, int damage)
    {
        var damaged = new System.Collections.Generic.HashSet<EnemyHealth>();
        Collider[] hits = Physics.OverlapSphere(origin, range, enemyLayer);
        foreach (var col in hits)
        {
            var enemy = col.GetComponentInParent<EnemyHealth>();
            if (enemy == null || !damaged.Add(enemy)) continue;

            bool isCrit   = Random.value < critChance;
            int  finalDmg = isCrit ? Mathf.RoundToInt(damage * critMultiplier) : damage;
            enemy.TakeDamage(finalDmg);
            ScoreManager.Instance?.IncrementCombo();

            if (isCrit)
            {
                FloatingText.Spawn("CRITICAL!", enemy.transform.position + Vector3.up * 2.5f,
                                   new Color(1f, 0.9f, 0.1f), 56f);
                PlayerHUD.Instance?.TriggerCritFlash();
                AudioManager.Instance?.PlayCritHit();
                AchievementManager.Instance?.OnCritHit();
            }
        }
    }

    IEnumerator DoGroundSlam()
    {
        AudioManager.Instance?.PlayPlayerSkill();
        if (anim != null) anim.SetTrigger(AtkHash);

        yield return new WaitForSeconds(0.1f);

        CameraShake.Instance?.Shake(0.4f, 0.3f);
        PlayerHUD.Instance?.TriggerSlamFlash();
        StartCoroutine(SpawnSlamVFX());

        var damaged = new System.Collections.Generic.HashSet<EnemyHealth>();
        Collider[] hits = Physics.OverlapSphere(transform.position, slamRange, enemyLayer);
        foreach (var col in hits)
        {
            var enemy = col.GetComponentInParent<EnemyHealth>();
            if (enemy == null || !damaged.Add(enemy)) continue;

            Vector3 toEnemy = enemy.transform.position - transform.position;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, toEnemy) > slamAngle * 0.5f)
                continue;

            bool isCrit   = Random.value < critChance;
            int  finalDmg = isCrit ? Mathf.RoundToInt(slamDamage * critMultiplier) : slamDamage;
            enemy.TakeDamage(finalDmg);
            enemy.GetComponent<EnemyAI>()?.Stagger();
            enemy.GetComponent<RangedEnemyAI>()?.Stagger();
            enemy.GetComponent<BomberAI>()?.Stagger();
            ScoreManager.Instance?.IncrementCombo();

            if (isCrit)
            {
                FloatingText.Spawn("CRITICAL!", enemy.transform.position + Vector3.up * 2.5f,
                                   new Color(1f, 0.9f, 0.1f), 56f);
                AudioManager.Instance?.PlayCritHit();
                AchievementManager.Instance?.OnCritHit();
            }
        }
    }

    IEnumerator SpawnSlamVFX()
    {
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "SlamVFX";
        ring.transform.position = transform.position + Vector3.up * 0.04f;
        Destroy(ring.GetComponent<Collider>());

        var mr  = ring.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();

        const float duration = 0.42f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float r = Mathf.Lerp(0.2f, slamRange * 2.1f, Mathf.Sqrt(t));
            ring.transform.localScale = new Vector3(r, 0.04f, r);
            mpb.SetColor("_BaseColor", new Color(0.75f, 0.3f, 1f, (1f - t) * 0.85f));
            mr.SetPropertyBlock(mpb);
            elapsed += Time.deltaTime;
            yield return null;
        }
        Destroy(ring);
    }

    // Called from animation event too
    public void PerformAttack() => DoAttack(transform.position, attackRange, attackDamage);

    public void ApplyAttackBoost(float multiplier, float duration)
    {
        StartCoroutine(AttackBoostCoroutine(multiplier, duration));
    }

    IEnumerator AttackBoostCoroutine(float multiplier, float duration)
    {
        int origAtk   = attackDamage;
        int origSkill = skillDamage;
        int origSlam  = slamDamage;
        attackDamage = Mathf.RoundToInt(attackDamage * multiplier);
        skillDamage  = Mathf.RoundToInt(skillDamage  * multiplier);
        slamDamage   = Mathf.RoundToInt(slamDamage   * multiplier);
        FloatingText.Spawn("ATK BOOST!", transform.position + Vector3.up * 2.2f,
                           new Color(1f, 0.3f, 0.1f), 54f);
        AttackBoostTimer = duration;
        while (AttackBoostTimer > 0f)
        {
            AttackBoostTimer -= Time.deltaTime;
            yield return null;
        }
        AttackBoostTimer = 0f;
        attackDamage = origAtk;
        skillDamage  = origSkill;
        slamDamage   = origSlam;
    }

    void BeginChargeVFX()
    {
        chargeVFX = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        chargeVFX.name = "ChargeVFX";
        chargeVFX.transform.SetParent(transform, false);
        chargeVFX.transform.localPosition = new Vector3(0f, 1.2f, 0.8f);
        Destroy(chargeVFX.GetComponent<Collider>());
        var mr  = chargeVFX.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor",     new Color(1f, 0.9f, 0.1f, 0.7f));
        mpb.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.1f) * 1.5f);
        mr.SetPropertyBlock(mpb);
        chargeVFX.transform.localScale = Vector3.zero;
    }

    void UpdateChargeVFX(float ratio)
    {
        if (chargeVFX == null) return;
        float s = Mathf.Lerp(0.05f, 0.45f, ratio);
        chargeVFX.transform.localScale = Vector3.one * s;
        var mr  = chargeVFX.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        Color col = Color.Lerp(new Color(1f, 0.9f, 0.1f), new Color(1f, 0.35f, 0.05f), ratio);
        mpb.SetColor("_BaseColor",     col);
        mpb.SetColor("_EmissionColor", col * 2f);
        mr.SetPropertyBlock(mpb);
    }

    void DestroyChargeVFX()
    {
        if (chargeVFX != null) { Destroy(chargeVFX); chargeVFX = null; }
    }

    void ReleaseChargedAttack()
    {
        if (anim != null) anim.SetTrigger(AtkHash);
        int chargedDmg = Mathf.RoundToInt(attackDamage * 3f);
        float chargedRange = attackRange * 1.4f;

        CameraShake.Instance?.Shake(0.55f, 0.4f);
        AudioManager.Instance?.PlayPlayerAttack();

        // Shockwave ring
        StartCoroutine(SpawnChargedRingVFX(chargedRange));

        var damaged = new System.Collections.Generic.HashSet<EnemyHealth>();
        Collider[] hits = Physics.OverlapSphere(transform.position, chargedRange, enemyLayer);
        foreach (var col in hits)
        {
            var enemy = col.GetComponentInParent<EnemyHealth>();
            if (enemy == null || !damaged.Add(enemy)) continue;

            bool isCrit   = Random.value < critChance;
            int  finalDmg = isCrit ? Mathf.RoundToInt(chargedDmg * critMultiplier) : chargedDmg;
            enemy.TakeDamage(finalDmg);
            Vector3 knockDir = (enemy.transform.position - transform.position).normalized;
            enemy.GetComponent<EnemyAI>()?.ApplyKnockback(knockDir, 8f);
            enemy.GetComponent<RangedEnemyAI>()?.ApplyKnockback(knockDir, 8f);
            enemy.GetComponent<BomberAI>()?.ApplyKnockback(knockDir, 8f);
            ScoreManager.Instance?.IncrementCombo();

            FloatingText.Spawn("CHARGED!", enemy.transform.position + Vector3.up * 2f,
                               new Color(1f, 0.8f, 0.05f), 58f);

            if (isCrit)
            {
                FloatingText.Spawn("CRITICAL!", enemy.transform.position + Vector3.up * 3f,
                                   new Color(1f, 0.9f, 0.1f), 56f);
                AudioManager.Instance?.PlayCritHit();
                AchievementManager.Instance?.OnCritHit();
            }
        }
    }

    IEnumerator SpawnChargedRingVFX(float range)
    {
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "ChargedRingVFX";
        ring.transform.position = transform.position + Vector3.up * 0.04f;
        Destroy(ring.GetComponent<Collider>());
        var mr  = ring.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        const float dur = 0.38f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            float t = elapsed / dur;
            float r = Mathf.Lerp(0.15f, range * 2.2f, t);
            ring.transform.localScale = new Vector3(r, 0.04f, r);
            mpb.SetColor("_BaseColor", new Color(1f, 0.85f, 0.1f, (1f - t) * 0.9f));
            mr.SetPropertyBlock(mpb);
            elapsed += Time.deltaTime;
            yield return null;
        }
        Destroy(ring);
    }

    void SpawnWhirlwindVFX()
    {
        var vfx = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        vfx.name = "WhirlwindVFX";
        vfx.transform.position   = transform.position + Vector3.up * 0.05f;
        vfx.transform.localScale = new Vector3(skillRange * 2f, 0.05f, skillRange * 2f);

        if (vfx.TryGetComponent<Collider>(out var col)) Destroy(col);

        var mr  = vfx.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.3f, 0.6f, 1f, 0.4f));
        mr.SetPropertyBlock(mpb);

        Destroy(vfx, 0.35f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, skillRange);
        Gizmos.color = new Color(0.7f, 0.3f, 1f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, slamRange);
    }
}
