using System;
using UnityEngine;

public enum StatType
{
    MaxHP, AttackDamage, MoveSpeed, DashCooldown, AttackCooldown,
    CritChance, CritMultiplier, SkillDamage, SkillCooldown, SlamDamage,
    RegenInterval, ItemMagnetRange
}

public enum NodeBranch { Root, Strength, Fire, Agility, Lightning, Magic, Water, Luck, Dark, Cross }

[Serializable]
public class StatBonus
{
    public StatType type;
    public float    value;
    public StatBonus(StatType t, float v) { type = t; value = v; }
}

[Serializable]
public class SkillNode
{
    public string      id;
    public string      displayName;
    public string      description;
    public int         cost          = 1;
    public Vector2     uiPos;
    public string[]    prerequisites = Array.Empty<string>();
    public StatBonus[] bonuses       = Array.Empty<StatBonus>();
    public NodeBranch  branch;
    public bool        isNotable;
}
