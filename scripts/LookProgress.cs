using UnityEngine;

/// <summary>Elif'in cilt dışındaki görünüm ilerlemeleri. Hepsi 0-1 arası, günler arası kalıcı.</summary>
public enum LookTrack { Hair, Style, Fitness, Energy }

public static class LookProgress
{
    public const float StartValue = 0.1f;

    static string Key(LookTrack t) { return "look_" + t; }
    public static string ShownKey(LookTrack t) { return "lookshown_" + t; }

    public static float Get(LookTrack t) { return PlayerPrefs.GetFloat(Key(t), StartValue); }
    public static void Set(LookTrack t, float v) { PlayerPrefs.SetFloat(Key(t), Mathf.Clamp01(v)); }
    public static void Add(LookTrack t, float d) { Set(t, Get(t) + d); }
    public static void Save() { PlayerPrefs.Save(); }

    /// <summary>Yeni oyunda çağır (StoryIntro.Finish içinde SkinProgress.Reset()'in yanına).</summary>
    public static void ResetAll()
    {
        foreach (LookTrack t in System.Enum.GetValues(typeof(LookTrack)))
        {
            PlayerPrefs.DeleteKey(Key(t));
            PlayerPrefs.DeleteKey(ShownKey(t));
        }

        // Özel fırça ve gözlük sayaçları (LookTracker)
        PlayerPrefs.DeleteKey("look_hair_brushes");
        PlayerPrefs.DeleteKey("look_glasses_count");
        PlayerPrefs.DeleteKey("look_glasses_removed");
        PlayerPrefs.DeleteKey("look_sport_count");

        PlayerPrefs.Save();
    }

    /// <summary>Değeri aşama sayısına böler: 0 .. stageCount-1</summary>
    public static int Stage(float value, int stageCount)
    {
        if (stageCount <= 1) return 0;
        return Mathf.Clamp(Mathf.FloorToInt(value * stageCount), 0, stageCount - 1);
    }
}