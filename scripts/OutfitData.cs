using UnityEngine;

/// <summary>
/// Bir kıyafetin verisi: kimlik, ikon ve Start / Mid / Fit sprite'ları.
/// Project penceresinde sağ tık > Create > Outfits > Outfit Data ile oluşturulur
/// ya da menüden Outfits > Create OutfitData Assets ile toplu üretilir.
///
/// Vücut aşaması (Start/Mid/Fit) zaten LookProgress / LookVisual tarafından belirlenir.
/// Burada sadece her aşamanın hangi sprite olduğu tutulur.
/// </summary>
[CreateAssetMenu(fileName = "Outfit_", menuName = "Outfits/Outfit Data")]
public class OutfitData : ScriptableObject
{
    [Tooltip("Kayıt dosyasında saklanan benzersiz kimlik. Boşsa asset adından üretilir. Sonradan değiştirme.")]
    public string id;
    public string displayName;

    [Header("Seçim ekranı")]
    public Sprite icon;
    [Tooltip("İşaretliyse kartta yukarıdaki İkon gösterilir (kafa + kıyafet birleşimi yerine). Start/Mid/Fit sprite'ları sadece alt yarı olan kıyafetler için işaretle (ör. Elif'in başlangıç kıyafeti).")]
    public bool previewUsesIcon;

    [Header("Oyun sahnesi (536x800 başsız katman) — LookVisual Form katmanı")]
    public Sprite start;
    public Sprite mid;
    public Sprite fit;

    [Header("Gün sonu kartı (isteğe bağlı) — DayEndSkinCard için arka planlı tam görseller")]
    [Tooltip("Sırayla Start, Mid, Fit. 3'ü de doluysa kartta bunlar kullanılır; boşsa DayEndSkinCard'daki Body Stages kullanılır.")]
    public Sprite[] cardStages = new Sprite[3];

    [System.NonSerialized] private Sprite[] stagesCache;

    /// <summary>[Start, Mid, Fit]. Eksik bir aşama varsa Start sprite'ı yedek olur (katman gizlenmesin diye).</summary>
    public Sprite[] Stages
    {
        get
        {
            if (stagesCache == null || stagesCache.Length != 3)
                stagesCache = new[] { start, mid != null ? mid : start, fit != null ? fit : start };
            return stagesCache;
        }
    }

    public bool HasCardStages
    {
        get
        {
            if (cardStages == null || cardStages.Length < 3) return false;
            for (int i = 0; i < 3; i++) if (cardStages[i] == null) return false;
            return true;
        }
    }

    private void OnValidate()
    {
        stagesCache = null;
        if (string.IsNullOrEmpty(id)) id = name.Replace("Outfit_", "").ToLowerInvariant();
        if (string.IsNullOrEmpty(displayName)) displayName = name.Replace("Outfit_", "");
    }
}
