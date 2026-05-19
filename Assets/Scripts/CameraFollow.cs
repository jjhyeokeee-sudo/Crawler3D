using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3   offset     = new Vector3(0f, 14f, -7f);
    public float     smooth     = 8f;
    public float     zoomSmooth = 1.8f;

    private float baseY;
    private float baseZ;

    void Start()
    {
        baseY = offset.y;
        baseZ = offset.z;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // 주변 적 수와 보스 존재 여부에 따라 줌 아웃
        int  nearby      = 0;
        bool bossPresent = false;
        var  spawner     = EnemySpawner.Instance;
        if (spawner != null)
        {
            foreach (var e in spawner.AliveEnemies)
            {
                if (e == null) continue;
                if (Vector3.Distance(target.position, e.transform.position) <= 12f)
                    nearby++;
                if (e.name == "BossEnemy") bossPresent = true;
            }
        }

        float extraY = bossPresent ? 5f : nearby > 4 ? 2.5f : nearby > 2 ? 1.2f : 0f;
        float extraZ = bossPresent ? 2.5f : nearby > 4 ? 1.2f : 0f;

        offset.y = Mathf.Lerp(offset.y, baseY + extraY, zoomSmooth * Time.deltaTime);
        offset.z = Mathf.Lerp(offset.z, baseZ - extraZ, zoomSmooth * Time.deltaTime);

        Vector3 desired = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desired, smooth * Time.deltaTime);
        transform.LookAt(target.position + Vector3.up * 0.5f);
    }
}
