using System.Collections.Generic;
using UnityEngine;

public class SkillTreeManager : MonoBehaviour
{
    public static SkillTreeManager Instance { get; private set; }

    public int SkillPoints { get; private set; }

    public static event System.Action OnTreeChanged;

    private List<SkillNode>        allNodes    = new();
    private HashSet<string>        activeNodes = new();
    private Dictionary<string, SkillNode> nodeMap = new();

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildNodes();
        Load();
    }

    // ── Node definitions ──────────────────────────────────────────────────────

    static Vector2 Polar(float deg, float r)
    {
        float rad = deg * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r);
    }

    void BuildNodes()
    {
        Add(Node("root", "시작점", "모든 경로의 출발점", NodeBranch.Root, Vector2.zero, false,
                 new string[0]));

        // ── 힘 (Strength) 0° ──────────────────────────────────────────────
        Add(Node("str_1", "강인한 체력", "최대 체력 +12", NodeBranch.Strength, Polar(0f, 120), false,
                 new[] { "root" }, new StatBonus(StatType.MaxHP, 12)));
        Add(Node("str_2", "타격 강화", "공격력 +4", NodeBranch.Strength, Polar(0f, 210), false,
                 new[] { "str_1" }, new StatBonus(StatType.AttackDamage, 4)));
        Add(Node("str_3", "두꺼운 피부", "최대 체력 +18", NodeBranch.Strength, Polar(0f, 300), false,
                 new[] { "str_2" }, new StatBonus(StatType.MaxHP, 18)));
        Add(Node("str_notable", "전사의 혈맥", "공격력 +10, 최대 체력 +25", NodeBranch.Strength, Polar(0f, 390), true,
                 new[] { "str_3" }, new StatBonus(StatType.AttackDamage, 10), new StatBonus(StatType.MaxHP, 25)));

        // ── 불 (Fire) 45° ─────────────────────────────────────────────────
        Add(Node("fire_1", "화염의 손길", "공격력 +3", NodeBranch.Fire, Polar(45f, 120), false,
                 new[] { "root" }, new StatBonus(StatType.AttackDamage, 3)));
        Add(Node("fire_2", "작열하는 일격", "공격력 +5", NodeBranch.Fire, Polar(45f, 210), false,
                 new[] { "fire_1" }, new StatBonus(StatType.AttackDamage, 5)));
        Add(Node("fire_3", "불꽃 임계점", "크리티컬 확률 +4%", NodeBranch.Fire, Polar(45f, 300), false,
                 new[] { "fire_2" }, new StatBonus(StatType.CritChance, 0.04f)));
        Add(Node("fire_notable", "화염의 분노", "공격력 +8, 크리티컬 확률 +6%", NodeBranch.Fire, Polar(45f, 390), true,
                 new[] { "fire_3" }, new StatBonus(StatType.AttackDamage, 8), new StatBonus(StatType.CritChance, 0.06f)));

        // ── 민첩 (Agility) 90° ────────────────────────────────────────────
        Add(Node("agi_1", "재빠른 발놀림", "이동속도 +0.4", NodeBranch.Agility, Polar(90f, 120), false,
                 new[] { "root" }, new StatBonus(StatType.MoveSpeed, 0.4f)));
        Add(Node("agi_2", "순간 가속", "대시 쿨다운 -0.15s", NodeBranch.Agility, Polar(90f, 210), false,
                 new[] { "agi_1" }, new StatBonus(StatType.DashCooldown, -0.15f)));
        Add(Node("agi_3", "질풍의 몸", "이동속도 +0.5", NodeBranch.Agility, Polar(90f, 300), false,
                 new[] { "agi_2" }, new StatBonus(StatType.MoveSpeed, 0.5f)));
        Add(Node("agi_notable", "바람의 화신", "이동속도 +0.8, 대시 쿨다운 -0.2s", NodeBranch.Agility, Polar(90f, 390), true,
                 new[] { "agi_3" }, new StatBonus(StatType.MoveSpeed, 0.8f), new StatBonus(StatType.DashCooldown, -0.2f)));

        // ── 번개 (Lightning) 135° ─────────────────────────────────────────
        Add(Node("light_1", "전격 반응", "공격 쿨다운 -0.06s", NodeBranch.Lightning, Polar(135f, 120), false,
                 new[] { "root" }, new StatBonus(StatType.AttackCooldown, -0.06f)));
        Add(Node("light_2", "스킬 과부하", "스킬 쿨다운 -0.6s", NodeBranch.Lightning, Polar(135f, 210), false,
                 new[] { "light_1" }, new StatBonus(StatType.SkillCooldown, -0.6f)));
        Add(Node("light_3", "찰나의 일격", "공격 쿨다운 -0.06s", NodeBranch.Lightning, Polar(135f, 300), false,
                 new[] { "light_2" }, new StatBonus(StatType.AttackCooldown, -0.06f)));
        Add(Node("light_notable", "번개의 화신", "공격 쿨다운 -0.1s, 스킬 쿨다운 -1.0s", NodeBranch.Lightning, Polar(135f, 390), true,
                 new[] { "light_3" }, new StatBonus(StatType.AttackCooldown, -0.1f), new StatBonus(StatType.SkillCooldown, -1.0f)));

        // ── 마력 (Magic) 180° ─────────────────────────────────────────────
        Add(Node("mag_1", "마력 집중", "스킬 데미지 +6", NodeBranch.Magic, Polar(180f, 120), false,
                 new[] { "root" }, new StatBonus(StatType.SkillDamage, 6)));
        Add(Node("mag_2", "대지의 균열", "그라운드슬램 데미지 +10", NodeBranch.Magic, Polar(180f, 210), false,
                 new[] { "mag_1" }, new StatBonus(StatType.SlamDamage, 10)));
        Add(Node("mag_3", "마력 과잉", "스킬 데미지 +8", NodeBranch.Magic, Polar(180f, 300), false,
                 new[] { "mag_2" }, new StatBonus(StatType.SkillDamage, 8)));
        Add(Node("mag_notable", "마법사의 경지", "스킬 데미지 +15, 스킬 쿨다운 -1.2s", NodeBranch.Magic, Polar(180f, 390), true,
                 new[] { "mag_3" }, new StatBonus(StatType.SkillDamage, 15), new StatBonus(StatType.SkillCooldown, -1.2f)));

        // ── 물 (Water) 225° ───────────────────────────────────────────────
        Add(Node("water_1", "생명의 흐름", "체력 재생 주기 -1.5s", NodeBranch.Water, Polar(225f, 120), false,
                 new[] { "root" }, new StatBonus(StatType.RegenInterval, -1.5f)));
        Add(Node("water_2", "생명력 강화", "최대 체력 +10", NodeBranch.Water, Polar(225f, 210), false,
                 new[] { "water_1" }, new StatBonus(StatType.MaxHP, 10)));
        Add(Node("water_3", "정화의 샘", "체력 재생 주기 -1.5s", NodeBranch.Water, Polar(225f, 300), false,
                 new[] { "water_2" }, new StatBonus(StatType.RegenInterval, -1.5f)));
        Add(Node("water_notable", "불사의 의지", "최대 체력 +15, 재생 주기 -2s", NodeBranch.Water, Polar(225f, 390), true,
                 new[] { "water_3" }, new StatBonus(StatType.MaxHP, 15), new StatBonus(StatType.RegenInterval, -2f)));

        // ── 운 (Luck) 270° ────────────────────────────────────────────────
        Add(Node("luck_1", "행운의 손길", "크리티컬 확률 +5%", NodeBranch.Luck, Polar(270f, 120), false,
                 new[] { "root" }, new StatBonus(StatType.CritChance, 0.05f)));
        Add(Node("luck_2", "보물 감지", "아이템 흡착 범위 +0.5", NodeBranch.Luck, Polar(270f, 210), false,
                 new[] { "luck_1" }, new StatBonus(StatType.ItemMagnetRange, 0.5f)));
        Add(Node("luck_3", "기회의 신", "크리티컬 확률 +5%", NodeBranch.Luck, Polar(270f, 300), false,
                 new[] { "luck_2" }, new StatBonus(StatType.CritChance, 0.05f)));
        Add(Node("luck_notable", "운명의 총아", "크리티컬 확률 +8%, 흡착 범위 +0.8", NodeBranch.Luck, Polar(270f, 390), true,
                 new[] { "luck_3" }, new StatBonus(StatType.CritChance, 0.08f), new StatBonus(StatType.ItemMagnetRange, 0.8f)));

        // ── 암흑 (Dark) 315° ──────────────────────────────────────────────
        Add(Node("dark_1", "공허의 칼날", "크리티컬 배율 +0.2", NodeBranch.Dark, Polar(315f, 120), false,
                 new[] { "root" }, new StatBonus(StatType.CritMultiplier, 0.2f)));
        Add(Node("dark_2", "어둠의 힘", "공격력 +4", NodeBranch.Dark, Polar(315f, 210), false,
                 new[] { "dark_1" }, new StatBonus(StatType.AttackDamage, 4)));
        Add(Node("dark_3", "심연의 일격", "크리티컬 배율 +0.2", NodeBranch.Dark, Polar(315f, 300), false,
                 new[] { "dark_2" }, new StatBonus(StatType.CritMultiplier, 0.2f)));
        Add(Node("dark_notable", "파멸의 화신", "크리티컬 배율 +0.5, 공격력 +6", NodeBranch.Dark, Polar(315f, 390), true,
                 new[] { "dark_3" }, new StatBonus(StatType.CritMultiplier, 0.5f), new StatBonus(StatType.AttackDamage, 6)));

        // ── 크로스링크 (인접 브랜치 첫 노드 모두 필요) ──────────────────────
        Add(Node("cross_str_fire",   "불길의 전사",   "공격력 +3, 최대 체력 +6",           NodeBranch.Cross, Polar( 22.5f, 155), false,
                 new[] { "str_1", "fire_1" },  new StatBonus(StatType.AttackDamage, 3),  new StatBonus(StatType.MaxHP, 6)));
        Add(Node("cross_fire_agi",   "불꽃 질주",     "공격력 +3, 이동속도 +0.2",           NodeBranch.Cross, Polar( 67.5f, 155), false,
                 new[] { "fire_1", "agi_1" },  new StatBonus(StatType.AttackDamage, 3),  new StatBonus(StatType.MoveSpeed, 0.2f)));
        Add(Node("cross_agi_light",  "번개 발놀림",   "이동속도 +0.3, 공격 쿨다운 -0.04s", NodeBranch.Cross, Polar(112.5f, 155), false,
                 new[] { "agi_1", "light_1" }, new StatBonus(StatType.MoveSpeed, 0.3f),  new StatBonus(StatType.AttackCooldown, -0.04f)));
        Add(Node("cross_light_mag",  "마력 과부하",   "공격 쿨다운 -0.04s, 스킬 데미지 +5",NodeBranch.Cross, Polar(157.5f, 155), false,
                 new[] { "light_1", "mag_1" }, new StatBonus(StatType.AttackCooldown, -0.04f), new StatBonus(StatType.SkillDamage, 5)));
        Add(Node("cross_mag_water",  "생명의 마법",   "스킬 데미지 +5, 최대 체력 +8",      NodeBranch.Cross, Polar(202.5f, 155), false,
                 new[] { "mag_1", "water_1" }, new StatBonus(StatType.SkillDamage, 5),   new StatBonus(StatType.MaxHP, 8)));
        Add(Node("cross_water_luck", "행운의 치유",   "재생 주기 -1s, 크리티컬 확률 +3%",  NodeBranch.Cross, Polar(247.5f, 155), false,
                 new[] { "water_1", "luck_1" },new StatBonus(StatType.RegenInterval, -1f),new StatBonus(StatType.CritChance, 0.03f)));
        Add(Node("cross_luck_dark",  "어둠의 행운",   "크리티컬 확률 +3%, 배율 +0.15",     NodeBranch.Cross, Polar(292.5f, 155), false,
                 new[] { "luck_1", "dark_1" }, new StatBonus(StatType.CritChance, 0.03f),new StatBonus(StatType.CritMultiplier, 0.15f)));
        Add(Node("cross_dark_str",   "어둠의 체력",   "크리티컬 배율 +0.15, 최대 체력 +8", NodeBranch.Cross, Polar(337.5f, 155), false,
                 new[] { "dark_1", "str_1" },  new StatBonus(StatType.CritMultiplier, 0.15f), new StatBonus(StatType.MaxHP, 8)));

        // root는 항상 활성화
        activeNodes.Add("root");

        foreach (var n in allNodes) nodeMap[n.id] = n;
    }

    void Add(SkillNode n) => allNodes.Add(n);

    static SkillNode Node(string id, string name, string desc, NodeBranch branch,
                          Vector2 pos, bool notable, string[] prereqs, params StatBonus[] bonuses)
        => new SkillNode
        {
            id = id, displayName = name, description = desc, branch = branch,
            uiPos = pos, isNotable = notable, prerequisites = prereqs, bonuses = bonuses
        };

    // ── Public API ────────────────────────────────────────────────────────────

    public IReadOnlyList<SkillNode> AllNodes => allNodes;
    public bool IsActive(string id)    => activeNodes.Contains(id);
    public bool IsUnlocked(string id)  => CanActivate(id) || IsActive(id);

    public bool CanActivate(string id)
    {
        if (IsActive(id)) return false;
        if (!nodeMap.TryGetValue(id, out var node)) return false;
        if (SkillPoints < node.cost) return false;
        foreach (var pre in node.prerequisites)
            if (!activeNodes.Contains(pre)) return false;
        return true;
    }

    public bool TryActivate(string id)
    {
        if (!CanActivate(id)) return false;
        var node = nodeMap[id];
        SkillPoints -= node.cost;
        activeNodes.Add(id);
        Save();
        ApplyToPlayer();
        OnTreeChanged?.Invoke();
        return true;
    }

    public void GiveSkillPoint(int count = 1)
    {
        SkillPoints += count;
        OnTreeChanged?.Invoke();
    }

    public float GetTotalBonus(StatType type)
    {
        float total = 0f;
        foreach (var id in activeNodes)
        {
            if (!nodeMap.TryGetValue(id, out var node)) continue;
            foreach (var b in node.bonuses)
                if (b.type == type) total += b.value;
        }
        return total;
    }

    void ApplyToPlayer()
    {
        var player = GameObject.FindWithTag("Player");
        if (player == null) return;
        player.GetComponent<PlayerAttack>()?.RefreshTreeBonuses();
        player.GetComponent<PlayerHealth>()?.RefreshTreeBonuses();
        player.GetComponent<PlayerController>()?.RefreshTreeBonuses();
    }

    // ── Persistence ───────────────────────────────────────────────────────────

    const string KeyPoints = "STPoints";
    const string KeyNodes  = "STNodes";

    void Save()
    {
        PlayerPrefs.SetInt(KeyPoints, SkillPoints);
        PlayerPrefs.SetString(KeyNodes, string.Join(",", activeNodes));
        PlayerPrefs.Save();
    }

    void Load()
    {
        SkillPoints = PlayerPrefs.GetInt(KeyPoints, 0);
        string saved = PlayerPrefs.GetString(KeyNodes, "root");
        activeNodes.Clear();
        foreach (var id in saved.Split(','))
            if (!string.IsNullOrEmpty(id)) activeNodes.Add(id);
        if (!activeNodes.Contains("root")) activeNodes.Add("root");
    }

    public void ResetTree()
    {
        int spent = 0;
        foreach (var id in activeNodes)
            if (nodeMap.TryGetValue(id, out var n) && id != "root") spent += n.cost;
        activeNodes.Clear();
        activeNodes.Add("root");
        SkillPoints += spent;
        Save();
        ApplyToPlayer();
        OnTreeChanged?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        new GameObject("SkillTreeManager").AddComponent<SkillTreeManager>();
    }
}
