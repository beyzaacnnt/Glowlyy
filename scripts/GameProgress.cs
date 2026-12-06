using UnityEngine;

/// <summary>Sahneler arası taşınan ilerleme: gün, glow, özgüven, seçilen görev.</summary>
public static class GameProgress
{
    public const int TotalDays = 14;
    public const float TotalWeeks = 8f;   // hikayedeki "mezuniyete 2 ay"

    public static int Day = 1;
    public static float Glow01 = 0.1f;
    public static float Confidence01 = 0.1f;

    public static bool HasTask;
    public static int TaskCategory;       // (int)ItemCategory
    public static string TaskTitle = "";

    static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { loaded = false; }

    /// <summary>Mezuniyete kalan hafta (gün 1 = 8, gün 14 = 1).</summary>
    public static int WeeksLeft
    {
        get { return Mathf.Max(1, Mathf.CeilToInt(TotalWeeks * (TotalDays - Day + 1) / TotalDays)); }
    }

    /// <summary>Hikaye bölümü: 0..3 (gün 1-4, 5-8, 9-12, 13-14).</summary>
    public static int Chapter { get { return Mathf.Clamp((Day - 1) / 4, 0, 3); } }

    public static void Reset()
    {
        Day = 1; Glow01 = 0.1f; Confidence01 = 0.1f;
        HasTask = false; TaskCategory = 0; TaskTitle = "";
        loaded = true;
        Save();
    }

    public static void AdvanceDay()
    {
        Day = Mathf.Min(Day + 1, TotalDays);
        HasTask = false;
        Save();
    }

    public static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        if (PlayerPrefs.HasKey("gp_day"))
        {
            Day = PlayerPrefs.GetInt("gp_day", 1);
            Glow01 = PlayerPrefs.GetFloat("gp_glow", 0.1f);
            Confidence01 = PlayerPrefs.GetFloat("gp_conf", 0.1f);
        }
    }

    public static void Save()
    {
        PlayerPrefs.SetInt("gp_day", Day);
        PlayerPrefs.SetFloat("gp_glow", Glow01);
        PlayerPrefs.SetFloat("gp_conf", Confidence01);
        PlayerPrefs.Save();
    }
}
