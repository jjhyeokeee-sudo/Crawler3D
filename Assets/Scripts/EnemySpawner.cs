using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance { get; private set; }

    [Header("Prefab")]
    public GameObject enemyPrefab;

    [Header("Spawn Points")]
    public Transform[] spawnPoints;

    [Header("Wave Settings")]
    public int   totalWaves        = 5;
    public int   baseEnemyCount    = 3;
    public int   enemyCountPerWave = 2;
    public float timeBetweenSpawns = 0.6f;
    public float timeBetweenWaves  = 3f;

    [Header("Boss Wave (last wave)")]
    public bool  enableBossWave      = true;
    public float bossScaleMultiplier = 1.6f;  // 프리팹 기본 스케일에 곱해짐
    public int   bossHealth          = 300;
    public int   bossDamage          = 30;

    public int  CurrentWave      { get; private set; }
    public bool IsSpawning       { get; private set; }
    public int  AliveEnemyCount  => AliveCount();

    private readonly List<GameObject> aliveEnemies = new();
    public System.Collections.Generic.IReadOnlyList<GameObject> AliveEnemies => aliveEnemies;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        GameSettings.Load();
        baseEnemyCount = Mathf.Max(1, baseEnemyCount + GameSettings.BaseEnemyCountMod);
        StartCoroutine(RunWaves());
    }

    IEnumerator RunWaves()
    {
        // 게임 시작 카운트다운
        if (GameManager.Instance != null)
        {
            yield return new WaitForSeconds(0.5f);
            for (int i = 3; i >= 1; i--)
            {
                GameManager.Instance.ShowBonus(i.ToString());
                yield return new WaitForSeconds(1f);
            }
            GameManager.Instance.ShowBonus("FIGHT!");
            yield return new WaitForSeconds(0.55f);
        }

        for (int w = 1; w <= totalWaves; w++)
        {
            CurrentWave = w;
            Debug.Log($"[GAME] Wave {w} started");
            GameManager.Instance?.OnWaveStart(w);

            yield return StartCoroutine(SpawnWave());
            yield return new WaitUntil(() => AliveCount() == 0);

            Debug.Log($"[GAME] Wave {w} cleared (alive={AliveCount()})");
            GameManager.Instance?.OnWaveEnd(w);

            if (w < totalWaves)
            {
                float rem = timeBetweenWaves;
                while (rem > 0f)
                {
                    GameManager.Instance?.OnWaveCountdown(Mathf.CeilToInt(rem));
                    float wait = Mathf.Min(rem, 1f);
                    yield return new WaitForSeconds(wait);
                    rem -= wait;
                }
                GameManager.Instance?.OnWaveCountdown(0);
            }
        }

        if (GameSettings.EndlessMode)
            yield return StartCoroutine(RunEndlessWaves());
        else
            GameManager.Instance?.OnAllWavesCleared();
    }

    IEnumerator RunEndlessWaves()
    {
        int bonus = 0;
        while (true)
        {
            bonus++;
            int w = totalWaves + bonus;
            CurrentWave = w;
            GameManager.Instance?.OnWaveStart(w);

            yield return StartCoroutine(SpawnWave());
            yield return new WaitUntil(() => AliveCount() == 0);

            GameManager.Instance?.OnWaveEnd(w);
            ScoreManager.Instance?.AddWaveBonus(w);
            AchievementManager.Instance?.OnEndlessWave(bonus);

            float rem = timeBetweenWaves;
            while (rem > 0f)
            {
                GameManager.Instance?.OnWaveCountdown(Mathf.CeilToInt(rem));
                yield return new WaitForSeconds(Mathf.Min(rem, 1f));
                rem -= 1f;
            }
            GameManager.Instance?.OnWaveCountdown(0);
        }
    }

    IEnumerator SpawnWave()
    {
        IsSpawning = true;
        int count = Mathf.Min(baseEnemyCount + (CurrentWave - 1) * enemyCountPerWave, 20);
        bool isBossWave = enableBossWave && !GameSettings.EndlessMode && CurrentWave == totalWaves;
        Debug.Log($"[GAME] SpawnWave W{CurrentWave}: count={count} boss={isBossWave}");
        // 엔드리스 모드에서는 5웨이브마다 보스 웨이브
        if (GameSettings.EndlessMode && CurrentWave > totalWaves && (CurrentWave - totalWaves) % 5 == 0)
            isBossWave = true;
        const float warnT = 0.55f;

        for (int i = 0; i < count; i++)
        {
            if (spawnPoints == null || spawnPoints.Length == 0) break;
            var pt = spawnPoints[Random.Range(0, spawnPoints.Length)];

            AudioManager.Instance?.PlayEnemySpawn();
            if (isBossWave && i == 0)
            {
                StartCoroutine(SpawnWarningEffect(pt.position, warnT, new Color(1f, 0.1f, 0.05f)));
                yield return new WaitForSeconds(warnT);
                SpawnBoss(pt);
            }
            else if (!isBossWave && CurrentWave >= 4 && i % 4 == 3)
            {
                StartCoroutine(SpawnWarningEffect(pt.position, warnT, new Color(0.4f, 0.45f, 0.55f)));
                yield return new WaitForSeconds(warnT);
                SpawnHeavyEnemy(pt);
            }
            else if (!isBossWave && CurrentWave >= 3 && i % 3 == 2)
            {
                StartCoroutine(SpawnWarningEffect(pt.position, warnT, new Color(0.6f, 0.1f, 0.9f)));
                yield return new WaitForSeconds(warnT);
                SpawnRangedEnemy(pt);
            }
            else if (!isBossWave && CurrentWave >= 2 && i % 5 == 4)
            {
                StartCoroutine(SpawnWarningEffect(pt.position, warnT, new Color(1f, 0.2f, 0.02f)));
                yield return new WaitForSeconds(warnT);
                SpawnBerserker(pt);
            }
            else if (!isBossWave && CurrentWave >= 2 && i % 7 == 6)
            {
                StartCoroutine(SpawnWarningEffect(pt.position, warnT, new Color(1f, 0.55f, 0.05f)));
                yield return new WaitForSeconds(warnT);
                SpawnBomber(pt);
            }
            else
            {
                StartCoroutine(SpawnWarningEffect(pt.position, warnT, new Color(1f, 0.35f, 0f)));
                yield return new WaitForSeconds(warnT);
                SpawnOne(pt);
            }

            yield return new WaitForSeconds(timeBetweenSpawns);
        }
        IsSpawning = false;
    }

    IEnumerator SpawnWarningEffect(Vector3 pos, float duration, Color ringColor = default)
    {
        if (ringColor == default) ringColor = new Color(1f, 0.35f, 0f);
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "SpawnWarning";
        ring.transform.position = pos + Vector3.up * 0.04f;
        Destroy(ring.GetComponent<Collider>());

        var mr  = ring.GetComponent<MeshRenderer>();
        var mpb = new MaterialPropertyBlock();
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t      = elapsed / duration;
            float pulse  = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 5f);
            float radius = Mathf.Lerp(0.8f, 1.6f, t);
            ring.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            mpb.SetColor("_BaseColor", new Color(ringColor.r, ringColor.g, ringColor.b, pulse * 0.8f));
            mr.SetPropertyBlock(mpb);
            elapsed += Time.deltaTime;
            yield return null;
        }
        Destroy(ring);
    }

    void SpawnOne(Transform pt)
    {
        if (enemyPrefab == null) return;
        var obj = Instantiate(enemyPrefab, pt.position, pt.rotation);
        ApplyWaveScaling(obj);
        aliveEnemies.Add(obj);
    }

    void SpawnBoss(Transform pt)
    {
        if (enemyPrefab == null) return;
        CameraShake.Instance?.Shake(0.9f, 0.55f);
        var obj = Instantiate(enemyPrefab, pt.position, pt.rotation);
        obj.name = "BossEnemy";
        obj.transform.localScale = enemyPrefab.transform.localScale * bossScaleMultiplier;

        // 엔드리스 보스는 등장할 때마다 40%씩 강해짐
        int   endlessBossIndex = (GameSettings.EndlessMode && CurrentWave > totalWaves)
                                 ? (CurrentWave - totalWaves) / 5 : 0;
        float endlessScale     = 1f + endlessBossIndex * 0.4f;

        int scaledBossHP = Mathf.RoundToInt(bossHealth * GameSettings.EnemyHealthMult * endlessScale);
        obj.GetComponent<EnemyHealth>()?.SetMaxHealth(scaledBossHP);
        obj.AddComponent<BossHealthUI>();

        var ai = obj.GetComponent<EnemyAI>();
        if (ai != null)
        {
            ai.attackDamage   = Mathf.RoundToInt(bossDamage * endlessScale);
            ai.attackRange    = 3.5f;
            ai.detectionRange = 18f;
            ai.chaseSpeed     = Mathf.Min(4.5f + endlessBossIndex * 0.5f, 9f);
            ai.attackCooldown = Mathf.Max(2f  - endlessBossIndex * 0.15f, 0.8f);
        }

        aliveEnemies.Add(obj);
    }

    void SpawnHeavyEnemy(Transform pt)
    {
        if (enemyPrefab == null) return;
        var obj = Instantiate(enemyPrefab, pt.position, pt.rotation);
        obj.name = "HeavyEnemy";
        FloatingText.Spawn("HEAVY!", pt.position + Vector3.up * 3f, new Color(0.55f, 0.6f, 0.7f), 46f);
        obj.transform.localScale = enemyPrefab.transform.localScale * 1.3f;

        obj.GetComponent<EnemyHealth>()?.SetMaxHealth(180);

        var ai = obj.GetComponent<EnemyAI>();
        if (ai != null)
        {
            ai.attackDamage   = 25;
            ai.chaseSpeed     = 3.0f;
            ai.patrolSpeed    = 1.2f;
            ai.attackCooldown = 2.5f;
        }

        // 짙은 회색으로 색상 구분
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.25f, 0.25f, 0.3f));
        foreach (var r in obj.GetComponentsInChildren<Renderer>())
            r.SetPropertyBlock(mpb);

        ApplyWaveScaling(obj);
        aliveEnemies.Add(obj);
    }

    void SpawnRangedEnemy(Transform pt)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "RangedEnemy";
        go.transform.position    = pt.position;
        go.transform.rotation    = pt.rotation;
        go.transform.localScale  = new Vector3(0.85f, 0.85f, 0.85f);

        // 짙은 붉은색으로 일반 적과 구분
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.55f, 0.1f, 0.05f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

        var agent = go.AddComponent<NavMeshAgent>();
        agent.radius          = 0.4f;
        agent.height          = 1.7f;
        agent.speed           = 3.5f;
        agent.acceleration    = 12f;
        agent.angularSpeed    = 200f;
        agent.stoppingDistance = 5f;

        var health = go.AddComponent<EnemyHealth>();
        health.SetMaxHealth(60);
        health.dropChance = 0.5f;

        go.AddComponent<EnemyHealthBar>();
        go.AddComponent<RangedEnemyAI>();

        ApplyWaveScaling(go);
        aliveEnemies.Add(go);
    }

    void SpawnBerserker(Transform pt)
    {
        if (enemyPrefab == null) return;
        var obj = Instantiate(enemyPrefab, pt.position, pt.rotation);
        obj.name = "BerserkerEnemy";
        FloatingText.Spawn("BERSERKER!", pt.position + Vector3.up * 3f, new Color(1f, 0.25f, 0.05f), 48f);
        obj.transform.localScale = enemyPrefab.transform.localScale * 0.88f;

        obj.GetComponent<EnemyHealth>()?.SetMaxHealth(55);

        var ai = obj.GetComponent<EnemyAI>();
        if (ai != null)
        {
            ai.attackDamage   = 22;
            ai.chaseSpeed     = 6.5f;
            ai.patrolSpeed    = 2.5f;
            ai.attackCooldown = 0.9f;
            ai.detectionRange = 16f;
        }

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(0.8f, 0.2f, 0.02f));
        foreach (var r in obj.GetComponentsInChildren<Renderer>())
            r.SetPropertyBlock(mpb);

        // Berserker speed trail
        var trailGO = new GameObject("BerserkerTrail");
        trailGO.transform.SetParent(obj.transform, false);
        trailGO.transform.localPosition = Vector3.zero;
        var trail        = trailGO.AddComponent<TrailRenderer>();
        trail.time       = 0.2f;
        trail.startWidth = 0.35f;
        trail.endWidth   = 0f;
        trail.material   = new Material(Shader.Find("Sprites/Default"));
        trail.startColor = new Color(1f, 0.2f, 0.05f, 0.55f);
        trail.endColor   = new Color(1f, 0.2f, 0.05f, 0f);
        trail.shadowCastingMode    = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows       = false;
        trail.generateLightingData = false;
        trail.emitting             = false;
        obj.GetComponent<EnemyAI>()?.SetBerserkerTrail(trail);

        ApplyWaveScaling(obj);
        aliveEnemies.Add(obj);
    }

    void SpawnBomber(Transform pt)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "BomberEnemy";
        go.transform.position   = pt.position;
        go.transform.rotation   = pt.rotation;
        go.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);

        FloatingText.Spawn("BOMBER!", pt.position + Vector3.up * 3f, new Color(1f, 0.45f, 0.05f), 48f);

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", new Color(1f, 0.3f, 0.02f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

        var agent = go.AddComponent<NavMeshAgent>();
        agent.radius           = 0.38f;
        agent.height           = 1.6f;
        agent.speed            = 4.5f;
        agent.acceleration     = 22f;
        agent.angularSpeed     = 360f;
        agent.stoppingDistance = 0f;

        var health = go.AddComponent<EnemyHealth>();
        health.SetMaxHealth(45);
        health.dropChance = 0.3f;

        go.AddComponent<EnemyHealthBar>();
        go.AddComponent<BomberAI>();

        ApplyWaveScaling(go);
        aliveEnemies.Add(go);
    }

    public void SpawnMinion(Vector3 position)
    {
        NavMeshHit hit;
        Vector3 offset = Random.insideUnitSphere * 2.5f;
        offset.y = 0f;
        Vector3 spawnPos = position + offset;
        if (!NavMesh.SamplePosition(spawnPos, out hit, 4f, NavMesh.AllAreas)) return;

        if (enemyPrefab != null)
        {
            var obj = Instantiate(enemyPrefab, hit.position, Random.rotation);
            obj.name = "BossMinion";
            obj.transform.localScale = enemyPrefab.transform.localScale * 0.65f;
            obj.GetComponent<EnemyHealth>()?.SetMaxHealth(40);

            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", new Color(0.55f, 0.05f, 0.55f));
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
                r.SetPropertyBlock(mpb);

            var ai = obj.GetComponent<EnemyAI>();
            if (ai != null)
            {
                ai.attackDamage   = 8;
                ai.chaseSpeed     = 5.5f;
                ai.attackCooldown = 1.8f;
            }
            aliveEnemies.Add(obj);
        }
    }

    void ApplyWaveScaling(GameObject obj)
    {
        float waveMult  = CurrentWave <= 1 ? 1f : 1f + (CurrentWave - 1) * 0.12f;
        float hpMult    = waveMult * GameSettings.EnemyHealthMult;
        float dmgMult   = waveMult * GameSettings.EnemyDamageMult;

        var hp = obj.GetComponent<EnemyHealth>();
        if (hp != null) hp.SetMaxHealth(Mathf.RoundToInt(hp.maxHealth * hpMult));

        var ai = obj.GetComponent<EnemyAI>();
        if (ai != null)
        {
            ai.chaseSpeed   = Mathf.Min(ai.chaseSpeed * waveMult, 7f);
            ai.attackDamage = Mathf.RoundToInt(ai.attackDamage * dmgMult);
        }

        var rai = obj.GetComponent<RangedEnemyAI>();
        if (rai != null)
        {
            rai.shootDamage   = Mathf.RoundToInt(rai.shootDamage  * dmgMult);
            rai.shootCooldown = Mathf.Max(rai.shootCooldown / waveMult, 1.2f);
        }

        var bomber = obj.GetComponent<BomberAI>();
        if (bomber != null)
            bomber.explosionDamage = Mathf.RoundToInt(bomber.explosionDamage * dmgMult);
    }

    int AliveCount()
    {
        aliveEnemies.RemoveAll(e => e == null);
        return aliveEnemies.Count;
    }
}
