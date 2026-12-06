using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum StoryKind { Intro, Mid, Final }

/// <summary>
/// 5 dönüşümün (cilt, saç, gözlük, zayıflama, kıyafet) tamamlanma durumunu okur.
/// DayPlanner açılınca: 5/5 tamam ve final izlenmediyse -> Final hikâyesi,
///                      2/5 ve üstü tamam ve ara hikâye izlenmediyse -> Ara hikâye.
/// Sahneye elle bir şey eklemene gerek yok (RuntimeInitializeOnLoadMethod ile kendi çalışır).
/// </summary>
public static class StoryMilestones
{
    // ---------------- AYARLAR ----------------
    public const string PlannerScene = "DayPlanner";   // hikâyenin kontrol edildiği sahne
    public const int MidStoryAt = 2;                   // kaç dönüşümde ara hikâye
    public const float SkinDone = 0.8f;                // cilt: "Pürüzsüz" eşiği (DayEndSkinCard.Label ile aynı)
    public const float FitnessDone = 0.8f;             // zayıflama (Form) tamamlandı sayılma eşiği
    public const float StyleDone = 0.8f;               // kıyafet (Stil) tamamlandı sayılma eşiği
    public const int HairStageCount = 2;               // LookVisual Hair Stages sayısı (Boş + Groomed = 2)

    // PlayerPrefs anahtarları
    const string MidSeenKey = "story_mid_seen";
    const string FinalSeenKey = "story_final_seen";
    const string SceneKey = "story_scene_name";
    // LookTracker'daki anahtarlarla aynı olmalı
    const string BrushCountKey = "look_hair_brushes";
    const string SportCountKey = "look_sport_count";
    const string GlassesCountKey = "look_glasses_count";
    const string GlassesRemovedKey = "look_glasses_removed";

    // ---------------- DÖNÜŞÜM DURUMLARI ----------------
    // Bir dönüşüm bir kez tamamlandı mı, KALICI olarak "tamamlandı" kalır (kayıtlı bayrak).
    // Sonradan kötü eşyalar değeri düşürse bile sayılmış dönüşüm geri alınmaz; sayaç sadece birikir.
    const string SkinDoneKey = "ms_skin_done";
    const string HairDoneKey = "ms_hair_done";
    const string WeightDoneKey = "ms_weight_done";
    const string OutfitDoneKey = "ms_outfit_done";

    static bool Latch(string key, bool reachedNow)
    {
        if (PlayerPrefs.GetInt(key, 0) == 1) return true;
        if (!reachedNow) return false;
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static bool Skin => Latch(SkinDoneKey, SkinProgress.Value >= SkinDone);
    public static bool Hair => Latch(HairDoneKey, LookProgress.Stage(LookProgress.Get(LookTrack.Hair), HairStageCount) >= HairStageCount - 1);
    public static bool Glasses => LookTracker.GlassesRemoved;   // zaten kalıcı (LookTracker kaydeder)
    public static bool Weight => Latch(WeightDoneKey, LookProgress.Get(LookTrack.Fitness) >= FitnessDone);
    public static bool Outfit => Latch(OutfitDoneKey, LookProgress.Get(LookTrack.Style) >= StyleDone);

    /// <summary>Hikâye satırlarındaki req:skin / req:hair / req:glasses / req:weight / req:outfit için.</summary>
    public static bool Check(string key)
    {
        switch (key.Trim().ToLowerInvariant())
        {
            case "skin": return Skin;
            case "hair": return Hair;
            case "glasses": return Glasses;
            case "weight": return Weight;
            case "outfit": return Outfit;
            default: return false;
        }
    }

    public static int Count()
    {
        int c = 0;
        if (Skin) c++; if (Hair) c++; if (Glasses) c++; if (Weight) c++; if (Outfit) c++;
        return c;
    }

    // ---------------- HİKÂYE DURUMU ----------------
    public static bool Seen(StoryKind k) =>
        k == StoryKind.Mid ? PlayerPrefs.GetInt(MidSeenKey, 0) == 1
      : k == StoryKind.Final ? PlayerPrefs.GetInt(FinalSeenKey, 0) == 1 : false;

    public static void MarkSeen(StoryKind k)
    {
        if (k == StoryKind.Mid) PlayerPrefs.SetInt(MidSeenKey, 1);
        if (k == StoryKind.Final) { PlayerPrefs.SetInt(FinalSeenKey, 1); PlayerPrefs.SetInt(MidSeenKey, 1); }
        PlayerPrefs.Save();
    }

    public static StoryKind? Pending()
    {
        int c = Count();
        if (c >= 5 && !Seen(StoryKind.Final)) return StoryKind.Final;
        if (c >= MidStoryAt && !Seen(StoryKind.Mid)) return StoryKind.Mid;
        return null;
    }

    /// <summary>Hikâye sahnesinin adı. StoryIntro her açıldığında kendi sahne adını buraya kaydeder.</summary>
    public static string StoryScene
    {
        get => PlayerPrefs.GetString(SceneKey, "Story");
        set { if (PlayerPrefs.GetString(SceneKey, "") != value) { PlayerPrefs.SetString(SceneKey, value); PlayerPrefs.Save(); } }
    }

    /// <summary>Yeni oyun: bu sistemin tüm kayıtlarını siler (gözlük, fırça, spor, dönüşüm bayrakları, hikâye bayrakları, gösterilen değerler).</summary>
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(MidSeenKey);
        PlayerPrefs.DeleteKey(FinalSeenKey);
        PlayerPrefs.DeleteKey(BrushCountKey);
        PlayerPrefs.DeleteKey(SportCountKey);
        PlayerPrefs.DeleteKey(GlassesCountKey);
        PlayerPrefs.DeleteKey(GlassesRemovedKey);
        PlayerPrefs.DeleteKey(SkinDoneKey);
        PlayerPrefs.DeleteKey(HairDoneKey);
        PlayerPrefs.DeleteKey(WeightDoneKey);
        PlayerPrefs.DeleteKey(OutfitDoneKey);
        PlayerPrefs.DeleteKey("skin_shown");
        foreach (LookTrack t in System.Enum.GetValues(typeof(LookTrack)))
            PlayerPrefs.DeleteKey(LookProgress.ShownKey(t));
        PlayerPrefs.Save();
    }

    // ---------------- OTOMATİK TETİKLEME ----------------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Evaluate(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Evaluate(scene); }

    static void Evaluate(Scene scene)
    {
        if (scene.name != PlannerScene) return;
        if (StoryIntro.IsShowing) return;
        if (Pending() == null) return;
        new GameObject("StoryTrigger").AddComponent<StoryTrigger>();
    }
}

/// <summary>DayPlanner açıldıktan bir kare sonra bekleyen hikâye varsa hikâye sahnesini yükler.</summary>
public class StoryTrigger : MonoBehaviour
{
    IEnumerator Start()
    {
        yield return null;
        var k = StoryMilestones.Pending();
        if (k != null)
        {
            string scene = StoryMilestones.StoryScene;
            if (Application.CanStreamedLevelBeLoaded(scene))
            {
                StoryIntro.RequestedKind = k.Value;
                SceneManager.LoadScene(scene);
            }
            else Debug.LogWarning("StoryTrigger: '" + scene + "' sahnesi Build Settings'te yok. " +
                                  "Hikâye sahnesini File > Build Profiles > Scene List'e ekle.");
        }
        Destroy(gameObject);
    }
}