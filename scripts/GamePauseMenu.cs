using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Ana menü + duraklat menüsü. Kodla kurulur, sahne ayarı gerekmez, dokunuşu Input System'den okur.
///
///  • Açılış ekranı: "Start Scene" (varsayılan "Menu") sahnesi açılınca ana menü görünür:
///    başlık, Elif (giydiği kıyafetle), Oyna / Gardırop / Ayarlar. "Oyna" → "Game Scene" sahnesini yükler.
///  • Oyun sahnesinde köşede küçük bir duraklat butonu durur. Dokununca oyun durur (Time.timeScale = 0)
///    ve menü açılır: Devam · Gardırop · Ayarlar · Ana menü.
///  • Gardırop ilk kıyafet alındıktan sonra açılır (alınmış en az 2 kıyafet gerekir).
///  • Ayarlar: Ses (AudioListener.volume, kaydedilir) ve Titreşim (GamePauseMenu.VibrationEnabled).
///  • Android geri tuşu (Escape): menüyü açar / ayarlardan geri döner / menüyü kapatır.
///
/// Kurulum: OutfitSystem objesine (OutfitManager ile aynı objeye) ekle. Sahneler arası kalıcıdır.
/// "Visible Scenes" boşsa duraklat butonu her sahnede görünür; doluysa sadece yazdığın sahne adlarında.
/// </summary>
public class GamePauseMenu : MonoBehaviour
{
    private enum Corner { TopLeft, TopRight, BottomLeft, BottomRight }

    [SerializeField] private Corner corner = Corner.TopRight;
    [Tooltip("Duraklat butonunun köşeden uzaklığı (referans çözünürlük 900x1600).")]
    [SerializeField] private Vector2 margin = new Vector2(30f, 30f);
    [Tooltip("Boşsa her sahnede görünür. Doluysa sadece bu sahne adlarında görünür.")]
    [SerializeField] private List<string> visibleScenes = new List<string>();
    [Tooltip("Pause menüsündeki 'Ana menü' butonunun gideceği sahne. Boş bırakırsan aşağıdaki Start Scene kullanılır.")]
    [SerializeField] private string mainMenuScene = "";

    [Header("Açılış ekranı (oyun açılınca ana menü)")]
    [Tooltip("Ana menü sahnesinin adı. Bu sahne açılınca ana menü ekranı gösterilir. Bu sahne Build Settings'te olmalı.")]
    [SerializeField] private string startScene = "Menu";
    [Tooltip("'Oyna'ya basınca yüklenecek oyun sahnesinin adı.")]
    [SerializeField] private string gameScene = "Game";
    [SerializeField] private string gameTitle = "Glowly";
    [SerializeField] private string tagline = "";
    [Tooltip("Menünün arka planı. Oyunun odasını (bg_room_0) ata. Boşsa pastel gradyan kullanılır.")]
    [SerializeField] private Sprite backgroundSprite;

    private const float PreviewY = 90f;
    private const string KeyVolume = "settings_volume";
    private const string KeyVibration = "settings_vibration";

    public static float Volume => PlayerPrefs.GetFloat(KeyVolume, 1f);
    /// <summary>Kendi kodunda titreşimden önce kontrol et: if (GamePauseMenu.VibrationEnabled) Handheld.Vibrate();</summary>
    public static bool VibrationEnabled => PlayerPrefs.GetInt(KeyVibration, 1) == 1;
    public static bool IsOpen { get; private set; }

    private class Btn
    {
        public RectTransform rt;
        public Image fill, lip, shadow, highlight, icon;
        public Text text;
        public Action click;
        public Func<bool> enabled = () => true;
        public Func<string> label;
        public bool primary;
    }

    private class Deco
    {
        public RectTransform rt;
        public Image img;
        public float x, y, speed, sway, phase, baseAlpha, size;
    }

    // Pastel tema: oyunun sıcak odasına uyumlu şeftali / pembe / lavanta + mercan vurgu
    private static readonly Color Ink = new Color(0.40f, 0.14f, 0.28f, 1f);
    private static readonly Color InkSoft = new Color(0.40f, 0.14f, 0.28f, 0.62f);
    private static readonly Color Coral = new Color(1.00f, 0.42f, 0.52f, 1f);
    private static readonly Color CoralDark = new Color(0.84f, 0.26f, 0.40f, 1f);
    private static readonly Color PinkLip = new Color(0.93f, 0.70f, 0.80f, 1f);
    private static readonly Color White = Color.white;

