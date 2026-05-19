using UnityEngine;

// 팔/손 뼈에 부착. Collider(isTrigger)와 함께 사용.
// Animation Event → EnableHitbox(팔 내려오기 시작) / DisableHitbox(스윙 끝)
[RequireComponent(typeof(Collider))]
public class EnemyHitbox : MonoBehaviour
{
    private EnemyAI  ai;
    private Collider col;
    private bool     hitThisSwing;

    void Awake()
    {
        ai            = GetComponentInParent<EnemyAI>();
        col           = GetComponent<Collider>();
        col.isTrigger = true;
        col.enabled   = false;
    }

    public void Activate()
    {
        hitThisSwing = false;
        col.enabled  = true;
    }

    public void Deactivate()
    {
        col.enabled = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (hitThisSwing) return;
        if (!other.CompareTag("Player")) return;

        var ph = other.GetComponent<PlayerHealth>()
              ?? other.GetComponentInParent<PlayerHealth>();
        if (ph == null) return;

        hitThisSwing = true;
        Deactivate();
        ai?.DealAttackDamage(ph);
    }
}
