using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Seçili kıyafeti tutar ve kıyafet ikonu sayacını PlayerPrefs'te saklar.
/// OutfitSystem adlı boş bir objeye ekle. Sahneler arası kalıcıdır; aynı objeyi birden fazla
/// sahneye koyabilirsin, kopyalar kendini siler (herhangi bir sahneden direkt başlatabilmen için).
///
/// İkon akışı: LookTracker toplanan ikonları tur sonunda AddIcons ile yazar. Her IconsPerPick ikon
/// bir "alışveriş hakkı" demektir (ShoppingReady). Hikâye akışı alışveriş sahnesinde
/// OutfitSelectionPanel.OpenShopping() çağırır; oyuncu seçince hak düşer ve gardırop açılır.
/// Gardıropta (OpenWardrobe) istediği kıyafete geçebilir.
/// </summary>
[DefaultExecutionOrder(-100)]
public class OutfitManager : MonoBehaviour
{
    public static OutfitManager Instance { get; private set; }

    [SerializeField] private List<OutfitData> outfits = new List<OutfitData>();
    [Tooltip("Kayıt yokken kullanılan başlangıç kıyafeti (yeşil ceket). Boşsa listedeki ilk kıyafet.")]
    [SerializeField] private OutfitData defaultOutfit;
    [Tooltip("Kaç kıyafet ikonunda bir alışveriş hakkı kazanılsın (alışveriş hikâyesi açılır). Test için 1 yap.")]
    [SerializeField, Min(1)] private int iconsPerPick = 10;

    private const string KeyOutfit = "outfit_selected";
    private const string KeyIcons = "outfit_icons";
    private const string KeyPicks = "outfit_picks";
    private const string KeyPerPick = "outfit_per_pick";
    private const string KeyWardrobe = "outfit_wardrobe";
    private const string KeyOwned = "outfit_owned";

    public IReadOnlyList<OutfitData> Outfits => outfits;
    public OutfitData Current { get; private set; }

    /// <summary>Kıyafet değişince tetiklenir.</summary>
    public event Action Changed;

    // ---- İkon sayacı (static: manager sahnede olmasa da PlayerPrefs üzerinden çalışır) ----
    public static int IconsPerPick => Mathf.Max(1, PlayerPrefs.GetInt(KeyPerPick, 10));
    public static int TotalIcons => PlayerPrefs.GetInt(KeyIcons, 0);
    public static int PendingPicks => Mathf.Max(0, TotalIcons / IconsPerPick - PlayerPrefs.GetInt(KeyPicks, 0));

    /// <summary>Alışveriş hikâyesi için yeterli ikon toplandı mı? Hikâye akışı bunu kontrol eder.</summary>
    public static bool ShoppingReady => PendingPicks > 0 && (Instance == null || Instance.HasUnowned);

    /// <summary>İlk alışverişten sonra true olur; gardıroptan istenen kıyafete geçilebilir.</summary>
    public static bool WardrobeUnlocked => PlayerPrefs.GetInt(KeyWardrobe, 0) == 1;

    public static void UnlockWardrobe()
    {
        PlayerPrefs.SetInt(KeyWardrobe, 1);
        PlayerPrefs.Save();
    }

    public static void AddIcons(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(KeyIcons, TotalIcons + amount);
        PlayerPrefs.Save();
    }

    public static void ConsumePick()
    {
        PlayerPrefs.SetInt(KeyPicks, PlayerPrefs.GetInt(KeyPicks, 0) + 1);
        PlayerPrefs.Save();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        PlayerPrefs.SetInt(KeyPerPick, Mathf.Max(1, iconsPerPick));
        Load();
    }

    private void Load()
    {
        string savedId = PlayerPrefs.GetString(KeyOutfit, "");
        Current = outfits.Find(o => o != null && o.id == savedId);
        if (Current == null)
            Current = defaultOutfit != null ? defaultOutfit : (outfits.Count > 0 ? outfits[0] : null);
    }

    // ---- Sahip olunan kıyafetler ----
    // Başlangıç kıyafeti ve şu an giyilen kıyafet her zaman sahiplenilmiş sayılır.

    private OutfitData StartOutfit => defaultOutfit != null ? defaultOutfit : (outfits.Count > 0 ? outfits[0] : null);

    private HashSet<string> OwnedIds()
    {
        var set = new HashSet<string>();
        string raw = PlayerPrefs.GetString(KeyOwned, "");
        foreach (var part in raw.Split(',')) if (part.Length > 0) set.Add(part);
        return set;
    }

    public bool IsOwned(OutfitData o)
    {
        if (o == null) return false;
        if (o == StartOutfit || o == Current) return true;
        return OwnedIds().Contains(o.id);
    }

    public void Own(OutfitData o)
    {
        if (o == null) return;
        var set = OwnedIds();
        if (!set.Add(o.id)) return;
        PlayerPrefs.SetString(KeyOwned, string.Join(",", set));
        PlayerPrefs.Save();
    }

    /// <summary>Alışverişte seçilebilecek (henüz alınmamış) kıyafetler.</summary>
    public List<OutfitData> UnownedOutfits()
    {
        var l = new List<OutfitData>();
        foreach (var o in outfits) if (o != null && !IsOwned(o)) l.Add(o);
        return l;
    }

    /// <summary>Gardıropta giyilebilecek (alınmış) kıyafetler.</summary>
    public List<OutfitData> OwnedOutfits()
    {
        var l = new List<OutfitData>();
        foreach (var o in outfits) if (o != null && IsOwned(o)) l.Add(o);
        return l;
    }

    public bool HasUnowned
    {
        get { foreach (var o in outfits) if (o != null && !IsOwned(o)) return true; return false; }
    }

    public void Select(OutfitData outfit)
    {
        if (outfit == null) return;
        Own(outfit);
        Current = outfit;
        PlayerPrefs.SetString(KeyOutfit, outfit.id);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    // Inspector'da bileşenin ⋮ menüsünden test için
    [ContextMenu("Test: 1 seçim hakkı ekle")]
    private void DebugAddPick() { AddIcons(IconsPerPick); }

    [ContextMenu("Test: ikon ve seçim sayaçlarını sıfırla")]
    private void DebugResetCounters()
    {
        PlayerPrefs.DeleteKey(KeyIcons);
        PlayerPrefs.DeleteKey(KeyPicks);
        PlayerPrefs.DeleteKey(KeyWardrobe);
        PlayerPrefs.DeleteKey(KeyOwned);
        PlayerPrefs.DeleteKey(KeyOutfit);
        PlayerPrefs.Save();
        Load();
        Changed?.Invoke();
    }

    [ContextMenu("Test: tüm kıyafetleri aç (gardırop dolu)")]
    private void DebugOwnAll()
    {
        foreach (var o in outfits) Own(o);
        UnlockWardrobe();
    }
}