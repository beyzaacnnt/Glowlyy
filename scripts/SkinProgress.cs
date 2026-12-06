using UnityEngine;

/// <summary>
/// Elif'in cilt durumu (0 = sivilceli, 1 = pürüzsüz). Günler arası PlayerPrefs'te kalır.
/// Yeni oyun başlarken Reset() çağır (StoryIntro.Finish içinde).
/// </summary>
public static class SkinProgress
{
    const string Key = "elif_skin01";
    public const float StartValue = 0.25f;

    public static float Value
    {
        get { return PlayerPrefs.GetFloat(Key, StartValue); }
        set { PlayerPrefs.SetFloat(Key, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static void Reset()
    {
        PlayerPrefs.SetFloat(Key, StartValue);
        PlayerPrefs.Save();
    }

    public static string Label(float v)
    {
        if (v < 0.25f) return "Sivilceli";
        if (v < 0.50f) return "Hassas";
        if (v < 0.75f) return "Dengeli";
        return "Pürüzsüz";
    }
}
