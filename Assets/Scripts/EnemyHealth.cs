using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("Stats")]
    public int maxHealth = 90;
    public int currentHealth { get; private set; }

    [Header("Drop")]
    public GameObject dropPrefab   = null;   // ItemPickup 프리팹 연결
    [Range(0f, 1f)]
    public float      dropChance   = 0.4f;

    [Header("Hit Flash")]
    public Color flashColor    = new Color(1f, 0.15f, 0.15f);
    public float flashDuration = 0.12f;

    private Renderer[]            renderers;
    private MaterialPropertyBlock propBlock;
    static readonly int           BaseColorID = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        currentHealth = maxHealth;
        renderers     = GetComponentsInChildren<Renderer>();
        propBlock     = new MaterialPropertyBlock();
    }

    // 보스/원거리 적 생성 시 HP 동적 설정용
    public void SetMaxHealth(int hp)
    {
        maxHealth = hp;
        currentHealth = hp;
    }

    public void TakeDamage(int dmg)
    {
        if (currentHealth <= 0) return;
        bool wasAboveQuarter = currentHealth > maxHealth * 0.25f;
        currentHealth = Mathf.Max(0, currentHealth - dmg);
        ScoreManager.Instance?.AddDamageDealt(dmg);
        if (wasAboveQuarter && currentHealth > 0 && currentHealth <= maxHealth * 0.25f)
            gameObject.SendMessage("OnLowHealth", SendMessageOptions.DontRequireReceiver);

        Vector3 textPos  = transform.position + Vector3.up * (1.4f + Random.Range(-0.2f, 0.3f));
        float   textSize = dmg > 60 ? 62f : dmg > 35 ? 52f : 42f;
        FloatingText.Spawn(dmg.ToString(), textPos, new Color(1f, 0.4f, 0.1f), textSize);

        gameObject.SendMessage("Stagger", SendMessageOptions.DontRequireReceiver);
        StopAllCoroutines();
        StartCoroutine(HitFlash());
        if (currentHealth <= 0)
        {
            TryDrop();
            ScoreManager.Instance?.AddKill();
            ScoreManager.Instance?.TriggerHitStop();
            FloatingText.Spawn("+100", transform.position + Vector3.up * 2f, new Color(1f, 0.9f, 0.2f));
            DeathRingFX.Spawn(transform.position, new Color(1f, 0.3f, 0.1f));
            Color burstCol = GetComponent<RangedEnemyAI>() != null ? new Color(0.6f, 0.1f, 0.9f) :
                             name.Contains("Boss")      ? new Color(1f, 0.35f, 0.0f) :
                             name.Contains("Heavy")     ? new Color(0.38f, 0.42f, 0.52f) :
                             name.Contains("Berserker") ? new Color(0.9f, 0.15f, 0.02f) :
                             new Color(0.9f, 0.25f, 0.05f);
            SpawnDeathBurst(transform.position, burstCol);
            var ai = GetComponent<EnemyAI>();
            if (name.Contains("Boss") && ai != null && ai.IsPhase3Active)
                AchievementManager.Instance?.OnBossPhase3Killed();
            if (name.Contains("Berserker"))
                AchievementManager.Instance?.OnBerserkerKilled();
            AudioManager.Instance?.PlayEnemyDie();
            var deathPos = transform.position;
            gameObject.SendMessage("Die", SendMessageOptions.DontRequireReceiver);
            StartCoroutine(CheckLastKill(deathPos));
        }
        else
        {
            AudioManager.Instance?.PlayEnemyHurt();
        }
    }

    void TryDrop()
    {
        if (name.Contains("Boss"))
        {
            SpawnBossLoot();
            return;
        }
        // Rare specialty drop (8% chance on any enemy)
        if (Random.value < 0.08f)
        {
            if (Random.value < 0.5f)
                SpawnXpCrystal(transform.position + Vector3.up * 0.5f);
            else
                SpawnRegenOrb(transform.position + Vector3.up * 0.5f);
            return;
        }
        if (dropPrefab == null || Random.value > dropChance) return;
        var pos = transform.position + Vector3.up * 0.5f;
        Instantiate(dropPrefab, pos, Quaternion.identity);
    }

    static void SpawnXpCrystal(Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "XpCrystalDrop";
        go.transform.position   = pos;
        go.transform.localScale = Vector3.one * 0.42f;
        var sc       = go.GetComponent<BoxCollider>();
        sc.isTrigger = true;
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.15f, 0.9f, 1f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
        var item      = go.AddComponent<ItemPickup>();
        item.itemType = ItemPickup.ItemType.XpCrystal;
        item.bobHeight = 0.25f; item.bobSpeed = 2.5f; item.spinSpeed = 100f;
    }

    static void SpawnRegenOrb(Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "RegenOrbDrop";
        go.transform.position   = pos;
        go.transform.localScale = Vector3.one * 0.45f;
        var sc       = go.GetComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius    = 1.1f;
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.1f, 0.75f, 0.3f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
        var item      = go.AddComponent<ItemPickup>();
        item.itemType = ItemPickup.ItemType.RegenOrb;
        item.bobHeight = 0.2f; item.bobSpeed = 2.2f; item.spinSpeed = 70f;
    }

    void SpawnBossLoot()
    {
        var types = new[] {
            ItemPickup.ItemType.HealthPotion,
            ItemPickup.ItemType.ScoreMultiplier,
            ItemPickup.ItemType.XpCrystal,
            ItemPickup.ItemType.RegenOrb
        };
        for (int i = 0; i < 4; i++)
        {
            Vector2 off = Random.insideUnitCircle * 2.2f;
            Vector3 pos = transform.position + new Vector3(off.x, 0.5f, off.y);

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BossLoot";
            go.transform.position   = pos;
            go.transform.localScale = Vector3.one * 0.5f;

            var sc       = go.GetComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius    = 1.2f;

            var item     = go.AddComponent<ItemPickup>();
            item.itemType   = types[i];
            item.healAmount = 50;
            item.bobHeight  = 0.2f;
            item.bobSpeed   = 2f;
            item.spinSpeed  = 80f;

            // Color by type
            Color col = item.itemType switch
            {
                ItemPickup.ItemType.ScoreMultiplier => new Color(1f, 0.9f, 0.1f),
                ItemPickup.ItemType.XpCrystal       => new Color(0.15f, 0.9f, 1f),
                ItemPickup.ItemType.AttackBoost      => new Color(1f, 0.25f, 0.1f),
                _                                   => new Color(0.15f, 1f, 0.35f),
            };
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", col);
            go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
        }
    }

    static void SpawnDeathBurst(Vector3 pos, Color col)
    {
        const int count = 6;
        for (int i = 0; i < count; i++)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "DeathParticle";
            cube.transform.position   = pos + Vector3.up * 0.8f;
            cube.transform.localScale = Vector3.one * Random.Range(0.07f, 0.16f);
            Destroy(cube.GetComponent<Collider>());

            Color tinted = col * Random.Range(0.8f, 1.1f);
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", tinted);
            cube.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

            var rb  = cube.AddComponent<Rigidbody>();
            rb.useGravity = true;
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) + 0.3f;
            rb.AddForce(dir.normalized * Random.Range(3.5f, 7f), ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 12f, ForceMode.Impulse);

            Destroy(cube, 0.75f);
        }
    }

    IEnumerator CheckLastKill(Vector3 pos)
    {
        yield return null; // wait one frame for aliveEnemies list to update
        var spawner = EnemySpawner.Instance;
        if (spawner != null && spawner.AliveEnemyCount == 0 && !spawner.IsSpawning && !GameManager.IsGameEnded)
            WaveEndVFX.Instance?.TriggerLastKillEffect(pos);
    }

    IEnumerator HitFlash()
    {
        propBlock.SetColor(BaseColorID, flashColor);
        foreach (var r in renderers)
            r.SetPropertyBlock(propBlock);

        yield return new WaitForSeconds(flashDuration);

        // null 전달로 프로퍼티 블록 제거 → 머티리얼 원본 색 복원
        foreach (var r in renderers)
            r.SetPropertyBlock(null);
    }
}