    private GameObject buttonCanvas, menuCanvas, mainPage, settingsPage, startPage;
    private RectTransform pauseBtnRect, sliderTrack, sliderHit, previewRT, floorShadowRT;
    private Image sliderFill, previewHead, previewBody, veil;
    private RectTransform knob;
    private Text volumeText;
    private CanvasGroup menuGroup;
    private readonly List<Btn> mainBtns = new List<Btn>();
    private readonly List<Btn> settingsBtns = new List<Btn>();
    private readonly List<Btn> startBtns = new List<Btn>();
    private readonly List<Deco> decos = new List<Deco>();
    private bool onSettings, dragging, wardrobeWasOpen, startMode, subscribed;
    private float prevScale = 1f, shownAt, openedAt, ignoreUntil;

    // ---------- Yaşam döngüsü ----------

    private void Start()
    {
        // OutfitManager'ın kopyası olan obje kendini siler; onda menü kurma
        var m = OutfitManager.Instance;
        if (m == null || m.gameObject != gameObject) return;

        AudioListener.volume = Volume;
        Build();

        SceneManager.sceneLoaded += OnSceneLoaded;
        subscribed = true;
        if (IsStartScene(SceneManager.GetActiveScene())) OpenStart();
    }

    private bool IsStartScene(Scene sc)
    {
        return !string.IsNullOrEmpty(startScene) && sc.name == startScene;
    }

