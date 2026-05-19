using UnityEngine;

public class PlayerProgression : MonoBehaviour
{
    public static PlayerProgression Instance { get; private set; }

    public int Level { get; private set; } = 1;

    public float LevelProgress
    {
        get
        {
            if (ScoreManager.Instance == null) return 0f;
            return Mathf.Clamp01((float)(ScoreManager.Instance.TotalKills - killsAtLastLevel) / KillsNeeded);
        }
    }

    // 5, 8, 11, 14 ... (레벨마다 +3킬 요구)
    int KillsNeeded => 5 + (Level - 1) * 3;

    private int killsAtLastLevel;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void OnKill(int totalKills)
    {
        if (totalKills - killsAtLastLevel >= KillsNeeded)
        {
            killsAtLastLevel = totalKills;
            Level++;
            ApplyLevelUp();
        }
    }

    public void ApplyXpCrystal()
    {
        if (ScoreManager.Instance == null) return;
        killsAtLastLevel -= 3;
        int totalKills = ScoreManager.Instance.TotalKills;
        if (totalKills - killsAtLastLevel >= KillsNeeded)
        {
            killsAtLastLevel = totalKills;
            Level++;
            ApplyLevelUp();
        }
    }

    void ApplyLevelUp()
    {
        SkillTreeManager.Instance?.GiveSkillPoint(1);

        AudioManager.Instance?.PlayLevelUp();
        AchievementManager.Instance?.OnLevelUp(Level);
        GameManager.Instance?.ShowBonus($"LEVEL UP!  Lv.{Level}  — 스킬 포인트 +1  [TAB] 스킬 트리");
        PlayerHUD.Instance?.TriggerLevelUpFlash();

        var player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            Vector3 basePos = player.transform.position;
            FloatingText.Spawn($"Lv.{Level}", basePos + Vector3.up * 3.2f,
                               new Color(0.3f, 0.85f, 1f), 68f);
            FloatingText.Spawn("스킬 포인트 +1", basePos + Vector3.up * 2.5f,
                               new Color(0.9f, 0.85f, 0.3f), 44f);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        new GameObject("PlayerProgression").AddComponent<PlayerProgression>();
    }
}
