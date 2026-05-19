using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class ItemSpawner : MonoBehaviour
{
    public static ItemSpawner Instance { get; private set; }

    public float spawnInterval = 18f;
    public int   maxPotions    = 3;
    public float spawnRadius   = 14f;

    private int activeCount;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start() { StartCoroutine(SpawnLoop()); }

    IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(spawnInterval * 0.5f); // initial delay
        int spawnCycle = 0;
        while (true)
        {
            if (!GameManager.IsGameEnded)
            {
                if (activeCount < maxPotions) TrySpawnPotion();
                int wave = EnemySpawner.Instance?.CurrentWave ?? 0;
                if (wave >= 3 && spawnCycle % 3 == 2)
                    TrySpawnScoreMultiplier();
                if (wave >= 2 && spawnCycle % 4 == 3)
                    TrySpawnSpeedBoost();
                if (wave >= 3 && spawnCycle % 5 == 4)
                    TrySpawnAttackBoost();
                if (wave >= 4 && spawnCycle % 7 == 6)
                    TrySpawnShieldBurst();
            }
            spawnCycle++;
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    void TrySpawnPotion()
    {
        Vector3 rand = Random.insideUnitSphere * spawnRadius;
        rand.y = 0f;
        NavMeshHit hit;
        if (!NavMesh.SamplePosition(rand, out hit, 6f, NavMesh.AllAreas)) return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "HealthPotion";
        go.transform.position   = hit.position + Vector3.up * 0.4f;
        go.transform.localScale = Vector3.one * 0.5f;

        // Green glowing color
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor",    new Color(0.1f, 0.85f, 0.25f));
        mpb.SetColor("_EmissionColor", new Color(0f, 0.4f, 0.1f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

        // Replace the default sphere collider with a trigger
        var col = go.GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius    = 1.2f;

        var item = go.AddComponent<ItemPickup>();
        item.healAmount = 30;
        item.bobHeight  = 0.15f;
        item.bobSpeed   = 1.8f;
        item.spinSpeed  = 60f;

        activeCount++;
        StartCoroutine(TrackPotion(go));
    }

    void TrySpawnScoreMultiplier()
    {
        Vector3 rand = Random.insideUnitSphere * spawnRadius;
        rand.y = 0f;
        NavMeshHit hit;
        if (!NavMesh.SamplePosition(rand, out hit, 6f, NavMesh.AllAreas)) return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "ScoreMultiplier";
        go.transform.position   = hit.position + Vector3.up * 0.5f;
        go.transform.localScale = Vector3.one * 0.55f;

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor",    new Color(1f, 0.8f, 0.05f));
        mpb.SetColor("_EmissionColor", new Color(0.8f, 0.5f, 0f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

        var col = go.GetComponent<SphereCollider>();
        col.isTrigger = true; col.radius = 1.2f;

        var item = go.AddComponent<ItemPickup>();
        item.itemType      = ItemPickup.ItemType.ScoreMultiplier;
        item.bobHeight     = 0.2f;
        item.bobSpeed      = 2.5f;
        item.spinSpeed     = 120f;

        Destroy(go, 20f); // auto-expire
    }

    void TrySpawnSpeedBoost()
    {
        Vector3 rand = Random.insideUnitSphere * spawnRadius;
        rand.y = 0f;
        NavMeshHit hit;
        if (!NavMesh.SamplePosition(rand, out hit, 6f, NavMesh.AllAreas)) return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "SpeedBoost";
        go.transform.position   = hit.position + Vector3.up * 0.5f;
        go.transform.localScale = Vector3.one * 0.45f;
        go.transform.rotation   = Quaternion.Euler(0f, 45f, 45f);

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor",     new Color(1f, 0.55f, 0.05f));
        mpb.SetColor("_EmissionColor", new Color(0.8f, 0.3f, 0f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

        var col = go.GetComponent<BoxCollider>();
        col.isTrigger = true;

        var item = go.AddComponent<ItemPickup>();
        item.itemType  = ItemPickup.ItemType.SpeedBoost;
        item.bobHeight = 0.18f;
        item.bobSpeed  = 2.2f;
        item.spinSpeed = 100f;

        Destroy(go, 18f);
    }

    void TrySpawnAttackBoost()
    {
        Vector3 rand = Random.insideUnitSphere * spawnRadius;
        rand.y = 0f;
        NavMeshHit hit;
        if (!NavMesh.SamplePosition(rand, out hit, 6f, NavMesh.AllAreas)) return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "AttackBoost";
        go.transform.position = hit.position + Vector3.up * 0.5f;
        go.transform.localScale = Vector3.one * 0.45f;
        go.transform.rotation   = Quaternion.Euler(35f, 45f, 0f);

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor",     new Color(1f, 0.15f, 0.1f));
        mpb.SetColor("_EmissionColor", new Color(0.7f, 0f, 0f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

        var col = go.GetComponent<BoxCollider>();
        col.isTrigger = true;

        var item = go.AddComponent<ItemPickup>();
        item.itemType  = ItemPickup.ItemType.AttackBoost;
        item.bobHeight = 0.22f;
        item.bobSpeed  = 2.8f;
        item.spinSpeed = 130f;

        Destroy(go, 18f);
    }

    void TrySpawnShieldBurst()
    {
        Vector3 rand = Random.insideUnitSphere * spawnRadius;
        rand.y = 0f;
        NavMeshHit hit;
        if (!NavMesh.SamplePosition(rand, out hit, 6f, NavMesh.AllAreas)) return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "ShieldBurst";
        go.transform.position   = hit.position + Vector3.up * 0.5f;
        go.transform.localScale = Vector3.one * 0.42f;

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor",     new Color(0.75f, 0.8f, 1f));
        mpb.SetColor("_EmissionColor", new Color(0.2f, 0.25f, 0.7f));
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

        var col = go.GetComponent<CapsuleCollider>();
        col.isTrigger = true;

        var item = go.AddComponent<ItemPickup>();
        item.itemType  = ItemPickup.ItemType.ShieldBurst;
        item.bobHeight = 0.2f;
        item.bobSpeed  = 2.0f;
        item.spinSpeed = 80f;

        Destroy(go, 20f);
    }

    IEnumerator TrackPotion(GameObject potion)
    {
        while (potion != null)
            yield return null;
        activeCount = Mathf.Max(0, activeCount - 1);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        new GameObject("ItemSpawner").AddComponent<ItemSpawner>();
    }
}