    private void OnSceneLoaded(Scene sc, LoadSceneMode lm)
    {
        if (menuCanvas == null) return;
        if (IsStartScene(sc)) { OpenStart(); return; }
        if (startMode)
        {
            startMode = false;
            IsOpen = false;
            menuCanvas.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        // Kopya (kendini silen) OutfitSystem hiçbir şey kurmadı; statik durumu bozmasın
        if (menuCanvas == null && buttonCanvas == null) return;

        if (subscribed) SceneManager.sceneLoaded -= OnSceneLoaded;
        if (IsOpen && !startMode) Time.timeScale = prevScale;
        IsOpen = false;
        if (buttonCanvas != null) Destroy(buttonCanvas);
        if (menuCanvas != null) Destroy(menuCanvas);
    }

    private bool CanShowButton()
    {
        if (OutfitSelectionPanel.IsOpen) return false;
        if (DayEndSkinCard.IsShowing) return false;
        if (IsStartScene(SceneManager.GetActiveScene())) return false;
        if (visibleScenes.Count > 0 && !visibleScenes.Contains(SceneManager.GetActiveScene().name)) return false;
        return true;
    }

    private void Update()
    {
        if (buttonCanvas == null) return;

        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        if (!IsOpen)
        {
            bool show = CanShowButton();
            if (show != buttonCanvas.activeSelf)
            {
                buttonCanvas.SetActive(show);
                if (show) shownAt = Time.unscaledTime;
            }
            if (!show) return;
            if (escape) { Open(); return; }
            if (Time.unscaledTime - shownAt < 0.3f) return;
            if (OutfitSelectionPanel.TryGetPress(out Vector2 p) &&
                RectTransformUtility.RectangleContainsScreenPoint(pauseBtnRect, p, null))
                Open();
            return;
        }

        // Menü açık. Gardırop paneli açıkken girdiyi o yönetir.
        if (OutfitSelectionPanel.IsOpen) { wardrobeWasOpen = true; return; }
        if (wardrobeWasOpen) { wardrobeWasOpen = false; ignoreUntil = Time.unscaledTime + 0.3f; }

        menuGroup.alpha = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.18f);
        AnimateDecor();
        RefreshButtons();
        if (startMode) { RefreshPreview(); AnimatePreview(); }

        if (escape)
        {
            if (onSettings) ShowPage(false);
            else if (!startMode) Close();
            return;
        }

        if (dragging)
        {
            if (TryGetHeld(out Vector2 hp)) SetVolumeFromScreen(hp);
            else { dragging = false; PlayerPrefs.Save(); }
            return;
        }

        if (Time.unscaledTime < ignoreUntil || Time.unscaledTime - openedAt < 0.25f) return;
        if (!OutfitSelectionPanel.TryGetPress(out Vector2 pos)) return;

        if (onSettings && RectTransformUtility.RectangleContainsScreenPoint(sliderHit, pos, null))
        {
            dragging = true;
            SetVolumeFromScreen(pos);
            return;
        }

        var list = onSettings ? settingsBtns : (startMode ? startBtns : mainBtns);
        foreach (var b in list)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(b.rt, pos, null)) continue;
            if (!b.enabled())
            {
                Debug.LogWarning("'" + b.text.text + "' düğmesi devre dışı. Oyna için: Build Profiles > Scene List'te '" + gameScene +
                                 "' sahnesi olmalı ve GamePauseMenu > Game Scene alanındaki ad sahne adıyla birebir aynı olmalı (büyük/küçük harf dahil).");
                return;
            }
            b.click();
            return;
        }
    }

    // ---------- Açma / kapama ----------

    private void OpenStart()
    {
        startMode = true;
        IsOpen = true;
        Time.timeScale = 1f;
        buttonCanvas.SetActive(false);
        menuCanvas.SetActive(true);
        menuGroup.alpha = 0f;
        openedAt = Time.unscaledTime;
        dragging = false;
        ShowPage(false);
        RefreshButtons();
        RefreshPreview();
    }

    private void StartGame()
    {
        Debug.Log("Oyun başlatılıyor: '" + gameScene + "' sahnesi yükleniyor.");
        startMode = false;
        IsOpen = false;
        menuCanvas.SetActive(false);
        SceneManager.LoadScene(gameScene);
    }

    private void Open()
    {
        startMode = false;
        IsOpen = true;
        prevScale = Time.timeScale;
        Time.timeScale = 0f;
        buttonCanvas.SetActive(false);
        menuCanvas.SetActive(true);
        menuGroup.alpha = 0f;
        openedAt = Time.unscaledTime;
        dragging = false;
        ShowPage(false);
        RefreshButtons();
    }

    private void Close()
    {
        IsOpen = false;
        Time.timeScale = prevScale;
        menuCanvas.SetActive(false);
        buttonCanvas.SetActive(true);
        shownAt = Time.unscaledTime;
    }

    private void ShowPage(bool settings)
    {
        onSettings = settings;
        mainPage.SetActive(!settings && !startMode);
        startPage.SetActive(!settings && startMode);
        settingsPage.SetActive(settings);
        if (veil != null) veil.color = new Color(1f, 0.96f, 0.95f, (startMode && !settings) ? 0.0f : 0.55f);
        ignoreUntil = Time.unscaledTime + 0.15f;
    }

    private string MainMenuTarget()
    {
        return !string.IsNullOrEmpty(mainMenuScene) ? mainMenuScene : startScene;
    }

    private void GoMainMenu()
    {
        IsOpen = false;
        startMode = false;
        Time.timeScale = 1f;
        menuCanvas.SetActive(false);
        SceneManager.LoadScene(MainMenuTarget());   // başlangıç sahnesiyse sceneLoaded ana menüyü açar
    }

    // ---------- Önizleme (Elif) ----------

    private void RefreshPreview()
    {
        var m = OutfitManager.Instance;
        var cur = m != null ? m.Current : null;
        if (cur == null || previewBody == null) return;

        var head = OutfitSelectionPanel.HeadSprite;
        bool layered = head != null && !cur.previewUsesIcon && cur.start != null;
        int stage = LookProgress.Stage(LookProgress.Get(LookTrack.Fitness), 3);

        previewHead.sprite = head;
        previewHead.enabled = layered;
        previewBody.sprite = layered ? cur.Stages[stage] : cur.icon;
        previewBody.enabled = previewBody.sprite != null;
    }

    private void AnimatePreview()
    {
        float t = Time.unscaledTime;
        float bob = Mathf.Sin(t * 1.7f);
        if (previewRT != null) previewRT.anchoredPosition = new Vector2(0f, PreviewY + bob * 9f);
        if (floorShadowRT != null)
        {
            float k = 1f - bob * 0.06f;
            floorShadowRT.localScale = new Vector3(k, k, 1f);
        }
    }

    private void AnimateDecor()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;
        foreach (var d in decos)
        {
            d.y += d.speed * dt;
            if (d.y > 900f) d.y = -900f;
            float x = d.x + Mathf.Sin(t * 0.6f + d.phase) * d.sway;
            d.rt.anchoredPosition = new Vector2(x, d.y);
            float tw = 0.65f + 0.35f * Mathf.Sin(t * 2.2f + d.phase * 3f);
            var c = d.img.color; c.a = d.baseAlpha * tw; d.img.color = c;
            d.rt.localScale = Vector3.one * (0.9f + 0.15f * Mathf.Sin(t * 1.4f + d.phase));
        }
    }

    // ---------- Ayarlar ----------

    private void SetVolume(float v)
    {
        v = Mathf.Clamp01(v);
        AudioListener.volume = v;
        PlayerPrefs.SetFloat(KeyVolume, v);
        sliderFill.rectTransform.anchorMax = new Vector2(v, 1f);
        knob.anchorMin = knob.anchorMax = new Vector2(v, 0.5f);
        volumeText.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    private void SetVolumeFromScreen(Vector2 screen)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(sliderTrack, screen, null, out Vector2 local)) return;
        float w = sliderTrack.rect.width;
        SetVolume(Mathf.InverseLerp(-w * 0.5f, w * 0.5f, local.x));
    }

    private void ToggleVibration()
    {
        PlayerPrefs.SetInt(KeyVibration, VibrationEnabled ? 0 : 1);
        PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
        if (VibrationEnabled) Handheld.Vibrate();   // açıldığını hissettir
#endif
    }

    private static bool WardrobeAvailable()
    {
        var m = OutfitManager.Instance;
        return OutfitManager.WardrobeUnlocked && m != null && m.OwnedOutfits().Count >= 2;
    }

    // ---------- Görünüm ----------

    private void RefreshButtons()
    {
        Refresh(mainBtns);
        Refresh(settingsBtns);
        Refresh(startBtns);
    }

    private static void Refresh(List<Btn> list)
    {
        foreach (var b in list)
        {
            bool on = b.enabled();
            if (b.label != null) b.text.text = b.label();
            float a = on ? 1f : 0.45f;
            if (b.primary)
            {
                b.fill.color = new Color(Coral.r, Coral.g, Coral.b, a);
                b.lip.color = new Color(CoralDark.r, CoralDark.g, CoralDark.b, a);
                b.text.color = new Color(1f, 1f, 1f, on ? 1f : 0.7f);
                b.highlight.color = new Color(1f, 1f, 1f, on ? 0.22f : 0.08f);
                b.shadow.color = new Color(Coral.r, Coral.g, Coral.b, on ? 0.40f : 0.12f);
                if (b.icon != null) b.icon.color = new Color(1f, 1f, 1f, on ? 1f : 0.7f);
            }
            else
            {
                b.fill.color = new Color(1f, 1f, 1f, on ? 0.96f : 0.55f);
                b.lip.color = new Color(PinkLip.r, PinkLip.g, PinkLip.b, on ? 1f : 0.5f);
                b.text.color = on ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.38f);
                b.highlight.color = new Color(1f, 1f, 1f, 0f);
                b.shadow.color = new Color(0.75f, 0.35f, 0.5f, on ? 0.28f : 0.10f);
                if (b.icon != null) b.icon.color = on ? Coral : new Color(Coral.r, Coral.g, Coral.b, 0.4f);
            }
        }
    }

    private void Build()
    {
        OutfitSelectionPanel.EnsureSprites();
        EnsureThemeSprites();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // --- Duraklat butonu ---
        buttonCanvas = NewCanvas("PauseButtonCanvas", 450, out Transform btnRoot);
        var go = new GameObject("PauseButton", typeof(RectTransform));
        go.transform.SetParent(btnRoot, false);
        pauseBtnRect = (RectTransform)go.transform;
        bool top = corner == Corner.TopLeft || corner == Corner.TopRight;
        bool right = corner == Corner.TopRight || corner == Corner.BottomRight;
        var anchor = new Vector2(right ? 1f : 0f, top ? 1f : 0f);
        pauseBtnRect.anchorMin = pauseBtnRect.anchorMax = anchor;
        pauseBtnRect.pivot = anchor;
        pauseBtnRect.anchoredPosition = new Vector2(right ? -margin.x : margin.x, top ? -margin.y : margin.y);
        pauseBtnRect.sizeDelta = new Vector2(96f, 96f);

        var sh = NewImage("Shadow", pauseBtnRect, OutfitSelectionPanel.sprShadow, new Color(0.75f, 0.30f, 0.45f, 0.35f), true);
        sh.rectTransform.anchorMin = Vector2.zero; sh.rectTransform.anchorMax = Vector2.one;
        sh.rectTransform.offsetMin = new Vector2(-44f, -56f); sh.rectTransform.offsetMax = new Vector2(44f, 32f);
        var lp = NewImage("Lip", pauseBtnRect, OutfitSelectionPanel.sprFill, PinkLip, true);
        lp.rectTransform.anchorMin = Vector2.zero; lp.rectTransform.anchorMax = Vector2.one;
        lp.rectTransform.offsetMin = new Vector2(0f, -7f); lp.rectTransform.offsetMax = new Vector2(0f, -7f);
        var f = NewImage("Fill", pauseBtnRect, OutfitSelectionPanel.sprFill, White, true);
        Stretch(f.rectTransform);
        for (int i = 0; i < 2; i++)
        {
            var bar = NewImage("Bar" + i, pauseBtnRect, OutfitSelectionPanel.sprFill, Coral, true);
            Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(i == 0 ? -13f : 13f, 0f), new Vector2(14f, 40f));
        }

        // --- Menü ---
        menuCanvas = NewCanvas("PauseMenuCanvas", 550, out Transform menuRoot);
        menuGroup = menuCanvas.AddComponent<CanvasGroup>();

        bool hasRoom = backgroundSprite != null;
        var bg = NewImage("Backdrop", menuRoot, hasRoom ? backgroundSprite : sprBackdrop, White, false);
        if (hasRoom)
        {
            // Oyunun odası ekranı kaplasın (oran korunur, taşan kısım kırpılır)
            bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bg.rectTransform.anchoredPosition = Vector2.zero;
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = backgroundSprite.rect.width / backgroundSprite.rect.height;
        }
        else Stretch(bg.rectTransform);
        bg.raycastTarget = true;   // arkadaki oyuna dokunuş geçmesin

        if (!hasRoom)
        {
            var blobA = NewImage("BlobA", menuRoot, OutfitSelectionPanel.sprGlow, new Color(1f, 1f, 1f, 0.55f), false);
            Place(blobA.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(260f, 620f), new Vector2(1100f, 1100f));
            var blobB = NewImage("BlobB", menuRoot, OutfitSelectionPanel.sprGlow, new Color(1f, 0.55f, 0.72f, 0.30f), false);
            Place(blobB.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300f, -520f), new Vector2(1200f, 1200f));
        }
        else
        {
            // Odanın üstünde ince bir sis: duraklat/ayarlar sayfalarında yazılar okunsun
            veil = NewImage("Veil", menuRoot, null, new Color(1f, 0.96f, 0.95f, 0f), false);
            Stretch(veil.rectTransform);
        }

        BuildDecor(menuRoot);

        mainPage = NewPage("MainPage", menuRoot);
        settingsPage = NewPage("SettingsPage", menuRoot);
        startPage = NewPage("StartPage", menuRoot);

        // Açılış ekranı
        var stageGlow = NewImage("StageGlow", startPage.transform, OutfitSelectionPanel.sprGlow, new Color(1f, 1f, 1f, hasRoom ? 0.28f : 0.85f), false);
        Place(stageGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(900f, 900f));

        var floor = NewImage("FloorShadow", startPage.transform, OutfitSelectionPanel.sprCircle, new Color(0.55f, 0.22f, 0.38f, 0.22f), false);
        floorShadowRT = floor.rectTransform;
        Place(floorShadowRT, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -192f), new Vector2(300f, 46f));

        var preview = new GameObject("Preview", typeof(RectTransform));
        preview.transform.SetParent(startPage.transform, false);
        previewRT = (RectTransform)preview.transform;
        Place(previewRT, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, PreviewY), new Vector2(440f, 660f));
        previewHead = NewImage("Head", previewRT, null, White, false);
        previewBody = NewImage("Body", previewRT, null, White, false);
        foreach (var im in new[] { previewHead, previewBody }) { Stretch(im.rectTransform); im.preserveAspect = true; im.enabled = false; }

        var gt = NewText("GameTitle", startPage.transform, font, 120, FontStyle.Bold, TextAnchor.MiddleCenter, White);
        Place(gt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 600f), new Vector2(860f, 160f));
        gt.text = gameTitle == "Glow Up" ? "Glowly" : gameTitle;   // eski varsayılan adı otomatik düzelt
        var ol = gt.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.86f, 0.28f, 0.46f, 1f);
        ol.effectDistance = new Vector2(4f, -4f);
        var sd = gt.gameObject.AddComponent<Shadow>();
        sd.effectColor = new Color(0.55f, 0.15f, 0.35f, 0.40f);
        sd.effectDistance = new Vector2(0f, -12f);

        if (!string.IsNullOrEmpty(tagline))
        {
            var tg = NewText("Tagline", startPage.transform, font, 36, FontStyle.Bold, TextAnchor.MiddleCenter, Ink);
            Place(tg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 500f), new Vector2(860f, 54f));
            tg.text = tagline;
        }

        AddBtn(startBtns, startPage.transform, font, "Oyna", -350f, true, () => Application.CanStreamedLevelBeLoaded(gameScene), StartGame, null, sprPlay);
        AddBtn(startBtns, startPage.transform, font, "Gardırop", -492f, false, WardrobeAvailable, () => OutfitSelectionPanel.OpenWardrobe(),
               () => WardrobeAvailable() ? "Gardırop" : "Gardırop (kilitli)", sprHanger);
        AddBtn(startBtns, startPage.transform, font, "Ayarlar", -634f, false, () => true, () => ShowPage(true), null, sprGear);

        // Duraklat menüsü
        AddHeader(mainPage.transform, font, "Duraklatıldı");
        float y = 150f;
        AddBtn(mainBtns, mainPage.transform, font, "Devam", y, true, () => true, Close, null, sprPlay); y -= 152f;
        AddBtn(mainBtns, mainPage.transform, font, "Gardırop", y, false, WardrobeAvailable, () => OutfitSelectionPanel.OpenWardrobe(),
               () => WardrobeAvailable() ? "Gardırop" : "Gardırop (kilitli)", sprHanger); y -= 152f;
        AddBtn(mainBtns, mainPage.transform, font, "Ayarlar", y, false, () => true, () => ShowPage(true), null, sprGear); y -= 152f;
        if (!string.IsNullOrEmpty(MainMenuTarget()))
            AddBtn(mainBtns, mainPage.transform, font, "Ana menü", y, false,
                   () => Application.CanStreamedLevelBeLoaded(MainMenuTarget()), GoMainMenu);

        // Ayarlar sayfası
        AddHeader(settingsPage.transform, font, "Ayarlar");

        var volLabel = NewText("VolLabel", settingsPage.transform, font, 42, FontStyle.Bold, TextAnchor.MiddleLeft, Ink);
        Place(volLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-150f, 215f), new Vector2(300f, 60f));
        volLabel.text = "Ses";
        volumeText = NewText("VolValue", settingsPage.transform, font, 38, FontStyle.Bold, TextAnchor.MiddleRight, InkSoft);
        Place(volumeText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(150f, 215f), new Vector2(300f, 60f));

        var trackShadow = NewImage("TrackShadow", settingsPage.transform, OutfitSelectionPanel.sprShadow, new Color(0.75f, 0.35f, 0.5f, 0.22f), true);
        Place(trackShadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 126f), new Vector2(688f, 106f));
        var track = NewImage("Track", settingsPage.transform, OutfitSelectionPanel.sprFill, new Color(1f, 1f, 1f, 0.85f), true);
        sliderTrack = track.rectTransform;
        Place(sliderTrack, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(600f, 22f));
        sliderFill = NewImage("Fill", sliderTrack, OutfitSelectionPanel.sprFill, Coral, true);
        sliderFill.rectTransform.anchorMin = Vector2.zero; sliderFill.rectTransform.anchorMax = Vector2.one;
        sliderFill.rectTransform.offsetMin = sliderFill.rectTransform.offsetMax = Vector2.zero;
        var knobImg = NewImage("Knob", sliderTrack, OutfitSelectionPanel.sprCircle, White, false);
        knob = knobImg.rectTransform;
        knob.pivot = new Vector2(0.5f, 0.5f);
        knob.sizeDelta = new Vector2(62f, 62f);
        knob.anchoredPosition = Vector2.zero;
        var knobRing = NewImage("KnobRing", knob, OutfitSelectionPanel.sprCircle, Coral, false);
        Place(knobRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));

        var hit = new GameObject("SliderHit", typeof(RectTransform));
        hit.transform.SetParent(settingsPage.transform, false);
        sliderHit = (RectTransform)hit.transform;
        Place(sliderHit, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(680f, 110f));
        SetVolume(Volume);

        AddBtn(settingsBtns, settingsPage.transform, font, "Titreşim", -30f, false, () => true, ToggleVibration,
               () => "Titreşim: " + (VibrationEnabled ? "Açık" : "Kapalı"));
        AddBtn(settingsBtns, settingsPage.transform, font, "Geri", -182f, true, () => true, () => ShowPage(false));

        menuCanvas.SetActive(false);
        buttonCanvas.SetActive(false);
    }

    private void BuildDecor(Transform parent)
    {
        var rnd = new System.Random(7);
        Color[] cols =
        {
            new Color(1f, 1f, 1f, 0.8f),
            new Color(1f, 0.55f, 0.70f, 0.7f),
            new Color(0.76f, 0.66f, 0.96f, 0.75f),
            new Color(1f, 0.84f, 0.45f, 0.85f),
        };
        for (int i = 0; i < 18; i++)
        {
            bool star = i % 3 != 2;
            var c = cols[rnd.Next(cols.Length)];
            float size = star ? 26f + (float)rnd.NextDouble() * 38f : 18f + (float)rnd.NextDouble() * 44f;
            var img = NewImage("Deco" + i, parent, star ? sprStar : OutfitSelectionPanel.sprCircle, c, false);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            var d = new Deco
            {
                rt = img.rectTransform,
                img = img,
                x = ((float)rnd.NextDouble() - 0.5f) * 840f,
                y = ((float)rnd.NextDouble() - 0.5f) * 1700f,
                speed = 14f + (float)rnd.NextDouble() * 30f,
                sway = 10f + (float)rnd.NextDouble() * 26f,
                phase = (float)rnd.NextDouble() * 6.28f,
                baseAlpha = c.a,
                size = size
            };
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            decos.Add(d);
        }
    }

    private GameObject NewCanvas(string name, int order, out Transform root)
    {
        var c = new GameObject(name);
        c.transform.SetParent(transform, false);
        var canvas = c.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;   // seçim paneli 600'ün altında: gardırop menünün üstünde açılır
        var scaler = c.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(900, 1600);
        scaler.matchWidthOrHeight = 0.5f;
        c.AddComponent<GraphicRaycaster>();
        root = c.transform;
        return c;
    }

    private static GameObject NewPage(string name, Transform parent)
    {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        Stretch((RectTransform)g.transform);
        return g;
    }

    private static void AddHeader(Transform page, Font font, string text)
    {
        var t = NewText("Title", page, font, 82, FontStyle.Bold, TextAnchor.MiddleCenter, White);
        Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 400f), new Vector2(820f, 120f));
        t.text = text;
        var ol = t.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.86f, 0.28f, 0.46f, 1f);
        ol.effectDistance = new Vector2(3.5f, -3.5f);
        var sd = t.gameObject.AddComponent<Shadow>();
        sd.effectColor = new Color(0.55f, 0.15f, 0.35f, 0.35f);
        sd.effectDistance = new Vector2(0f, -9f);
    }

    private static void AddBtn(List<Btn> list, Transform page, Font font, string text, float y, bool primary,
                               Func<bool> enabled, Action click, Func<string> label = null, Sprite icon = null)
    {
        var go = new GameObject("Btn_" + text, typeof(RectTransform));
        go.transform.SetParent(page, false);
        var rt = (RectTransform)go.transform;
        Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(620f, 118f));

        var shadow = NewImage("Shadow", rt, OutfitSelectionPanel.sprShadow, Color.clear, true);
        shadow.rectTransform.anchorMin = Vector2.zero; shadow.rectTransform.anchorMax = Vector2.one;
        shadow.rectTransform.offsetMin = new Vector2(-44f, -44f - 16f); shadow.rectTransform.offsetMax = new Vector2(44f, 44f - 16f);

        var lip = NewImage("Lip", rt, OutfitSelectionPanel.sprFill, Color.white, true);
        lip.rectTransform.anchorMin = Vector2.zero; lip.rectTransform.anchorMax = Vector2.one;
        lip.rectTransform.offsetMin = new Vector2(0f, -10f); lip.rectTransform.offsetMax = new Vector2(0f, -10f);

        var fill = NewImage("Fill", rt, OutfitSelectionPanel.sprFill, Color.white, true);
        Stretch(fill.rectTransform);

        var hl = NewImage("Highlight", rt, OutfitSelectionPanel.sprFill, Color.clear, true);
        hl.rectTransform.anchorMin = new Vector2(0f, 0.5f); hl.rectTransform.anchorMax = Vector2.one;
        hl.rectTransform.offsetMin = new Vector2(8f, 0f); hl.rectTransform.offsetMax = new Vector2(-8f, -7f);

        Image ic = null;
        if (icon != null)
        {
            ic = NewImage("Icon", rt, icon, Color.white, false);
            Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(76f, 0f), new Vector2(54f, 54f));
        }

        var t = NewText("Text", rt, font, 48, FontStyle.Bold, TextAnchor.MiddleCenter, White);
        Stretch(t.rectTransform);
        if (icon != null) { t.rectTransform.offsetMin = new Vector2(40f, 0f); }
        t.text = text;

        list.Add(new Btn
        {
            rt = rt,
            fill = fill,
            lip = lip,
            shadow = shadow,
            highlight = hl,
            icon = ic,
            text = t,
            click = click,
            enabled = enabled,
            label = label,
            primary = primary
        });
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool sliced)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite; img.color = color; img.raycastTarget = false;
        if (sliced) img.type = Image.Type.Sliced;
        return img;
    }

    private static Text NewText(string name, Transform parent, Font font, int size, FontStyle style, TextAnchor anchor, Color color)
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

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static bool TryGetHeld(out Vector2 pos)
    {
        pos = default;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            pos = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            pos = Mouse.current.position.ReadValue();
            return true;
        }
        return false;
    }

    // ---------- Tema sprite'ları (kodla üretilir, dosya gerekmez) ----------

    private static Sprite sprBackdrop, sprStar, sprPlay, sprHanger, sprGear;

    private static void EnsureThemeSprites()
    {
        if (sprBackdrop != null) return;
        sprBackdrop = MakeBackdrop();
        sprStar = FromSdf(64, p =>
        {
            float x = Mathf.Abs(p.x) / 30f, y = Mathf.Abs(p.y) / 30f;
            float s = Mathf.Pow(x, 0.6667f) + Mathf.Pow(y, 0.6667f);
            return (s - 1f) * 14f;
        });
        sprPlay = FromSdf(96, p => PolyDist(p, new[] { new Vector2(-16f, -28f), new Vector2(30f, 0f), new Vector2(-16f, 28f) }) - 3f);
        sprHanger = FromSdf(96, p =>
        {
            float w = 3.6f;
            float hook = p.y > 26f ? Mathf.Abs((p - new Vector2(0f, 30f)).magnitude - 10f) - w : 999f;
            float neck = SegDist(p, new Vector2(0f, 20f), new Vector2(0f, 6f)) - w;
            float l = SegDist(p, new Vector2(0f, 6f), new Vector2(-38f, -20f)) - w;
            float r = SegDist(p, new Vector2(0f, 6f), new Vector2(38f, -20f)) - w;
            float b = SegDist(p, new Vector2(-38f, -20f), new Vector2(38f, -20f)) - w;
            return Mathf.Min(Mathf.Min(hook, neck), Mathf.Min(Mathf.Min(l, r), b));
        });
        sprGear = FromSdf(96, p =>
        {
            float r = p.magnitude;
            float ang = Mathf.Atan2(p.y, p.x);
            float t = Mathf.Clamp01(Mathf.Sin(8f * ang) * 2.5f + 0.5f);
            float outer = 26f + 9f * t;
            return Mathf.Max(r - outer, 12f - r);
        });
    }

    // sdf: merkeze göre piksel koordinatı -> işaretli uzaklık (negatif = içeride)
    private static Sprite FromSdf(int size, Func<Vector2, float> sdf)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = sdf(new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f));
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }

    // Dışbükey çokgen için yaklaşık işaretli uzaklık
    private static float PolyDist(Vector2 p, Vector2[] v)
    {
        Vector2 c = Vector2.zero;
        foreach (var q in v) c += q;
        c /= v.Length;
        float d = -999f;
        for (int i = 0; i < v.Length; i++)
        {
            Vector2 a = v[i], b = v[(i + 1) % v.Length];
            Vector2 e = (b - a).normalized;
            Vector2 n = new Vector2(e.y, -e.x);
            if (Vector2.Dot(n, (a + b) * 0.5f - c) < 0f) n = -n;
            d = Mathf.Max(d, Vector2.Dot(p - a, n));
        }
        return d;
    }

    private static Sprite MakeBackdrop()
    {
        const int h = 256;
        var tex = new Texture2D(4, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color top = new Color(1.00f, 0.91f, 0.84f, 1f);   // şeftali krem
        Color mid = new Color(1.00f, 0.80f, 0.86f, 1f);   // pembe
        Color bot = new Color(0.82f, 0.75f, 0.96f, 1f);   // lavanta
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