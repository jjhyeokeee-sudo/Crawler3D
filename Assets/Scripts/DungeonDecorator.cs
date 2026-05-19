using UnityEngine;
using UnityEngine.AI;

public class DungeonDecorator : MonoBehaviour
{
    [Header("Props")]
    public int  pillarCount = 6;
    public int  barrelCount = 8;
    public int  torchCount  = 5;
    public int  runeCount   = 4;
    public int  bonesCount  = 6;
    public float spawnRadius = 16f;

    void Start()
    {
        for (int i = 0; i < pillarCount; i++) TrySpawnPillar();
        for (int i = 0; i < barrelCount; i++) TrySpawnBarrel();
        for (int i = 0; i < torchCount;  i++) TrySpawnTorch();
        for (int i = 0; i < runeCount;   i++) TrySpawnRune();
        for (int i = 0; i < bonesCount;  i++) TrySpawnBones();
        SpawnArenaTorches();
    }

    Vector3? RandomNavPoint()
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            Vector2 r2  = Random.insideUnitCircle * spawnRadius;
            Vector3 pos = new Vector3(r2.x, 0f, r2.y);
            NavMeshHit hit;
            if (NavMesh.SamplePosition(pos, out hit, 5f, NavMesh.AllAreas))
            {
                if (!Physics.CheckSphere(hit.position, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                    return hit.position;
            }
        }
        return null;
    }

    void TrySpawnPillar()
    {
        var p = RandomNavPoint(); if (p == null) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Pillar";
        go.transform.position   = p.Value;
        go.transform.localScale = new Vector3(0.6f, 2.5f, 0.6f);
        SetColor(go, new Color(0.22f, 0.20f, 0.18f));

        // Dim atmospheric light at pillar top
        var lightGO = new GameObject("PillarLight");
        lightGO.transform.SetParent(go.transform, false);
        lightGO.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        var lt      = lightGO.AddComponent<Light>();
        lt.type     = LightType.Point;
        lt.color    = new Color(0.55f, 0.45f, 0.35f);
        lt.range    = 4.5f;
        lt.intensity = 0.28f;
        lt.shadows  = LightShadows.None;
    }

    void TrySpawnBarrel()
    {
        var p = RandomNavPoint(); if (p == null) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Barrel";
        go.transform.position   = p.Value + Vector3.up * 0.55f;
        go.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
        SetColor(go, new Color(0.38f, 0.24f, 0.10f));
    }

    void TrySpawnRune()
    {
        var p = RandomNavPoint(); if (p == null) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Rune";
        go.transform.position   = p.Value + Vector3.up * 0.01f;
        go.transform.localScale = new Vector3(Random.Range(1.4f, 2.2f), 0.01f, Random.Range(1.4f, 2.2f));
        Destroy(go.GetComponent<Collider>());

        Color[] palette = {
            new Color(0.3f, 0f, 0.8f),
            new Color(0f, 0.4f, 0.85f),
            new Color(0.6f, 0f, 0.35f),
        };
        Color col = palette[Random.Range(0, palette.Length)];
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor",     col * 0.35f);
        mpb.SetColor("_EmissionColor", col * 1.6f);
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
    }

    void TrySpawnBones()
    {
        var p = RandomNavPoint(); if (p == null) return;
        int count = Random.Range(2, 4);
        for (int i = 0; i < count; i++)
        {
            Vector2 off = Random.insideUnitCircle * 0.5f;
            var bone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bone.name = "Bone";
            bone.transform.position   = p.Value + new Vector3(off.x, 0.04f, off.y);
            bone.transform.rotation   = Quaternion.Euler(0f, Random.Range(0f, 360f), Random.Range(-12f, 12f));
            bone.transform.localScale = new Vector3(Random.Range(0.06f, 0.11f), 0.05f, Random.Range(0.22f, 0.42f));
            Destroy(bone.GetComponent<Collider>());
            SetColor(bone, new Color(0.82f, 0.78f, 0.7f));
        }
    }

    void SpawnArenaTorches()
    {
        int count = 8;
        float r = spawnRadius * 0.88f;
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
            NavMeshHit hit;
            if (NavMesh.SamplePosition(pos, out hit, 4f, NavMesh.AllAreas))
                SpawnTorchAt(hit.position);
        }
    }

    void SpawnTorchAt(Vector3 pos)
    {
        var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stick.name = "Torch";
        stick.transform.position   = pos + Vector3.up * 0.6f;
        stick.transform.localScale = new Vector3(0.09f, 0.6f, 0.09f);
        SetColor(stick, new Color(0.3f, 0.18f, 0.05f));

        var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flame.name = "Flame";
        flame.transform.SetParent(stick.transform, false);
        flame.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        flame.transform.localScale    = new Vector3(2f, 2f, 2f);
        Destroy(flame.GetComponent<Collider>());

        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor",     new Color(1f, 0.5f, 0.05f));
        mpb.SetColor("_EmissionColor", new Color(2f, 0.8f, 0f));
        flame.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

        Destroy(stick.GetComponent<Collider>());
        var sc = stick.AddComponent<SphereCollider>();
        sc.radius = 0.8f;

        stick.AddComponent<FlameFlicker>();
    }

    void TrySpawnTorch()
    {
        var p = RandomNavPoint(); if (p == null) return;
        SpawnTorchAt(p.Value);
    }

    static void SetColor(GameObject go, Color color)
    {
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_BaseColor", color);
        go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        var existing = FindObjectOfType<DungeonDecorator>();
        if (existing != null) return;
        new GameObject("DungeonDecorator").AddComponent<DungeonDecorator>();
    }
}
