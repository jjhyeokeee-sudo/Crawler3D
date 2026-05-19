using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int   maxHealth    = 100;
    public float invincibleDuration = 0.6f;  // 피격 후 무적 시간

    public int  currentHealth { get; private set; }
    public bool IsInvincible  { get; private set; }
    public bool IsShielded    { get; private set; }

    public static event System.Action OnDeath;
    public static string LastDeathCause { get; private set; } = "";

    public float RegenTimer { get; private set; }
    private Renderer[] bodyRenderers;
    private float      regenTimer;
    private float      bonusRegenTimer;
    private float      regenInterval      = 8f;
    const  float       BonusRegenInterval = 2f;

    private int   _baseMaxHP;
    private float _baseRegenInterval;

    void Start()
    {
        _baseMaxHP         = maxHealth;
        _baseRegenInterval = regenInterval;
        bodyRenderers      = GetComponentsInChildren<Renderer>();
        SkillTreeManager.OnTreeChanged += RefreshTreeBonuses;
        RefreshTreeBonuses();
        currentHealth = maxHealth;
    }

    void OnDestroy()
    {
        SkillTreeManager.OnTreeChanged -= RefreshTreeBonuses;
    }

    public void RefreshTreeBonuses()
    {
        var st = SkillTreeManager.Instance;
        if (st == null) return;

        int prevMax = maxHealth;
        maxHealth     = _baseMaxHP + Mathf.RoundToInt(st.GetTotalBonus(StatType.MaxHP));
        regenInterval = Mathf.Max(2f, _baseRegenInterval + st.GetTotalBonus(StatType.RegenInterval));

        // Proportionally adjust current HP when max increases
        if (currentHealth > 0)
            currentHealth = Mathf.Clamp(currentHealth + (maxHealth - prevMax), 1, maxHealth);
    }

    void Update()
    {
        if (currentHealth <= 0) return;

        // Bonus regen from RegenOrb item
        if (bonusRegenTimer > 0f)
        {
            bonusRegenTimer -= Time.deltaTime;
            RegenTimer       = bonusRegenTimer;
            regenTimer += Time.deltaTime;
            if (regenTimer >= BonusRegenInterval && currentHealth < maxHealth)
            {
                regenTimer = 0f;
                Heal(3);
                FloatingText.Spawn("+3", transform.position + Vector3.up * 1.6f, new Color(0.1f, 1f, 0.45f), 28f);
            }
            return;
        }

        if (currentHealth >= maxHealth) return;
        regenTimer += Time.deltaTime;
        if (regenTimer >= regenInterval)
        {
            regenTimer = 0f;
            Heal(1);
            FloatingText.Spawn("+1", transform.position + Vector3.up * 1.6f, new Color(0.15f, 0.85f, 0.3f), 26f);
        }
    }

    public void ApplyRegen(float duration)
    {
        bonusRegenTimer = duration;
        RegenTimer      = duration;
        regenTimer      = 0f;
    }

    public void TakeDamage(int dmg, Vector3 hitDir = default, string source = "")
    {
        if (currentHealth <= 0) return;
        var ctrl = GetComponent<PlayerController>();
        if (ctrl != null && ctrl.IsDashing) return;
        if (IsInvincible) return;

        currentHealth = Mathf.Max(0, currentHealth - dmg);
        ScoreManager.Instance?.ResetCombo();
        AchievementManager.Instance?.OnPlayerDamaged();
        CameraShake.Instance?.Shake(0.22f, 0.22f);

        if (hitDir != default)
        {
            if (ctrl != null) ctrl.ApplyKnockback(hitDir, 5f);
            PlayerHUD.Instance?.ShowDirectionalHit(hitDir);
        }

        if (currentHealth <= 0)
        {
            if (!string.IsNullOrEmpty(source)) LastDeathCause = source;
            DeathRingFX.Spawn(transform.position, new Color(0.9f, 0.1f, 0.1f), 4f);
            SpawnDeathBurst(transform.position);
            AudioManager.Instance?.PlayPlayerDie();
            StartCoroutine(DeathSlowMo());
        }
        else
        {
            AudioManager.Instance?.PlayPlayerHurt();
            StartCoroutine(InvincibilityFrames());
        }
    }

    IEnumerator InvincibilityFrames()
    {
        IsInvincible = true;
        float elapsed = 0f;
        while (elapsed < invincibleDuration)
        {
            // 0.08초 간격으로 렌더러 토글 → 깜빡임
            bool visible = ((int)(elapsed / 0.08f) % 2) == 0;
            foreach (var r in bodyRenderers)
                if (r != null) r.enabled = visible;
            elapsed += Time.deltaTime;
            yield return null;
        }
        foreach (var r in bodyRenderers)
            if (r != null) r.enabled = true;
        IsInvincible = false;
    }

    public void Heal(int amt) { currentHealth = Mathf.Min(maxHealth, currentHealth + amt); }

    static void SpawnDeathBurst(Vector3 pos)
    {
        for (int i = 0; i < 10; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "PlayerDeathParticle";
            go.transform.position   = pos + Vector3.up * 0.8f;
            go.transform.localScale = Vector3.one * Random.Range(0.1f, 0.22f);
            Destroy(go.GetComponent<Collider>());

            float rv = Random.value;
            Color col = rv < 0.4f ? new Color(0.95f, 0.05f, 0.05f) :
                        rv < 0.7f ? new Color(1f, 0.45f, 0.05f) : Color.white;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor",     col);
            mpb.SetColor("_EmissionColor", col * 2f);
            go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = true;
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.5f + 0.4f;
            rb.AddForce(dir.normalized * Random.Range(5f, 13f), ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 20f, ForceMode.Impulse);
            Destroy(go, 1.5f);
        }
    }

    public void ApplyShield(float duration)
    {
        StartCoroutine(ShieldCoroutine(duration));
    }

    System.Collections.IEnumerator ShieldCoroutine(float duration)
    {
        IsInvincible = true;
        IsShielded   = true;
        FloatingText.Spawn("SHIELD!", transform.position + Vector3.up * 2.2f,
                           new Color(0.85f, 0.85f, 1f), 52f);
        CameraShake.Instance?.Shake(0.2f, 0.15f);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            bool pulse = ((int)(elapsed / 0.12f) % 2) == 0;
            foreach (var r in bodyRenderers)
            {
                if (r == null) continue;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", pulse ? new Color(0.7f, 0.8f, 1f) : Color.white);
                r.SetPropertyBlock(mpb);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        foreach (var r in bodyRenderers)
            if (r != null) r.SetPropertyBlock(null);
        IsInvincible = false;
        IsShielded   = false;
    }

    System.Collections.IEnumerator DeathSlowMo()
    {
        foreach (var r in bodyRenderers)
            if (r != null) r.enabled = true;
        IsInvincible = true;

        float elapsed  = 0f;
        float rampTime = 0.35f;
        while (elapsed < rampTime)
        {
            Time.timeScale = Mathf.Lerp(1f, 0.07f, elapsed / rampTime);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        Time.timeScale = 0.07f;

        yield return new WaitForSecondsRealtime(1.1f);

        Time.timeScale = 1f;
        OnDeath?.Invoke();
    }
}
