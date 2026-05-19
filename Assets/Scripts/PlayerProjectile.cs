using UnityEngine;

public class PlayerProjectile : MonoBehaviour
{
    public Vector3 direction;
    public float   speed          = 20f;
    public int     damage         = 30;
    public float   critChance     = 0.2f;
    public float   critMultiplier = 2f;

    private bool hit;

    void Update()
    {
        if (hit) return;
        transform.position += direction * speed * Time.deltaTime;
    }

    void OnTriggerEnter(Collider other)
    {
        if (hit) return;
        var eh = other.GetComponentInParent<EnemyHealth>();
        if (eh == null) return;

        hit = true;

        bool isCrit   = Random.value < critChance;
        int  finalDmg = isCrit ? Mathf.RoundToInt(damage * critMultiplier) : damage;
        eh.TakeDamage(finalDmg);
        ScoreManager.Instance?.IncrementCombo();

        if (isCrit)
        {
            FloatingText.Spawn("CRITICAL!", eh.transform.position + Vector3.up * 2.5f,
                               new Color(1f, 0.9f, 0.1f), 56f);
            AudioManager.Instance?.PlayCritHit();
            AchievementManager.Instance?.OnCritHit();
        }

        DeathRingFX.Spawn(transform.position, new Color(0.35f, 0.6f, 1f), 1.8f);
        Destroy(gameObject);
    }
}
