using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AchievementManager : MonoBehaviour
{
    public static AchievementManager Instance { get; private set; }

    // In-session tracking
    private bool damageTakenThisWave;
    private int  critHitsThisGame;
    private bool phase2Seen;
    private bool speedBoostSeen;
    private bool shieldBurstSeen;
    private bool attackBoostSeen;

    private Queue<string> pendingPopups  = new();
    private bool          popupRunning;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    // ── Public trigger methods ─────────────────────────────────

    public void OnKill(int totalKills)
    {
        if (totalKills == 1)  Unlock("FirstBlood", "FIRST BLOOD!");
        if (totalKills == 10) Unlock("TenKills",   "10 KILLS!");
        if (totalKills == 25) Unlock("Slayer",     "SLAYER  25 kills");
        if (totalKills == 50) Unlock("Destroyer",  "DESTROYER  50 kills");
    }

    public void OnKillStreak(int streak)
    {
        if (streak >= 4) Unlock("Rampage", $"RAMPAGE!  {streak}x streak");
    }

    public void OnLevelUp(int level)
    {
        if (level >= 5)  Unlock("Veteran5",  "SEASONED  Lv.5 reached");
        if (level >= 10) Unlock("Legend10",  "LEGENDARY  Lv.10 reached");
    }

    public void OnItemPickup(ItemPickup.ItemType type)
    {
        if (type == ItemPickup.ItemType.SpeedBoost && !speedBoostSeen)
        {
            speedBoostSeen = true;
            Unlock("SpeedDemon", "SPEED DEMON  first boost!");
        }
        if (type == ItemPickup.ItemType.ShieldBurst && !shieldBurstSeen)
        {
            shieldBurstSeen = true;
            Unlock("Guardian", "GUARDIAN  first shield!");
        }
        if (type == ItemPickup.ItemType.AttackBoost && !attackBoostSeen)
        {
            attackBoostSeen = true;
            Unlock("Berserker", "BERSERKER  first atk boost!");
        }
    }

    public void OnEndlessWave(int wave)
    {
        if (wave == 10) Unlock("Survivor",  "SURVIVOR  Endless Wave 10");
        if (wave == 20) Unlock("Undying",   "UNDYING  Endless Wave 20");
    }

    public bool WasWaveFlawless => !damageTakenThisWave;

    public void OnWaveCleared(int wave)
    {
        if (!damageTakenThisWave)
            Unlock($"Untouchable{wave}", $"UNTOUCHABLE  Wave {wave}");
        damageTakenThisWave = false;
    }

    public void OnAllWavesCleared()
    {
        Unlock("Veteran", "VETERAN  All waves cleared!");
    }

    public void OnPlayerDamaged()
    {
        damageTakenThisWave = true;
    }

    public void OnCritHit()
    {
        critHitsThisGame++;
        if (critHitsThisGame == 5) Unlock("CritMaster", "CRIT MASTER  5 crits!");
    }

    public void OnComboMaxReached()
    {
        Unlock("ComboKing", "COMBO KING  x2.0!");
    }

    public void OnCombo20()
    {
        Unlock("ComboMaster", "COMBO MASTER  20 hit combo!");
    }

    public void OnBossPhase3Killed()
    {
        Unlock("LegendSlayer", "LEGEND SLAYER  boss defeated in final rage!");
    }

    public void OnArenaWarning()
    {
        Unlock("Explorer", "EXPLORER  reached the arena edge");
    }

    public void OnBerserkerKilled()
    {
        Unlock("BerserkerDown", "BERSERKER DOWN!  killed a berserker");
    }

    public void OnScoreReached(int score)
    {
        if (score >= 5000)  Unlock("Scorer5k",  "HIGH ROLLER  5,000 pts");
        if (score >= 15000) Unlock("Scorer15k", "LEGEND  15,000 pts");
    }

    public void OnBossPhase2()
    {
        if (!phase2Seen)
        {
            phase2Seen = true;
            Unlock("BossEnraged", "BOSS ENRAGED  survived phase 2");
        }
    }

    // ── Internal ───────────────────────────────────────────────

    void Unlock(string key, string label)
    {
        if (PlayerPrefs.GetInt("Ach_" + key, 0) == 1) return;
        PlayerPrefs.SetInt("Ach_" + key, 1);

        pendingPopups.Enqueue($"ACHIEVEMENT: {label}");
        if (!popupRunning) StartCoroutine(FlushPopups());
    }

    IEnumerator FlushPopups()
    {
        popupRunning = true;
        while (pendingPopups.Count > 0)
        {
            GameManager.Instance?.ShowBonus(pendingPopups.Dequeue());
            AudioManager.Instance?.PlayLevelUp();
            yield return new WaitForSecondsRealtime(1.9f);
        }
        popupRunning = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        new GameObject("AchievementManager").AddComponent<AchievementManager>();
    }
}
