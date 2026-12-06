using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Game sahnesi arayüzü: süre, Glow/Özgüven çubukları, iyi/kötü sayacı, +/- yazıları,
/// aşama banner'ı ve tur sonunda gün özeti paneli. Kodla çizilir, boş bir objeye eklemen yeterli.
/// Gerekli: GameManager (OnTimeUp, ItemCollected, ConfirmRoundEnd eklenmiş hâliyle).
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("İsteğe bağlı (boşsa düz renk çizilir)")]
    [SerializeField] Sprite buttonSprite;          // btn_primary_normal

    [Header("Metinler")]
    [SerializeField] string nextDayButtonText = "Sonraki Gün";

    [Header("Cilt (cilt görevinin eşyaları)")]
    [SerializeField] float skinGoodDelta = 0.01f;    // iyi cilt eşyası başına artış
    [SerializeField] float skinBadDelta = 0.015f;    // kötü cilt eşyası başına düşüş

    static readonly string[] StageNames = { "Ham hal", "Düzen", "Stil", "Parlayan" };
    static readonly Color Dark = new Color(0.30f, 0.18f, 0.18f);
    static readonly Color GoodColor = new Color(0.50f, 0.90f, 0.55f);
    static readonly Color BadColor = new Color(1f, 0.45f, 0.45f);

    GameManager gm;
    Font font;
    Transform root;

    Text timerText, glowLabel, confLabel, goodText, badText, bannerText;
    RectTransform glowFill, confFill, summaryRoot, nextButton;
    Text summaryTitle, summaryBody, summaryQuote;

    float glowShown, confShown, glowTarget, confTarget;
    int goodCount, badCount;
    float sumGlow, sumConf, sumSkin, skinGain;
    bool summaryVisible, confirmed;
    GlowStage lastStage;
    Coroutine bannerRoutine;

    // ---------- yaşam döngüsü ----------

    void Start()
    {
        gm = GameManager.Instance;
        if (gm == null) { Debug.LogError("GameHUD: sahnede GameManager yok."); enabled = false; return; }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildUI();

        gm.OnMetersChanged += HandleMeters;
        gm.OnTimeChanged += HandleTime;
        gm.OnStageChanged += HandleStage;
        gm.OnRoundStarted += HandleRoundStarted;
        gm.OnTimeUp += HandleTimeUp;
        gm.ItemCollected += HandleItem;

        // GameManager.Start bizden önce çalışmış olabilir: mevcut durumu çek
        glowTarget = glowShown = gm.Glow01;
        confTarget = confShown = gm.Confidence01;
        lastStage = gm.CurrentStage;
        UpdateLabels();
        HandleTime(gm.TimeLeft);
    }

    void OnDestroy()
    {
        if (gm == null) return;
        gm.OnMetersChanged -= HandleMeters;
        gm.OnTimeChanged -= HandleTime;
        gm.OnStageChanged -= HandleStage;
        gm.OnRoundStarted -= HandleRoundStarted;
        gm.OnTimeUp -= HandleTimeUp;
        gm.ItemCollected -= HandleItem;
    }

    void Update()
    {
        // çubuklar akıcı hareket eder
        glowShown = Mathf.MoveTowards(glowShown, glowTarget, Time.unscaledDeltaTime * 0.8f);
        confShown = Mathf.MoveTowards(confShown, confTarget, Time.unscaledDeltaTime * 0.8f);
        glowFill.anchorMax = new Vector2(Mathf.Clamp01(glowShown), 1f);
        confFill.anchorMax = new Vector2(Mathf.Clamp01(confShown), 1f);

        if (summaryVisible && !confirmed) CheckNextButton();
    }

    // ---------- olaylar ----------

    void HandleMeters(float g, float c)
    {
        glowTarget = g;
        confTarget = c;
        UpdateLabels();
    }

    void HandleTime(float t)
    {
        int s = Mathf.CeilToInt(Mathf.Max(0f, t));
        timerText.text = (s / 60) + ":" + (s % 60).ToString("00");
        timerText.color = s <= 5 ? BadColor : Color.white;
    }

    void HandleStage(GlowStage stage)
    {
        UpdateLabels();
        if (stage > lastStage) ShowBanner("Aşama: " + StageNames[(int)stage] + "!");
        lastStage = stage;
    }

    void HandleRoundStarted()
    {
        goodCount = badCount = 0;
        sumGlow = sumConf = sumSkin = 0f;
        confirmed = false;
        summaryVisible = false;
        summaryRoot.gameObject.SetActive(false);
        RefreshCounters();
    }

    void HandleItem(ItemData item)
    {
        if (item == null) return;
        if (item.isGood) goodCount++; else badCount++;
        sumGlow += item.glowDelta;
        sumConf += item.confidenceDelta;
        if (IsSkinItem(item))
            sumSkin += item.isGood ? skinGoodDelta : -skinBadDelta;
        RefreshCounters();

        string t = Signed(item.glowDelta) + " Glow";
        if (!Mathf.Approximately(item.confidenceDelta, 0f))
            t += "   " + Signed(item.confidenceDelta) + " Özgüven";
        StartCoroutine(Popup(t, item.isGood ? GoodColor : BadColor));
    }

    void HandleTimeUp(RoundResult r)
    {
        // eşyaları temizle, spawner'ı durdur
        FallingItem.ClearAll();
        var sp = FindAnyObjectByType<ItemSpawner>();
        if (sp != null)
        {
            sp.StopAllCoroutines();
            sp.CancelInvoke();
            sp.enabled = false;
        }
        StartCoroutine(EndSequence(r));
    }

    // ---------- gösterim ----------

    void UpdateLabels()
    {
        glowLabel.text = "Glow  %" + Mathf.RoundToInt(gm.Glow01 * 100f) + "   ·   " + StageNames[(int)gm.CurrentStage];
        confLabel.text = "Özgüven  %" + Mathf.RoundToInt(gm.Confidence01 * 100f);
    }

    void RefreshCounters()
    {
        goodText.text = "İyi: " + goodCount;
        badText.text = "Kötü: " + badCount;
    }

    static string Signed(float v) { return v.ToString("+0.#;-0.#;0"); }

    IEnumerator Popup(string text, Color color)
    {
        var t = MakeText("Popup", root, 40, FontStyle.Bold, TextAnchor.MiddleCenter, color, true);
        Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
              new Vector2(Random.Range(-120f, 120f), -250f), new Vector2(800f, 60f));
        t.text = text;

        float time = 0f, dur = 0.9f;
        Vector2 start = t.rectTransform.anchoredPosition;
        while (time < dur)
        {
            time += Time.unscaledDeltaTime;
            float k = time / dur;
            t.rectTransform.anchoredPosition = start + new Vector2(0f, -60f * k);
            var c = t.color; c.a = 1f - k * k; t.color = c;
            yield return null;
        }
        Destroy(t.gameObject);
    }

    void ShowBanner(string text, float seconds = 1.4f)
    {
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine(text, seconds));
    }

    IEnumerator BannerRoutine(string text, float seconds)
    {
        bannerText.text = text;
        bannerText.gameObject.SetActive(true);
        float time = 0f;
        while (time < seconds)
        {
            time += Time.unscaledDeltaTime;
            var c = bannerText.color; c.a = time < seconds * 0.7f ? 1f : 1f - (time - seconds * 0.7f) / (seconds * 0.3f);
            bannerText.color = c;
            yield return null;
        }
        bannerText.gameObject.SetActive(false);
    }

    IEnumerator EndSequence(RoundResult r)
    {
        ShowBanner("Süre doldu!", 1.3f);
        yield return new WaitForSecondsRealtime(1.4f);
        ShowSummary(r);
    }

    void ShowSummary(RoundResult r)
    {
        summaryTitle.text = "Gün bitti!";

        float skinBefore = SkinProgress.Value;
        float skinAfter = Mathf.Clamp01(skinBefore + sumSkin);
        SkinProgress.Value = skinAfter;
        skinGain = skinAfter - skinBefore;

        summaryBody.text =
            "Glow:  " + Signed(Mathf.Round(sumGlow)) + "   (şimdi %" + Mathf.RoundToInt(r.glow01 * 100f) + ")\n" +
            "Özgüven:  " + Signed(Mathf.Round(sumConf)) + "   (şimdi %" + Mathf.RoundToInt(r.confidence01 * 100f) + ")\n" +
            "Cilt:  " + SkinProgress.Label(skinAfter) + "   (" + Signed(Mathf.Round(skinGain * 100f)) + "%)\n\n" +
            "Yakalanan iyi eşya:  " + r.goodCollected + "\n" +
            "Çarptığın kötü eşya:  " + r.badHit + "\n\n" +
            "Aşama:  " + StageNames[(int)r.stage];
        summaryQuote.text = "Elif: \"" + PickQuote(r) + "\"";

        summaryRoot.gameObject.SetActive(true);
        summaryVisible = true;
        confirmed = false;
    }

    string PickQuote(RoundResult r)
    {
        if (skinGain >= 0.08f) return "Cildim bugün daha sakin görünüyor. Galiba işe yarıyor!";
        if (skinGain <= -0.08f) return "Cildim bugün hiç iyi değil... Şekere dayanamadım.";
        if (r.badHit == 0 && r.goodCollected > 0) return "Bugün hiç dikkatim dağılmadı. Böyle devam!";
        if (r.badHit > r.goodCollected) return "Bugün zordu... Ama yarın yeni bir gün.";
        if (sumConf >= 3f) return "Aynada kendime baktım. Bu sefer kaçmadım.";
        if (r.goodCollected >= 8) return "Küçük adımlar... ama her biri benden.";
        return "Fena değildi. Yarın biraz daha iyi olacak.";
    }

    // ---------- buton ----------

    void CheckNextButton()
    {
        bool pressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        if (!pressed && PressedThisFrame(out Vector2 pos))
            pressed = RectTransformUtility.RectangleContainsScreenPoint(nextButton, pos, null);

        if (!pressed) return;
        confirmed = true;
        gm.ConfirmRoundEnd();   // DayRoundSetup'ın mevcut tur sonu işlemleri burada çalışır
    }

    static bool PressedThisFrame(out Vector2 pos)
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

    // ---------- arayüzü kur ----------

    void BuildUI()
    {
        var canvasGO = new GameObject("GameHUDCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(900, 1600);
        scaler.matchWidthOrHeight = 0.5f;
        root = canvasGO.transform;

        var top = new Vector2(0.5f, 1f);

        timerText = MakeText("Timer", root, 60, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        Place(timerText.rectTransform, top, top, new Vector2(0f, -20f), new Vector2(400f, 80f));

        BuildBar("Glow", -108f, 46f, new Color(1f, 0.78f, 0.25f), out glowFill, out glowLabel);
        BuildBar("Conf", -164f, 38f, new Color(0.45f, 0.72f, 1f), out confFill, out confLabel);

        goodText = MakeText("Good", root, 36, FontStyle.Bold, TextAnchor.MiddleLeft, GoodColor, true);
        Place(goodText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(45f, -212f), new Vector2(350f, 50f));

        badText = MakeText("Bad", root, 36, FontStyle.Bold, TextAnchor.MiddleRight, BadColor, true);
        Place(badText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-45f, -212f), new Vector2(350f, 50f));
        RefreshCounters();

        // Aşama / süre banner'ı
        bannerText = MakeText("Banner", root, 76, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        Place(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(860f, 160f));
        bannerText.gameObject.SetActive(false);

        BuildSummary();
    }

    void BuildBar(string name, float y, float h, Color color, out RectTransform fill, out Text label)
    {
        var bg = MakeImage(name + "Bar", root, null, new Color(0f, 0f, 0f, 0.5f));
        Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(820f, h));

        var f = MakeImage("Fill", bg.transform, null, color);
        fill = f.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;

        label = MakeText("Label", bg.transform, h > 40f ? 30 : 26, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        Stretch(label.rectTransform, 0f, 0f, 1f, 1f);
    }

    void BuildSummary()
    {
        var dim = MakeImage("Summary", root, null, new Color(0f, 0f, 0f, 0.6f));
        Stretch(dim.rectTransform, 0f, 0f, 1f, 1f);
        summaryRoot = dim.rectTransform;
        var mid = new Vector2(0.5f, 0.5f);

        var border = MakeImage("Border", dim.transform, null, Dark);
        Place(border.rectTransform, mid, mid, Vector2.zero, new Vector2(820f, 1000f));
        var panel = MakeImage("Panel", border.transform, null, new Color(0.98f, 0.95f, 0.90f));
        Stretch(panel.rectTransform, 0f, 0f, 1f, 1f);
        panel.rectTransform.offsetMin = new Vector2(10f, 10f);
        panel.rectTransform.offsetMax = new Vector2(-10f, -10f);

        summaryTitle = MakeText("Title", panel.transform, 62, FontStyle.Bold, TextAnchor.MiddleCenter, Dark, false);
        Stretch(summaryTitle.rectTransform, 0.05f, 0.86f, 0.95f, 0.97f);

        summaryBody = MakeText("Body", panel.transform, 38, FontStyle.Normal, TextAnchor.UpperLeft, Dark, false);
        Stretch(summaryBody.rectTransform, 0.08f, 0.38f, 0.92f, 0.84f);

        summaryQuote = MakeText("Quote", panel.transform, 34, FontStyle.Italic, TextAnchor.MiddleLeft, new Color(0.55f, 0.28f, 0.28f), false);
        Stretch(summaryQuote.rectTransform, 0.08f, 0.20f, 0.92f, 0.37f);

        float btnW = 520f;
        float btnH = buttonSprite != null ? btnW * buttonSprite.rect.height / buttonSprite.rect.width : 140f;
        var btn = MakeImage("NextButton", panel.transform, buttonSprite, new Color(0.88f, 0.42f, 0.38f));
        nextButton = btn.rectTransform;
        Place(nextButton, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(btnW, btnH));
        var label = MakeText("Label", btn.transform, 52, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        Stretch(label.rectTransform, 0.05f, 0.1f, 0.95f, 0.95f);
        label.text = nextDayButtonText;

        dim.gameObject.SetActive(false);
    }

    // ---------- UI yardımcıları ----------

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Image MakeImage(string name, Transform parent, Sprite sprite, Color fallback)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = sprite != null ? Color.white : fallback;
        img.raycastTarget = false;
        return img;
    }

    Text MakeText(string name, Transform parent, int size, FontStyle style, TextAnchor anchor, Color color, bool outline)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font; t.fontSize = size; t.fontStyle = style;
        t.alignment = anchor; t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (outline)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = new Color(0.20f, 0.10f, 0.10f, 1f);
            o.effectDistance = new Vector2(2f, -2f);
        }
        return t;
    }
    static bool IsSkinItem(ItemData item)
    {
        switch (item.category)
        {
            case ItemCategory.Water:
            case ItemCategory.Skincare:
            case ItemCategory.Sunscreen:
            case ItemCategory.Candy:
            case ItemCategory.Smoke:
            case ItemCategory.Hands:
                return true;
            default:
                return false;
        }
    }
}
