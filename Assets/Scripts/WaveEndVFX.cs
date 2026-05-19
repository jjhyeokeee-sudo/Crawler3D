using System.Collections;
using UnityEngine;

public class WaveEndVFX : MonoBehaviour
{
    public static WaveEndVFX Instance { get; private set; }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void TriggerLastKillEffect(Vector3 pos)
    {
        StartCoroutine(SlowMoThenCelebrate(pos));
    }

    IEnumerator SlowMoThenCelebrate(Vector3 pos)
    {
        Time.timeScale = 0.2f;
        yield return new WaitForSecondsRealtime(0.45f);
        Time.timeScale = 1f;

        SpawnCelebration(pos);
    }

    void SpawnCelebration(Vector3 pos)
    {
        Color[] cols = {
            new Color(1f, 0.9f, 0.1f),
            new Color(0.2f, 0.9f, 0.3f),
            new Color(0.3f, 0.7f, 1f),
            new Color(1f, 0.3f, 0.9f),
            new Color(1f, 0.5f, 0.1f)
        };

        for (int i = 0; i < 18; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ConfettiDot";
            go.transform.position  = pos + Vector3.up * 1.2f;
            go.transform.localScale = Vector3.one * Random.Range(0.08f, 0.22f);
            Destroy(go.GetComponent<Collider>());

            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", cols[i % cols.Length]);
            go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);

            var dot = go.AddComponent<ConfettiDot>();
            float angle  = Random.Range(0f, Mathf.PI * 2f);
            float spread = Random.Range(1.5f, 4f);
            dot.vel = new Vector3(
                Mathf.Cos(angle) * spread,
                Random.Range(4f, 8f),
                Mathf.Sin(angle) * spread);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        new GameObject("WaveEndVFX").AddComponent<WaveEndVFX>();
    }
}
