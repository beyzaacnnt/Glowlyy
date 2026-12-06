using UnityEngine;

public class LookTracker : MonoBehaviour
{
    [SerializeField] float goodDelta = 0.010f;
    [SerializeField] float badDelta = 0.012f;

    [Header("Özel fırça")]
    [SerializeField] ItemData groomingBrush;
    [SerializeField] float groomedValue = 1f;
    [SerializeField] float hairCapWithoutBrush = 0.49f;
    [SerializeField] int brushesRequired = 45;

    [Header("Özel gözlük eşyası")]
    [SerializeField] ItemData glassesItem;
    [SerializeField] int glassesRequired = 30;

    [Header("Özel serum eşyası")]
    [SerializeField] ItemData serumItem;
    [Tooltip("Cildin düzelmesi için TOPLAM kaç serum toplanmalı. Test için 1 yap.")]
    [SerializeField] int serumsRequired = 20;
    [Tooltip("Serum sayısı dolmadan cilt bu değeri geçemez.")]
    [SerializeField] float skinCapWithoutSerum = 0.74f;

    [Header("Kıyafet ikonu")]
    [SerializeField] ItemData outfitItem;

    [Header("Spor (Form / vücut)")]
    [SerializeField] int sportForMid = 20;
    [SerializeField] int sportForFit = 40;

    const string BrushCountKey = "look_hair_brushes";
    const string SportCountKey = "look_sport_count";
    const string GlassesCountKey = "look_glasses_count";
    const string GlassesRemovedKey = "look_glasses_removed";
    const string SerumCountKey = "look_serum_count";

    public static bool GlassesRemoved => PlayerPrefs.GetInt(GlassesRemovedKey, 0) == 1;
    public static int GlassesCollected => PlayerPrefs.GetInt(GlassesCountKey, 0);
    public static int SerumsCollected => PlayerPrefs.GetInt(SerumCountKey, 0);
    public static bool GlassesRemovedThisRound { get; private set; }

    readonly float[] run = new float[4];
    int brushesThisRound;
    int glassesThisRound;
    int serumsThisRound;
    int sportThisRound;
    int outfitThisRound;

    void Start()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.OnRoundStarted += HandleRoundStarted;
        gm.ItemCollected += HandleItem;
        gm.OnTimeUp += HandleTimeUp;
    }

    void OnDestroy()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.OnRoundStarted -= HandleRoundStarted;
        gm.ItemCollected -= HandleItem;
        gm.OnTimeUp -= HandleTimeUp;
    }

    void HandleRoundStarted()
    {
        System.Array.Clear(run, 0, run.Length);
        brushesThisRound = 0;
        glassesThisRound = 0;
        serumsThisRound = 0;
        sportThisRound = 0;
        outfitThisRound = 0;
        GlassesRemovedThisRound = false;
    }

    void HandleItem(ItemData item)
    {
        if (item == null) return;

        if (groomingBrush != null && item == groomingBrush) { brushesThisRound++; return; }
        if (glassesItem != null && item == glassesItem) { glassesThisRound++; return; }
        if (serumItem != null && item == serumItem) { serumsThisRound++; return; }
        if (outfitItem != null && item == outfitItem) { outfitThisRound++; return; }

        float step = item.isGood ? goodDelta : -badDelta;

        switch (item.category)
        {
            case ItemCategory.Water: Add(LookTrack.Energy, 0.5f * step); break;
            case ItemCategory.Sleep: Add(LookTrack.Energy, step); break;
            case ItemCategory.Sport:
                if (item.isGood) sportThisRound++;
                Add(LookTrack.Energy, 0.5f * step);
                break;
            case ItemCategory.Fashion: Add(LookTrack.Style, step); break;
            case ItemCategory.Hair: Add(LookTrack.Hair, step); break;
            case ItemCategory.FastFood: Add(LookTrack.Fitness, step); break;
            case ItemCategory.Candy: Add(LookTrack.Fitness, 0.5f * step); break;
            case ItemCategory.Smoke: Add(LookTrack.Energy, step); Add(LookTrack.Hair, 0.5f * step); break;
            case ItemCategory.Stress: Add(LookTrack.Energy, step); break;
            case ItemCategory.Phone: Add(LookTrack.Energy, 0.5f * step); break;
        }
    }

    void Add(LookTrack t, float d) { run[(int)t] += d; }

    void HandleTimeUp(RoundResult r)
    {
        float hairBefore = LookProgress.Get(LookTrack.Hair);
        bool alreadyGroomed = hairBefore > hairCapWithoutBrush;

        foreach (LookTrack t in System.Enum.GetValues(typeof(LookTrack)))
            LookProgress.Add(t, run[(int)t]);

        int totalBrushes = PlayerPrefs.GetInt(BrushCountKey, 0) + brushesThisRound;
        PlayerPrefs.SetInt(BrushCountKey, totalBrushes);

        if (totalBrushes >= brushesRequired)
        {
            LookProgress.Set(LookTrack.Hair,
                Mathf.Max(LookProgress.Get(LookTrack.Hair), groomedValue));
        }
        else if (!alreadyGroomed)
        {
            LookProgress.Set(LookTrack.Hair,
                Mathf.Min(LookProgress.Get(LookTrack.Hair), hairCapWithoutBrush));
        }

        bool wasRemoved = GlassesRemoved;
        int totalGlasses = PlayerPrefs.GetInt(GlassesCountKey, 0) + glassesThisRound;
        PlayerPrefs.SetInt(GlassesCountKey, totalGlasses);
        if (!wasRemoved && totalGlasses >= glassesRequired)
        {
            PlayerPrefs.SetInt(GlassesRemovedKey, 1);
            GlassesRemovedThisRound = true;
        }

        // Serum: turlar boyunca birikir (kalıcı)
        int totalSerums = PlayerPrefs.GetInt(SerumCountKey, 0) + serumsThisRound;
        PlayerPrefs.SetInt(SerumCountKey, totalSerums);
        if (totalSerums >= serumsRequired)
            SkinProgress.Value = 1f;
        else if (SkinProgress.Value > skinCapWithoutSerum)
            SkinProgress.Value = skinCapWithoutSerum;

        int totalSport = PlayerPrefs.GetInt(SportCountKey, 0) + sportThisRound;
        PlayerPrefs.SetInt(SportCountKey, totalSport);
        float form = totalSport >= sportForFit ? 0.8f : (totalSport >= sportForMid ? 0.4f : LookProgress.StartValue);
        LookProgress.Set(LookTrack.Fitness, form);

        LookProgress.Save();
        PlayerPrefs.Save();

        OutfitManager.AddIcons(outfitThisRound);

        System.Array.Clear(run, 0, run.Length);
        brushesThisRound = 0;
        glassesThisRound = 0;
        serumsThisRound = 0;
        sportThisRound = 0;
        outfitThisRound = 0;
    }
}
