using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Kıyafet seçim ekranı. DayEndSkinCard gibi UI'ı kodla kurar, dokunuşu Input System'den okur
/// (EventSystem / Button gerekmez). İki modu var:
///
///  • ALIŞVERİŞ  — hikâyedeki alışveriş sahnesinde: OutfitSelectionPanel.OpenShopping(onDone).
///    Kapatılamaz; oyuncu bir kıyafet seçer, alışveriş hakkı düşer ve gardırop açılır.
///
///  • GARDIROP   — oyunun her yerinde, istediği zaman: OutfitSelectionPanel.OpenWardrobe().
///    Oyuncu kıyafeti değiştirir ya da "Kapat" der. İlk alışverişten önce açılmaz.
///
/// Seçilen kıyafet OutfitManager'a yazılır; LookVisual (Follow Outfit) sayesinde tüm sahnelerde güncellenir.
///
/// Kurulum: OutfitManager ile AYNI objeye (OutfitSystem) ekle. Böylece her sahnede hazır olur.
/// </summary>
public class OutfitSelectionPanel : MonoBehaviour
{
    [SerializeField] private string shoppingTitle = "Hangisini alalım?";
    [SerializeField] private string shoppingSubtitle = "Seni en çok hangisi yansıtıyor?";
    [SerializeField] private string wardrobeTitle = "Gardırop";
    [SerializeField] private string wardrobeSubtitle = "Bugün hangisini giyelim?";
    [SerializeField] private string confirmLabel = "Bunu giy";
    [SerializeField] private string closeLabel = "Kapat";
    [SerializeField] private int columns = 2;
    [Tooltip("Kart boyutu (referans çözünürlük 900x1600). Çok kıyafet varsa küçült.")]
    [SerializeField] private Vector2 cardSize = new Vector2(330f, 400f);
    [SerializeField] private float spacing = 24f;
    [Tooltip("Outfit_Head: 536x800 tuvalde sadece kafa + saç. Doluysa kartlarda kafa + oyuncunun şu anki vücut aşamasındaki kıyafet gösterilir (tam boy). Boşsa her kıyafetin İkon'u gösterilir.")]
    [SerializeField] private Sprite headSprite;

    private enum Mode { Shopping, Wardrobe }

    private static OutfitSelectionPanel instance;

    private GameObject canvasGO;
    private CanvasGroup rootGroup;
    private readonly List<RectTransform> cardRects = new List<RectTransform>();
    private readonly List<Image> cardFills = new List<Image>();
    private readonly List<Image> cardRings = new List<Image>();
    private readonly List<Image> cardShadows = new List<Image>();
    private readonly List<CanvasGroup> cardGroups = new List<CanvasGroup>();
    private readonly List<RectTransform> badgeRects = new List<RectTransform>();
    private readonly List<float> selScale = new List<float>();
    private readonly List<float> badgeScale = new List<float>();
    private readonly List<OutfitData> cardData = new List<OutfitData>();
    private RectTransform confirmRect, closeRect;
    private Image confirmBg, confirmGlow;
    private Text confirmText;
    private Mode mode;
    private Action onDone;
    private int selected = -1;
    private float openedAt;
    private bool open;
    private bool paused;
    private float prevTimeScale = 1f;

    // Renk paleti: koyu erik zemin + şeftali/altın vurgu
    private static readonly Color Cream = new Color(1.00f, 0.96f, 0.91f, 1f);
    private static readonly Color CreamSoft = new Color(1.00f, 0.96f, 0.91f, 0.62f);
    private static readonly Color Accent = new Color(1.00f, 0.79f, 0.52f, 1f);
    private static readonly Color AccentText = new Color(0.30f, 0.14f, 0.17f, 1f);
    private static readonly Color CardFill = new Color(1f, 1f, 1f, 0.07f);
    private static readonly Color CardFillOn = new Color(1.00f, 0.79f, 0.52f, 0.17f);
    private static readonly Color RingOff = new Color(1f, 1f, 1f, 0.13f);
    private static readonly Color BtnOffFill = new Color(1f, 1f, 1f, 0.09f);
    private static readonly Color BtnOffText = new Color(1f, 1f, 1f, 0.35f);

