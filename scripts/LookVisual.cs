using UnityEngine;

[System.Serializable]
public class LookLayer
{
    public LookTrack track;
    [Tooltip("Aşama sprite'ının gösterileceği katman (Elif'in çocuk objesi, pozisyon 0,0,0)")]
    public SpriteRenderer renderer;
    [Tooltip("0 = en kötü ... son = en iyi. En az 2 sprite. Boş bırakılan aşamada katman gizlenir.")]
    public Sprite[] stages;
    [Tooltip("İşaretliyse stages yerine SEÇİLİ KIYAFETİN Start/Mid/Fit sprite'ları kullanılır. Sadece Form (Fitness) katmanında işaretle; stages yedek olarak kalır.")]
    public bool followOutfit;

    [System.NonSerialized] public SpriteRenderer fade;
    [System.NonSerialized] public float shown;
    [System.NonSerialized] public int stage = -1;
    [System.NonSerialized] public float fadeT = 1f;
}

/// <summary>
/// Elif'e Saç / Stil / Form / Enerji katmanlarını uygular. Her katman, değer yükseldikçe
/// bir sonraki aşama sprite'ına yumuşakça geçer. Kayıtlı değerler her sahnede aynıdır.
/// Katmanların hepsi aynı tuvalde (536x800) olmalı. Sıralama: Order in Layer ile belirle.
///
/// Reveal Here: SADECE "Gün tamamlandı!" panelindeki fotoğraf Elif'inde işaretle.
///  - Açık : sahne açılınca eski değerden başlar, değişimi animasyonla gösterir ve kaydeder.
///  - Kapalı: sahne açılınca doğrudan son değeri gösterir (hikâye, planlayıcı, tur sırasındaki Elif).
///
/// IgnoreOutfit: Giriş hikâyesi (StoryIntro, Intro) bunu true yapar. Bu durumda "Follow Outfit"
/// yok sayılır ve katmanın kendi Stages listesi (başlangıç kıyafeti = yeşil ceket) kullanılır.
/// Ara ve final hikâyesinde false olur; seçili kıyafet giyilir.
/// </summary>
public class LookVisual : MonoBehaviour
{
    /// <summary>true iken seçili kıyafet yok sayılır, Stages listesindeki başlangıç sprite'ları kullanılır.</summary>
    public static bool IgnoreOutfit = false;

    [SerializeField] LookLayer[] layers;
    [SerializeField] float changeSpeed = 0.08f;   // saniyede değer ilerlemesi (sadece Reveal Here açıkken kullanılır)
    [SerializeField] float fadeSeconds = 0.8f;    // aşama geçiş solması
    [SerializeField] float startDelay = 0.6f;
    [Tooltip("Sadece gün sonu fotoğraf Elif'inde işaretle. Değişimi burada animasyonla gösterir.")]
    [SerializeField] bool revealHere = false;

    float delay;
    OutfitData lastOutfit;

    static OutfitData CurrentOutfit()
    {
        if (IgnoreOutfit) return null;
        return OutfitManager.Instance != null ? OutfitManager.Instance.Current : null;
    }

    // Katman kıyafeti izliyorsa seçili kıyafetin aşama sprite'ları, değilse kendi stages dizisi.
    static Sprite[] StagesOf(LookLayer l)
    {
        if (l.followOutfit && !IgnoreOutfit)
        {
            var o = CurrentOutfit();
            if (o != null) return o.Stages;
        }
        return l.stages;
    }

    void OnEnable()
    {
        delay = startDelay;
        lastOutfit = CurrentOutfit();
        if (layers == null) return;
        foreach (var l in layers)
        {
            if (l == null || l.renderer == null) continue;

            float target = LookProgress.Get(l.track);
            if (revealHere)
            {
                // Eski değerden başla, farkı animasyonla göster
                l.shown = PlayerPrefs.GetFloat(LookProgress.ShownKey(l.track), target);
            }
            else
            {
                // Diğer tüm sahneler: doğrudan son hâli göster ve "gösterilen" değeri güncelle
                l.shown = target;
                PlayerPrefs.SetFloat(LookProgress.ShownKey(l.track), target);
            }

            EnsureFade(l);
            l.stage = -1;
            Show(l, false);
        }
    }

    void OnDisable()
    {
        // Yalnızca reveal Elif'i "gösterilen" değeri yazar; diğerleri eski değerle üzerine yazmasın
        if (!revealHere || layers == null) return;
        foreach (var l in layers)
            if (l != null) PlayerPrefs.SetFloat(LookProgress.ShownKey(l.track), l.shown);
    }

    void Update()
    {
        if (layers == null) return;

        // Kıyafet değiştiyse kıyafeti izleyen katmanları yeni sprite'larla hemen yenile
        var cur = CurrentOutfit();
        if (cur != lastOutfit)
        {
            lastOutfit = cur;
            foreach (var l in layers)
            {
                if (l == null || l.renderer == null || !l.followOutfit) continue;
                l.stage = -1;
                Show(l, false);
            }
        }

        foreach (var l in layers)
        {
            if (l == null || l.renderer == null) continue;

            float target = LookProgress.Get(l.track);
            if (revealHere && !Mathf.Approximately(l.shown, target))
            {
                if (delay > 0f) { delay -= Time.unscaledDeltaTime; }
                else
                {
                    l.shown = Mathf.MoveTowards(l.shown, target, changeSpeed * Time.unscaledDeltaTime);
                    Show(l, true);
                    if (Mathf.Approximately(l.shown, target))
                        PlayerPrefs.SetFloat(LookProgress.ShownKey(l.track), l.shown);
                }
            }

            if (l.fade != null && l.fadeT < 1f)
            {
                l.fadeT = Mathf.Min(1f, l.fadeT + Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
                var c = l.fade.color; c.a = 1f - l.fadeT; l.fade.color = c;
            }
        }
    }

    void Show(LookLayer l, bool animate)
    {
        var stages = StagesOf(l);
        if (stages == null || stages.Length == 0) return;
        int s = LookProgress.Stage(l.shown, stages.Length);
        if (s == l.stage) return;

        if (animate && l.fade != null && l.stage >= 0)
        {
            l.fade.sprite = l.renderer.sprite;      // eski aşama yavaşça solar
            var c = l.fade.color; c.a = 1f; l.fade.color = c;
            l.fadeT = 0f;
        }
        l.stage = s;
        l.renderer.sprite = stages[s];
        l.renderer.enabled = stages[s] != null;
    }

    static void EnsureFade(LookLayer l)
    {
        if (l.fade != null) return;
        var go = new GameObject(l.renderer.name + "_fade");
        go.transform.SetParent(l.renderer.transform.parent, false);
        go.transform.localPosition = l.renderer.transform.localPosition;
        go.transform.localScale = l.renderer.transform.localScale;
        l.fade = go.AddComponent<SpriteRenderer>();
        l.fade.sortingLayerID = l.renderer.sortingLayerID;
        l.fade.sortingOrder = l.renderer.sortingOrder + 1;
        var c = l.fade.color; c.a = 0f; l.fade.color = c;
    }
}