using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public int   TotalKills       { get; private set; }
    public int   TotalDamageDealt { get; private set; }
    public int   WaveKills        { get; private set; }
    public int   WaveDamageDealt  { get; private set; }
    public int   Score            { get; private set; }
    public int   KillStreak       { get; private set; }
    public int   ComboCount       { get; private set; }
    public int   MaxCombo         { get; private set; }
    public float ComboMultiplier  { get; private set; } = 1f;
    public float GlobalMultiplier { get; private set; } = 1f;
    public float GlobalMultiplierTimer   { get; private set; }
    public float StreakTimeRemaining     => KillStreak > 1
        ? Mathf.Max(0f, StreakWindow - (Time.time - lastKillTime)) : 0f;

    const int   KillScore      = 100;
    const int   WaveBonusBase  = 300;
    const int   HealPerKill    = 5;
    const float StreakWindow   = 2.5f;
    const float ComboResetTime = 3.5f;

    private float        lastKillTime = -99f;
    private int          streakCount;
    private float        comboResetTimer;
    private PlayerHealth playerHealth;
    private int          nextMilestone = 1000;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        if (ComboCount > 0)
        {
            comboResetTimer -= Time.deltaTime;
            if (comboResetTimer <= 0f) ResetCombo();
        }
        if (GlobalMultiplierTimer > 0f)
        {
            GlobalMultiplierTimer -= Time.deltaTime;
            if (GlobalMultiplierTimer <= 0f) GlobalMultiplier = 1f;
        }
    }

    public void ActivateMultiplier(float duration)
    {
        GlobalMultiplier      = 2f;
        GlobalMultiplierTimer = duration;
    }

    public void IncrementCombo()
    {
        ComboCount++;
        if (ComboCount > MaxCombo) MaxCombo = ComboCount;
        comboResetTimer = ComboResetTime;

        float prev      = ComboMultiplier;
        ComboMultiplier = ComboCount >= 10 ? 2f : ComboCount >= 5 ? 1.5f : 1f;

        if (ComboMultiplier > prev)
        {
            if (playerHealth == null) playerHealth = FindObjectOfType<PlayerHealth>();
            if (playerHealth != null)
            {
                Color col = ComboMultiplier >= 2f ? new Color(1f, 0.3f, 0.1f) : new Color(1f, 0.85f, 0.1f);
                FloatingText.Spawn($"COMBO x{ComboMultiplier:F1}!",
                                   playerHealth.transform.position + Vector3.up * 2.5f, col, 58f);
            }
            if (ComboMultiplier >= 2f) AchievementManager.Instance?.OnComboMaxReached();
        }
        if (ComboCount == 10)
        {
            GameManager.Instance?.ShowBonus("10 HIT COMBO!");
            if (playerHealth == null) playerHealth = FindObjectOfType<PlayerHealth>();
            if (playerHealth != null)
                FloatingText.Spawn("10 HIT!", playerHealth.transform.position + Vector3.up * 3.5f,
                                   new Color(0.8f, 1f, 0.1f), 72f);
        }
        if (ComboCount == 20) AchievementManager.Instance?.OnCombo20();
    }

    public void ResetCombo()
    {
        ComboCount      = 0;
        ComboMultiplier = 1f;
    }

    public void AddKill()
    {
        TotalKills++;
        WaveKills++;
        float endlessMult = GameSettings.EndlessMode ? 1.5f : 1f;
        Score += Mathf.RoundToInt(KillScore * ComboMultiplier * GlobalMultiplier * endlessMult);
        AchievementManager.Instance?.OnKill(TotalKills);
        AchievementManager.Instance?.OnScoreReached(Score);

        // Kill streak tracking
        float now = Time.time;
        if (now - lastKillTime <= StreakWindow)
        {
            streakCount++;
            if (streakCount >= 2)
            {
                int bonus = Mathf.Min((streakCount - 1) * 50, 200);
                Score += bonus;
                string label = streakCount switch
                {
                    2 => "DOUBLE KILL!",
                    3 => "TRIPLE KILL!",
                    4 => "ULTRA KILL!",
                    _ => $"{streakCount}x KILL STREAK!"
                };
                GameManager.Instance?.ShowBonus($"+{bonus}  {label}");
                AudioManager.Instance?.PlayKillStreak();
                AchievementManager.Instance?.OnKillStreak(streakCount);
            }
        }
        else
        {
            streakCount = 1;
        }
        lastKillTime = now;
        KillStreak   = streakCount;

        // Heal on kill
        if (playerHealth == null) playerHealth = FindObjectOfType<PlayerHealth>();
        playerHealth?.Heal(HealPerKill);

        // Score milestones
        if (Score >= nextMilestone)
        {
            GameManager.Instance?.ShowBonus($"SCORE  {nextMilestone:N0}  !");
            nextMilestone = nextMilestone < 5000 ? nextMilestone + 1000 : nextMilestone + 5000;
        }

        // Level-up check
        PlayerProgression.Instance?.OnKill(TotalKills);
    }

    public void AddDamageDealt(int dmg)
    {
        TotalDamageDealt += dmg;
        WaveDamageDealt  += dmg;
    }

    public void ResetWaveStats()
    {
        WaveKills       = 0;
        WaveDamageDealt = 0;
    }

    public void TriggerHitStop(float duration = 0.055f, float scale = 0.08f)
    {
        StartCoroutine(HitStopCoroutine(duration, scale));
    }

    System.Collections.IEnumerator HitStopCoroutine(float duration, float scale)
    {
        float prev = Time.timeScale;
        Time.timeScale = scale;
        yield return new WaitForSecondsRealtime(duration);
        if (Mathf.Approximately(Time.timeScale, scale))
            Time.timeScale = prev;
    }

    public void AddWaveBonus(int wave)
    {
        Score += WaveBonusBase * wave;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        new GameObject("ScoreManager").AddComponent<ScoreManager>();
    }
}
