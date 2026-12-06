using UnityEngine;

/// <summary>
/// SADECE TEST İÇİN. Herhangi bir sahnede boş bir objeye ekle (örn. DayPlanner veya Menu).
/// Bileşenin başlığına sağ tıkla (veya sağdaki ⋮ menüsü) → aşağıdaki komutlardan birini seç.
/// Oyunu yayınlamadan önce bu bileşeni ve dosyayı SİL.
/// </summary>
public class TestCheats : MonoBehaviour
{
    // StoryMilestones / LookTracker'daki PlayerPrefs anahtarlarıyla aynı
    const string SkinDoneKey = "ms_skin_done";
    const string HairDoneKey = "ms_hair_done";
    const string WeightDoneKey = "ms_weight_done";
    const string OutfitDoneKey = "ms_outfit_done";
    const string GlassesRemovedKey = "look_glasses_removed";
    const string MidSeenKey = "story_mid_seen";
    const string FinalSeenKey = "story_final_seen";

    [ContextMenu("TEST: 2 dönüşümü tamamla (cilt + gözlük)  → ara hikâye")]
    void CompleteTwo()
    {
        PlayerPrefs.SetInt(SkinDoneKey, 1);
        PlayerPrefs.SetInt(GlassesRemovedKey, 1);
        PlayerPrefs.DeleteKey(MidSeenKey);
        PlayerPrefs.Save();
        Debug.Log("[TestCheats] Cilt + gözlük tamamlandı. DayPlanner'ı aç, ara hikâye başlamalı.");
    }

    [ContextMenu("TEST: 5 dönüşümün hepsini tamamla  → final hikâyesi")]
    void CompleteAll()
    {
        PlayerPrefs.SetInt(SkinDoneKey, 1);
        PlayerPrefs.SetInt(HairDoneKey, 1);
        PlayerPrefs.SetInt(WeightDoneKey, 1);
        PlayerPrefs.SetInt(OutfitDoneKey, 1);
        PlayerPrefs.SetInt(GlassesRemovedKey, 1);
        PlayerPrefs.SetInt(MidSeenKey, 1);          // önce ara hikâye atlansın
        PlayerPrefs.DeleteKey(FinalSeenKey);
        // Görünüm değerleri (saç Groomed, vücut Fit, stil yüksek)
        LookProgress.Set(LookTrack.Hair, 1f);
        LookProgress.Set(LookTrack.Fitness, 0.8f);
        LookProgress.Set(LookTrack.Style, 1f);
        LookProgress.Save();
        PlayerPrefs.Save();
        Debug.Log("[TestCheats] 5 dönüşüm tamamlandı. DayPlanner'ı aç, final hikâyesi başlamalı.");
    }

    [ContextMenu("TEST: Hikâyeleri tekrar oynat (izlendi bayraklarını sil)")]
    void ReplayStories()
    {
        PlayerPrefs.DeleteKey(MidSeenKey);
        PlayerPrefs.DeleteKey(FinalSeenKey);
        PlayerPrefs.Save();
        Debug.Log("[TestCheats] Ara ve final hikâyesi tekrar oynatılabilir.");
    }

    [ContextMenu("TEST: Her şeyi sıfırla (yeni oyun gibi)")]
    void ResetEverything()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("[TestCheats] Tüm kayıtlar silindi.");
    }
}