    public static bool IsOpen => instance != null && instance.open;
    internal static Sprite HeadSprite => instance != null ? instance.headSprite : null;

    private void Awake()
    {
        // OutfitManager'ın kopyası olan obje kendini silerken bu panel de instance olmasın
        var m = OutfitManager.Instance;
        if (m != null && m.gameObject != gameObject) return;
        if (instance != null && instance != this) return;
        instance = this;
    }

    private void Resume()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = prevTimeScale;
    }

    private void OnDestroy()
    {
        Resume();
        if (instance == this) instance = null;
        if (canvasGO != null) Destroy(canvasGO);
    }

    // ---------- Dışarıdan çağrılanlar ----------

    /// <summary>
    /// Alışveriş sahnesinde seçim ekranını açar. Bekleyen alışveriş hakkı yoksa açmaz ve false döner.
    /// onDone: oyuncu seçip panel kapandığında çağrılır (hikâyeyi buradan devam ettir).
    /// </summary>
    private static bool CheckReady(string what)
    {
        if (instance == null) { Debug.LogWarning(what + " açılmadı: OutfitSelectionPanel bulunamadı. OutfitSystem objesinde OutfitManager ile AYNI objede olmalı."); return false; }
        if (instance.open) return false;
        if (OutfitManager.Instance == null) { Debug.LogWarning(what + " açılmadı: OutfitManager yok."); return false; }
        return true;
    }

    [ContextMenu("Test: Alışveriş ekranını aç (hak ekler)")]
    private void TestOpenShopping()
    {
        if (!OutfitManager.ShoppingReady) OutfitManager.AddIcons(OutfitManager.IconsPerPick);
        OpenShopping();
    }

    [ContextMenu("Test: Gardırobu aç")]
    private void TestOpenWardrobe() { OutfitManager.UnlockWardrobe(); OpenWardrobe(); }

    /// <summary>
    /// Alışveriş ekranını açar ve oyunu durdurur. Henüz alınmamış kıyafetler gösterilir; oyuncu birini seçer,
    /// o kıyafet gardırobuna eklenir ve giyilir. Hak ya da alınmamış kıyafet yoksa açmaz, false döner.
    /// onDone: oyuncu seçip panel kapandığında çağrılır.
    /// </summary>
    public static bool OpenShopping(Action onDone = null)
    {
        if (!CheckReady("Alışveriş")) return false;
        if (OutfitManager.PendingPicks <= 0) { Debug.LogWarning("Alışveriş açılmadı: bekleyen seçim hakkı yok (ikon sayısı yetmedi)."); return false; }
        if (!OutfitManager.Instance.HasUnowned) { Debug.LogWarning("Alışveriş açılmadı: alınabilecek yeni kıyafet kalmadı."); return false; }
        instance.Build(Mode.Shopping, onDone);
        return true;
    }

    /// <summary>Gardırobu açar: sadece alınmış kıyafetler görünür. İlk alışveriş yapılmadıysa açmaz.</summary>
    public static bool OpenWardrobe(Action onClosed = null)
    {
        if (!CheckReady("Gardırop")) return false;
        if (!OutfitManager.WardrobeUnlocked) { Debug.LogWarning("Gardırop açılmadı: henüz ilk alışveriş yapılmadı."); return false; }
        if (OutfitManager.Instance.OwnedOutfits().Count < 1) return false;
        instance.Build(Mode.Wardrobe, onClosed);
        return true;
    }

    // ---------- Girdi / animasyon ----------

    private void Update()
    {
        if (!open) return;
        Animate();
        if (Time.unscaledTime - openedAt < 0.4f) return;   // açılır açılmaz gelen dokunuşları yok say
        if (!TryGetPress(out Vector2 pos)) return;

        for (int i = 0; i < cardRects.Count; i++)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(cardRects[i], pos, null))
            {
                selected = i;
                RefreshSelection();
                return;
            }
        }

        if (selected >= 0 && RectTransformUtility.RectangleContainsScreenPoint(confirmRect, pos, null))
        {
            Confirm();
            return;
        }

        if (closeRect != null && RectTransformUtility.RectangleContainsScreenPoint(closeRect, pos, null))
            Close();
    }

    private void Animate()
    {
        float t = Time.unscaledTime - openedAt;
        float dt = Time.unscaledDeltaTime;
        if (rootGroup != null) rootGroup.alpha = Mathf.Clamp01(t / 0.25f);

        float kSel = 1f - Mathf.Exp(-16f * dt);
        float kBadge = 1f - Mathf.Exp(-22f * dt);
        for (int i = 0; i < cardRects.Count; i++)
        {
            float pop = Mathf.Clamp01((t - i * 0.06f) / 0.28f);
            float e = 1f - (1f - pop) * (1f - pop) * (1f - pop);

            selScale[i] = Mathf.Lerp(selScale[i], i == selected ? 1.045f : 1f, kSel);
            badgeScale[i] = Mathf.Lerp(badgeScale[i], i == selected ? 1f : 0f, kBadge);

            cardRects[i].localScale = Vector3.one * (Mathf.Lerp(0.88f, 1f, e) * selScale[i]);
            cardGroups[i].alpha = e;
            badgeRects[i].localScale = Vector3.one * badgeScale[i];
        }
    }

    private void Confirm()
    {
        var m = OutfitManager.Instance;
        if (m == null || selected < 0) return;

        m.Select(cardData[selected]);
        if (mode == Mode.Shopping)
        {
            OutfitManager.ConsumePick();
            OutfitManager.UnlockWardrobe();
        }
        Close();
    }

    private void Close()
    {
        open = false;
        selected = -1;
        Resume();
        if (canvasGO != null) Destroy(canvasGO);
        ClearLists();
        closeRect = null;

        var cb = onDone;
        onDone = null;
        cb?.Invoke();
    }

    private void ClearLists()
    {
        cardRects.Clear(); cardFills.Clear(); cardRings.Clear(); cardShadows.Clear(); cardGroups.Clear();
        badgeRects.Clear(); selScale.Clear(); badgeScale.Clear(); cardData.Clear();
    }

    private void RefreshSelection()
    {
        for (int i = 0; i < cardFills.Count; i++)
        {
            bool on = i == selected;
            cardFills[i].color = on ? CardFillOn : CardFill;
            cardRings[i].color = on ? Accent : RingOff;
            cardShadows[i].color = new Color(0f, 0f, 0f, on ? 0.55f : 0.38f);
        }
        bool ready = selected >= 0;
        if (confirmBg != null) confirmBg.color = ready ? Accent : BtnOffFill;
        if (confirmText != null) confirmText.color = ready ? AccentText : BtnOffText;
        if (confirmGlow != null) confirmGlow.color = new Color(Accent.r, Accent.g, Accent.b, ready ? 0.45f : 0f);
    }

    // ---------- UI (kodla oluşturulur) ----------

    private void Build(Mode newMode, Action done)
    {
        mode = newMode;
        onDone = done;
        var m = OutfitManager.Instance;
        EnsureSprites();

        canvasGO = new GameObject("OutfitSelectionCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;   // DayEndSkinCard (500) ve diğer arayüzlerin üstünde
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(900, 1600);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        rootGroup = canvasGO.AddComponent<CanvasGroup>();
        rootGroup.alpha = 0f;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Transform root = canvasGO.transform;

        // Zemin: dikey gradyan + arkada yumuşak ışık
        var bgImg = MakeImage("Backdrop", root, sprGradient, Color.white);
        Stretch(bgImg.rectTransform);
        bgImg.raycastTarget = true;   // arkadaki oyuna dokunuş geçmesin
        var glow = MakeImage("Glow", root, sprGlow, new Color(Accent.r, Accent.g, Accent.b, 0.16f));
        Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1500f, 1500f));

        // Başlık
        var title = MakeText("Title", root, font, 66, FontStyle.Bold, TextAnchor.MiddleCenter, Cream);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(840f, 90f));
        title.text = mode == Mode.Shopping ? shoppingTitle : wardrobeTitle;

        var sub = MakeText("Subtitle", root, font, 32, FontStyle.Normal, TextAnchor.MiddleCenter, CreamSoft);
        Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(840f, 46f));
        sub.text = mode == Mode.Shopping ? shoppingSubtitle : wardrobeSubtitle;

        var line = MakeSliced("TitleLine", root, sprFill, Accent);
        Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -208f), new Vector2(84f, 8f));

        // Kart ızgarası
        var list = mode == Mode.Shopping ? m.UnownedOutfits() : m.OwnedOutfits();

        int cols = Mathf.Max(1, columns);
        int rows = Mathf.CeilToInt(list.Count / (float)cols);
        // Kartlar ekrana sığmıyorsa (çok kıyafet) küçült: başlık ve buton için yer bırakılır
        float availW = 840f, availH = 1040f;
        float fullW = cols * cardSize.x + (cols - 1) * spacing;
        float fullH = rows * cardSize.y + (rows - 1) * spacing;
        float fit = Mathf.Min(1f, availW / fullW, availH / fullH);
        Vector2 cs = cardSize * fit;
        float gridW = cols * cs.x + (cols - 1) * spacing;
        float gridH = rows * cs.y + (rows - 1) * spacing;

        var gridGO = new GameObject("Grid", typeof(RectTransform));
        gridGO.transform.SetParent(root, false);
        var gridRT = (RectTransform)gridGO.transform;
        Place(gridRT, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(gridW, gridH));
        var grid = gridGO.AddComponent<GridLayoutGroup>();
        grid.cellSize = cs;
        grid.spacing = new Vector2(spacing, spacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;
        grid.childAlignment = TextAnchor.UpperCenter;

        // Oyuncunun şu anki vücut aşaması (0 = Start, 1 = Mid, 2 = Fit): kartlardaki kıyafetler de bu aşamada görünür
        int stage = LookProgress.Stage(LookProgress.Get(LookTrack.Fitness), 3);

        ClearLists();
        foreach (var o in list)
        {
            var cardGO = new GameObject("Card_" + o.id, typeof(RectTransform), typeof(CanvasGroup));
            cardGO.transform.SetParent(gridRT, false);
            var rt = (RectTransform)cardGO.transform;
            var cg = cardGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;

            // yumuşak gölge, dolgu, çerçeve
            var shadow = MakeSliced("Shadow", rt, sprShadow, new Color(0f, 0f, 0f, 0.38f));
            shadow.rectTransform.anchorMin = Vector2.zero; shadow.rectTransform.anchorMax = Vector2.one;
            shadow.rectTransform.offsetMin = new Vector2(-44f, -44f - 14f);
            shadow.rectTransform.offsetMax = new Vector2(44f, 44f - 14f);

            var fill = MakeSliced("Fill", rt, sprFill, CardFill);
            Stretch(fill.rectTransform);
            var ring = MakeSliced("Ring", rt, sprRing, RingOff);
            Stretch(ring.rectTransform);

            // Karakter: kafa + kıyafet (aynı 536x800 tuval) ya da ikon
            float bottomPad = 92f * fit, topPad = 14f * fit;
            bool layered = headSprite != null && !o.previewUsesIcon && o.start != null;
            if (layered)
            {
                var head = MakeImage("Head", rt, headSprite, Color.white);
                var body = MakeImage("Body", rt, o.Stages[stage], Color.white);
                foreach (var img in new[] { head, body })
                {
                    img.preserveAspect = true;
                    img.rectTransform.anchorMin = Vector2.zero;
                    img.rectTransform.anchorMax = Vector2.one;
                    img.rectTransform.offsetMin = new Vector2(10f, bottomPad);
                    img.rectTransform.offsetMax = new Vector2(-10f, -topPad);
                }
            }
            else
            {
                var icon = MakeImage("Icon", rt, o.icon, Color.white);
                icon.preserveAspect = true;
                icon.rectTransform.anchorMin = Vector2.zero;
                icon.rectTransform.anchorMax = Vector2.one;
                icon.rectTransform.offsetMin = new Vector2(16f, bottomPad);
                icon.rectTransform.offsetMax = new Vector2(-16f, -topPad - 6f);
            }

            // İsim hapı
            var pill = MakeSliced("NamePill", rt, sprFill, new Color(0f, 0f, 0f, 0.30f));
            pill.rectTransform.anchorMin = new Vector2(0f, 0f);
            pill.rectTransform.anchorMax = new Vector2(1f, 0f);
            pill.rectTransform.pivot = new Vector2(0.5f, 0f);
            pill.rectTransform.offsetMin = new Vector2(16f, 16f);
            pill.rectTransform.offsetMax = new Vector2(-16f, 16f + 62f);
            var label = MakeText("Label", pill.rectTransform, font, 36, FontStyle.Bold, TextAnchor.MiddleCenter, Cream);
            Stretch(label.rectTransform);
            label.text = o.displayName;

            // "Giyili" etiketi
            if (o == m.Current)
            {
                var tag = MakeSliced("WornTag", rt, sprFill, new Color(Accent.r, Accent.g, Accent.b, 0.92f));
                Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(112f, 40f));
                var tagText = MakeText("WornText", tag.rectTransform, font, 24, FontStyle.Bold, TextAnchor.MiddleCenter, AccentText);
                Stretch(tagText.rectTransform);
                tagText.text = "Giyili";
            }

            // Seçim rozeti (onay işareti)
            var badge = MakeImage("Badge", rt, sprCircle, Accent);
            Place(badge.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30f, -30f), new Vector2(54f, 54f));
            var tick = MakeImage("Tick", badge.rectTransform, sprCheck, AccentText);
            tick.rectTransform.anchorMin = Vector2.zero; tick.rectTransform.anchorMax = Vector2.one;
            tick.rectTransform.offsetMin = new Vector2(11f, 11f); tick.rectTransform.offsetMax = new Vector2(-11f, -11f);
            badge.rectTransform.localScale = Vector3.zero;

            cardRects.Add(rt); cardFills.Add(fill); cardRings.Add(ring); cardShadows.Add(shadow);
            cardGroups.Add(cg); badgeRects.Add(badge.rectTransform);
            selScale.Add(1f); badgeScale.Add(0f); cardData.Add(o);
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(gridRT);

        // Onay butonu (+ gardırop modunda Kapat)
        bool wardrobe = mode == Mode.Wardrobe;
        var confirmGO = new GameObject("Confirm", typeof(RectTransform));
        confirmGO.transform.SetParent(root, false);
        confirmRect = (RectTransform)confirmGO.transform;
        Place(confirmRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
              new Vector2(wardrobe ? 120f : 0f, 78f), new Vector2(wardrobe ? 480f : 600f, 116f));

        confirmGlow = MakeSliced("Glow", confirmRect, sprShadow, new Color(Accent.r, Accent.g, Accent.b, 0f));
        confirmGlow.rectTransform.anchorMin = Vector2.zero; confirmGlow.rectTransform.anchorMax = Vector2.one;
        confirmGlow.rectTransform.offsetMin = new Vector2(-44f, -44f - 6f);
        confirmGlow.rectTransform.offsetMax = new Vector2(44f, 44f - 6f);

        confirmBg = MakeSliced("Fill", confirmRect, sprFill, BtnOffFill);
        Stretch(confirmBg.rectTransform);
        confirmText = MakeText("Text", confirmRect, font, 48, FontStyle.Bold, TextAnchor.MiddleCenter, BtnOffText);
        Stretch(confirmText.rectTransform);
        confirmText.text = confirmLabel;

        closeRect = null;
        if (wardrobe)
        {
            var closeGO = new GameObject("Close", typeof(RectTransform));
            closeGO.transform.SetParent(root, false);
            closeRect = (RectTransform)closeGO.transform;
            Place(closeRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-300f, 78f), new Vector2(240f, 116f));
            var closeRing = MakeSliced("Ring", closeRect, sprRing, new Color(1f, 1f, 1f, 0.35f));
            Stretch(closeRing.rectTransform);
            var closeText = MakeText("Text", closeRect, font, 42, FontStyle.Bold, TextAnchor.MiddleCenter, Cream);
            Stretch(closeText.rectTransform);
            closeText.text = closeLabel;
        }

        selected = -1;
        RefreshSelection();
        open = true;
        openedAt = Time.unscaledTime;

        // Oyunu durdur (panel unscaled zamanla çalışır)
        prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        paused = true;
    }

    internal static bool TryGetPress(out Vector2 pos)
    {
        pos = default;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pos = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pos = Mouse.current.position.ReadValue();
            return true;
        }
        return false;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Image MakeSliced(string name, Transform parent, Sprite sprite, Color color)
    {
        var img = MakeImage(name, parent, sprite, color);
        img.type = Image.Type.Sliced;
        return img;
    }

    private static Text MakeText(string name, Transform parent, Font font, int size, FontStyle style, TextAnchor anchor, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font; t.fontSize = size; t.fontStyle = style;
        t.alignment = anchor; t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // ---------- Kodla üretilen sprite'lar (dosya gerekmez) ----------

    internal static Sprite sprFill, sprRing, sprShadow, sprCircle, sprGlow, sprCheck, sprGradient;

    internal static void EnsureSprites()
    {
        if (sprFill != null) return;
        sprFill = RoundRect(72, 0f, 30f, 0, 0f, 0f);
        sprRing = RoundRect(72, 0f, 30f, 1, 3f, 0f);
        sprShadow = RoundRect(160, 44f, 30f, 2, 0f, 40f);
        sprCircle = Circle(64);
        sprGlow = Glow(128);
        sprCheck = Check(64);
        sprGradient = Gradient();
    }

    private static Texture2D NewTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }

    // mode: 0 dolu, 1 sadece çerçeve, 2 yumuşak gölge. 9-dilim sprite döner.
    private static Sprite RoundRect(int size, float inset, float radius, int mode, float ringW, float feather)
    {
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        float half = size * 0.5f - inset;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Abs(x + 0.5f - size * 0.5f) - (half - radius);
                float cy = Mathf.Abs(y + 0.5f - size * 0.5f) - (half - radius);
                float d = new Vector2(Mathf.Max(cx, 0f), Mathf.Max(cy, 0f)).magnitude + Mathf.Min(Mathf.Max(cx, cy), 0f) - radius;
                float a;
                if (mode == 0) a = Mathf.Clamp01(0.5f - d);
                else if (mode == 1) a = Mathf.Clamp01(0.5f - (Mathf.Abs(d + ringW * 0.5f) - ringW * 0.5f));
                else a = d <= 0f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - d / feather), 2f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        float b = inset + radius + 2f;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    private static Sprite Circle(int size)
    {
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        float r = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude - r;
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite Glow(int size)
    {
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite Check(int size)
    {
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        Vector2 a = new Vector2(0.20f, 0.52f) * size, b = new Vector2(0.42f, 0.30f) * size, c = new Vector2(0.80f, 0.72f) * size;
        float w = size * 0.11f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(SegDist(p, a, b), SegDist(p, b, c)) - w;
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }

    private static Sprite Gradient()
    {
        const int h = 256;
        var tex = NewTex(4, h);
        Color top = new Color(0.17f, 0.10f, 0.18f, 1f);
        Color mid = new Color(0.11f, 0.07f, 0.13f, 1f);
        Color bot = new Color(0.07f, 0.05f, 0.09f, 1f);
        for (int y = 0; y < h; y++)
        {
            float t = y / (h - 1f);   // 0 = alt, 1 = üst
            Color c = t > 0.5f ? Color.Lerp(mid, top, (t - 0.5f) * 2f) : Color.Lerp(bot, mid, t * 2f);
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
    }
}