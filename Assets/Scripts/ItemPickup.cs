using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public static readonly List<ItemPickup> All = new();

    public enum ItemType { HealthPotion, ScoreMultiplier, SpeedBoost, AttackBoost, ShieldBurst, XpCrystal, RegenOrb }

    public ItemType itemType       = ItemType.HealthPotion;
    public int      healAmount     = 30;
    public float    multiplierTime = 12f;
    public float    bobSpeed    = 2f;
    public float    bobHeight   = 0.3f;
    public float    spinSpeed   = 90f;

    private Vector3   startPos;
    private Transform playerTrans;
    float MagnetRange => 5f + (SkillTreeManager.Instance?.GetTotalBonus(StatType.ItemMagnetRange) ?? 0f);

    void OnEnable()  { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() => All.Remove(this);
    void OnDestroy() => All.Remove(this);

    void Start()
    {
        startPos = transform.position;
        var p = GameObject.FindWithTag("Player");
        if (p != null) playerTrans = p.transform;
        var lightGO = new GameObject("ItemGlow");
        lightGO.transform.SetParent(transform, false);
        lightGO.transform.localPosition = Vector3.up * 0.3f;
        var lt      = lightGO.AddComponent<Light>();
        lt.type     = LightType.Point;
        lt.range    = 3.2f;
        lt.intensity = 0.85f;
        lt.shadows  = LightShadows.None;
        lt.color    = itemType switch
        {
            ItemType.SpeedBoost      => new Color(1f, 0.65f, 0.1f),
            ItemType.AttackBoost     => new Color(1f, 0.2f, 0.1f),
            ItemType.ShieldBurst     => new Color(0.4f, 0.6f, 1f),
            ItemType.ScoreMultiplier => new Color(1f, 0.9f, 0.1f),
            ItemType.XpCrystal       => new Color(0.15f, 0.9f, 1f),
            ItemType.RegenOrb        => new Color(0.1f, 0.75f, 0.25f),
            _                        => new Color(0.2f, 1f, 0.4f),
        };
    }

    void Update()
    {
        if (playerTrans != null)
        {
            float dist = Vector3.Distance(transform.position, playerTrans.position);
            if (dist < MagnetRange)
            {
                float t = 1f - dist / MagnetRange;
                float pullSpeed = Mathf.Lerp(0f, 12f, t * t);
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    playerTrans.position + Vector3.up * 0.7f,
                    pullSpeed * Time.deltaTime);
                startPos = new Vector3(transform.position.x, transform.position.y, transform.position.z);
                return;
            }
        }
        // Bob up-down + spin so it's easy to spot
        float y = startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(transform.position.x, y, transform.position.z);
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        var ph = other.GetComponent<PlayerHealth>();
        if (ph == null) ph = other.GetComponentInParent<PlayerHealth>();
        if (ph == null) return;

        if (itemType == ItemType.HealthPotion)
        {
            ph.Heal(healAmount);
            FloatingText.Spawn($"+{healAmount} HP", transform.position, new Color(0.2f, 1f, 0.3f));
        }
        else if (itemType == ItemType.ScoreMultiplier)
        {
            ScoreManager.Instance?.ActivateMultiplier(multiplierTime);
            FloatingText.Spawn("2x SCORE!", transform.position + Vector3.up, new Color(1f, 0.85f, 0.1f), 60f);
        }
        else if (itemType == ItemType.SpeedBoost)
        {
            var ctrl = other.GetComponent<PlayerController>();
            if (ctrl == null) ctrl = other.GetComponentInParent<PlayerController>();
            ctrl?.ApplySpeedBoost(1.6f, 8f);
        }
        else if (itemType == ItemType.AttackBoost)
        {
            var atk = other.GetComponent<PlayerAttack>();
            if (atk == null) atk = other.GetComponentInParent<PlayerAttack>();
            atk?.ApplyAttackBoost(2f, 8f);
        }
        else if (itemType == ItemType.ShieldBurst)
        {
            var healthComp = other.GetComponent<PlayerHealth>();
            if (healthComp == null) healthComp = other.GetComponentInParent<PlayerHealth>();
            healthComp?.ApplyShield(3f);
        }
        else if (itemType == ItemType.XpCrystal)
        {
            PlayerProgression.Instance?.ApplyXpCrystal();
            FloatingText.Spawn("XP CRYSTAL!", transform.position + Vector3.up, new Color(0.15f, 0.9f, 1f), 56f);
        }
        else if (itemType == ItemType.RegenOrb)
        {
            ph.ApplyRegen(15f);
            FloatingText.Spawn("REGEN+", transform.position + Vector3.up, new Color(0.2f, 1f, 0.5f), 52f);
        }

        AchievementManager.Instance?.OnItemPickup(itemType);
        AudioManager.Instance?.PlayPickup();
        Destroy(gameObject);
    }
}
