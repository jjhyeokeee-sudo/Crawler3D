using UnityEngine;

public static class GameSettings
{
    public enum Difficulty { Easy, Normal, Hard }

    static Difficulty _current = Difficulty.Normal;

    public static Difficulty Current
    {
        get => _current;
        set
        {
            _current = value;
            PlayerPrefs.SetInt("Difficulty", (int)value);
        }
    }

    public static void Load()
    {
        _current = (Difficulty)PlayerPrefs.GetInt("Difficulty", (int)Difficulty.Normal);
    }

    public static float EnemyHealthMult => _current switch
    {
        Difficulty.Easy => 0.70f,
        Difficulty.Hard => 1.40f,
        _               => 1.00f
    };

    public static float EnemyDamageMult => _current switch
    {
        Difficulty.Easy => 0.70f,
        Difficulty.Hard => 1.30f,
        _               => 1.00f
    };

    public static int BaseEnemyCountMod => _current switch
    {
        Difficulty.Easy => -1,
        Difficulty.Hard =>  2,
        _               =>  0
    };

    public static string DifficultyLabel => _current switch
    {
        Difficulty.Easy => "EASY",
        Difficulty.Hard => "HARD",
        _               => "NORMAL"
    };

    public static bool EndlessMode
    {
        get => PlayerPrefs.GetInt("EndlessMode", 0) == 1;
        set => PlayerPrefs.SetInt("EndlessMode", value ? 1 : 0);
    }
}
