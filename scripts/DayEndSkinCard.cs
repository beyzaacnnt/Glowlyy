using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// Gün (tur) bitince ekranda Elif'i gösterir ve cildindeki / saçındaki / vücudundaki değişimi oynatır.
/// Dokununca kapanır; ardından GameHUD'ın gün özeti görünür.
///
/// CİLT: Sivilce patch'leri tek tek kapanır. Cilt clearAt'e yaklaşınca "Clean Face Overlay"
/// (patch'lerle AYNI tuvalde, sadece yüz bölgesi dolu, kenarları yumuşatılmış, gerisi saydam tek PNG)
/// yumuşakça belirir ve patch birleşim yerlerindeki yama görüntüsünü örter.
///
/// Katman sırası (alttan üste): Elif, Vücut, Patch'ler, Temiz Yüz, Gözlüksüz, Saç.
///
/// Kurulum: Game sahnesinde boş bir obje aç, bu scripti ekle, Inspector'daki görselleri ata.
/// </summary>
public class DayEndSkinCard : MonoBehaviour
{
    [Header("Görseller")]
    [Tooltip("elif_original_full (sivilceli tam görsel). Boşsa sahnedeki 'player' sprite'ı kullanılır.")]
    [SerializeField] Sprite elifSprite;
    [Tooltip("skin_patch_1 ... skin_patch_5 sırasıyla")]
    [SerializeField] Sprite[] patchSprites;
    [SerializeField, Range(0.5f, 1f)] float clearAt = 0.9f;

    [Header("Temiz yüz (yama görüntüsünü örter)")]
    [Tooltip("Patch'lerle aynı boyutta tuval; sadece temiz yüz dolu, kenarlar feather'lı, geri kalanı SAYDAM PNG. Boşsa özellik kapalı.")]
    [SerializeField] Sprite cleanFaceOverlay;
    [Tooltip("Temiz yüz, cilt (clearAt - bu değer) ile clearAt arasında belirir.")]
    [SerializeField, Range(0.01f, 0.3f)] float cleanFadeRange = 0.08f;

    [Header("Saç (LookVisual'daki Stages ile aynı sıra)")]
    [Tooltip("Element 0: BOŞ bırak (Elif'in kendi saçı görünür). Element 1: Elif_Hair_Groomed. Dizi boşsa saç katmanı eklenmez.")]
    [SerializeField] Sprite[] hairStages;
    [SerializeField] float hairChangeSpeed = 0.3f;
    [SerializeField] float hairFadeSeconds = 0.8f;
    [SerializeField] Vector2 hairOffset = Vector2.zero;
    [SerializeField] Vector2 hairScale = Vector2.one;

    [Header("Gözlük")]
    [Tooltip("elif_glasses_off_overlay. Boşsa Resources/elif_glasses_off_overlay yüklenir.")]
    [SerializeField] Sprite glassesOffOverlay;
    [SerializeField] float glassesFadeSeconds = 1.2f;
    [SerializeField] Vector2 glassesOffset = Vector2.zero;
    [SerializeField] Vector2 glassesScale = Vector2.one;

    [Header("Vücut (LookVisual'daki Fitness Stages ile aynı sıra)")]
    [Tooltip("Element 0: Elif_CardBody_Start, 1: Mid, 2: Fit. Dizi boşsa vücut katmanı eklenmez.")]
    [SerializeField] Sprite[] bodyStages;
    [SerializeField] float bodyChangeSpeed = 0.3f;
    [SerializeField] float bodyFadeSeconds = 0.8f;
    [SerializeField] Vector2 bodyOffset = Vector2.zero;
    [SerializeField] Vector2 bodyScale = Vector2.one;

    [Header("Zamanlama / boyut")]
    [SerializeField] float showDelay = 1.2f;
    [SerializeField] float startAnimDelay = 0.7f;
    [SerializeField] float changeSpeed = 0.08f;
    [SerializeField] float elifHeight = 900f;

    const string ShownKey = "skin_shown";

    float before;
    float shown, target;
    float delay, openedAt;
    bool open;
    GameObject canvasGO;
    Image[] patchImgs;
    Image cleanImg;
    Text skinText, hintText;

    // saç
    float hairBefore, hairShown, hairTarget;
    int hairStage = -1;
    float hairFadeT = 1f;
    bool hairFadeIn;
    Image hairImg, hairFade;

    // vücut
    float bodyBefore, bodyShown, bodyTarget;
    int bodyStage = -1;
    float bodyFadeT = 1f;
    Image bodyImg, bodyFade;

    // gözlük
    Image glassesImg;
    float glassesFadeT = 1f;

    static readonly Color White = new Color(1f, 1f, 1f, 1f);

    public static bool IsShowing { get; private set; }

    void Start()
    {
        before = ReadShown();
        hairBefore = ReadHairShown();
        bodyBefore = ReadBodyShown();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRoundStarted += HandleRoundStarted;
            GameManager.Instance.OnTimeUp += HandleTimeUp;
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRoundStarted -= HandleRoundStarted;
            GameManager.Instance.OnTimeUp -= HandleTimeUp;
        }
        if (open) { SaveShown(SkinProgress.Value); SaveHairShown(); SaveBodyShown(); }
        IsShowing = false;
    }

    static float ReadShown() { return PlayerPrefs.GetFloat(ShownKey, SkinProgress.Value); }

    static float ReadHairShown()
    {
        return PlayerPrefs.GetFloat(LookProgress.ShownKey(LookTrack.Hair), LookProgress.Get(LookTrack.Hair));
    }

    static float ReadBodyShown()
    {
        return PlayerPrefs.GetFloat(LookProgress.ShownKey(LookTrack.Fitness), LookProgress.Get(LookTrack.Fitness));
    }

    static void SaveShown(float v)
    {
        PlayerPrefs.SetFloat(ShownKey, v);
        PlayerPrefs.Save();
    }

    static void SaveHairShown()
    {
        PlayerPrefs.SetFloat(LookProgress.ShownKey(LookTrack.Hair), LookProgress.Get(LookTrack.Hair));
        PlayerPrefs.Save();
    }

    static void SaveBodyShown()
    {
        PlayerPrefs.SetFloat(LookProgress.ShownKey(LookTrack.Fitness), LookProgress.Get(LookTrack.Fitness));
        PlayerPrefs.Save();
    }

    void HandleRoundStarted()
    {
        before = ReadShown();
        hairBefore = ReadHairShown();
        bodyBefore = ReadBodyShown();
    }

    void HandleTimeUp(RoundResult r)
    {
        if (open) return;
        StartCoroutine(ShowRoutine());
    }

    IEnumerator ShowRoutine()
    {
        yield return new WaitForSecondsRealtime(showDelay);
        BuildUI();
        open = true;
        IsShowing = true;
        openedAt = Time.unscaledTime;
        shown = before;
        hairShown = hairBefore;
        bodyShown = bodyBefore;
        delay = startAnimDelay;
        Apply(shown);
        ApplyHair(false);
        ApplyBody(false);
        RefreshText();
    }

    void Update()
    {
        if (!open) return;

        target = SkinProgress.Value;
        hairTarget = LookProgress.Get(LookTrack.Hair);
        bodyTarget = LookProgress.Get(LookTrack.Fitness);
        bool skinAnim = !Mathf.Approximately(shown, target);
        bool hairAnim = hairImg != null && !Mathf.Approximately(hairShown, hairTarget);
        bool bodyAnim = bodyImg != null && !Mathf.Approximately(bodyShown, bodyTarget);
        bool glassesAnim = glassesImg != null && glassesFadeT < 1f;
        bool animating = skinAnim || hairAnim || bodyAnim || glassesAnim;

        if (animating)
        {
            if (delay > 0f) delay -= Time.unscaledDeltaTime;
            else
            {
                if (skinAnim)
                {
                    shown = Mathf.MoveTowards(shown, target, changeSpeed * Time.unscaledDeltaTime);
                    Apply(shown);
                    RefreshText();
                }
                if (hairAnim)
                {
                    hairShown = Mathf.MoveTowards(hairShown, hairTarget, hairChangeSpeed * Time.unscaledDeltaTime);
                    ApplyHair(true);
                }
                if (bodyAnim)
                {
                    bodyShown = Mathf.MoveTowards(bodyShown, bodyTarget, bodyChangeSpeed * Time.unscaledDeltaTime);
                    ApplyBody(true);
                }
                // Gözlük en son, cilt/saç/vücut bittikten sonra kalkar
                if (glassesAnim && !skinAnim && !hairAnim && !bodyAnim)
                {
                    glassesFadeT = Mathf.Min(1f, glassesFadeT + Time.unscaledDeltaTime / Mathf.Max(0.01f, glassesFadeSeconds));
                    SetAlpha(glassesImg, glassesFadeT);
                }
            }
        }

        UpdateHairFade();
        UpdateBodyFade();

        hintText.gameObject.SetActive(!animating && delay <= 0f);

        if (Time.unscaledTime - openedAt < 0.5f) return;
        if (!PressedThisFrame()) return;

        if (animating)
        {
            shown = target; Apply(shown); RefreshText();
            hairShown = hairTarget; ApplyHair(false);
            bodyShown = bodyTarget; ApplyBody(false);
            if (glassesImg != null) { glassesFadeT = 1f; SetAlpha(glassesImg, 1f); }
            delay = 0f;
        }
        else Close();
    }

    void Close()
    {
        SaveShown(SkinProgress.Value);
        SaveHairShown();
        SaveBodyShown();
        before = SkinProgress.Value;
        hairBefore = LookProgress.Get(LookTrack.Hair);
        bodyBefore = LookProgress.Get(LookTrack.Fitness);
        open = false;
        IsShowing = false;
        if (canvasGO != null) Destroy(canvasGO);

        if (OutfitManager.ShoppingReady) OutfitSelectionPanel.OpenShopping();
    }

    // ---------- Görünüm ----------

    void Apply(float skin)
    {
        if (patchImgs != null)
        {
            int n = patchImgs.Length;
            for (int i = 0; i < n; i++)
            {
                if (patchImgs[i] == null) continue;
                var c = patchImgs[i].color;
                c.a = SkinPatchMath.PatchAlpha(skin, i, n, clearAt);
                patchImgs[i].color = c;
            }
        }

        // Cilt tamamen düzelirken temiz yüz belirir, patch birleşim yerlerini örter
        if (cleanImg != null)
            SetAlpha(cleanImg, Mathf.InverseLerp(clearAt - cleanFadeRange, clearAt, skin));
    }

    void ApplyHair(bool animate)
    {
        if (hairImg == null || hairStages == null || hairStages.Length == 0) return;
        int s = LookProgress.Stage(hairShown, hairStages.Length);
        if (s == hairStage) return;

        Sprite oldSprite = hairStage >= 0 ? hairStages[hairStage] : null;
        Sprite newSprite = hairStages[s];

        if (animate && oldSprite != null && hairFade != null)
        {
            hairFade.sprite = oldSprite;
            hairFade.enabled = true;
            SetAlpha(hairFade, 1f);
            SetAlpha(hairImg, 1f);
            hairFadeIn = false;
            hairFadeT = 0f;
        }
        else if (animate && oldSprite == null && newSprite != null)
        {
            SetAlpha(hairImg, 0f);
            hairFadeIn = true;
            hairFadeT = 0f;
        }
        else
        {
            SetAlpha(hairImg, 1f);
            if (hairFade != null) hairFade.enabled = false;
            hairFadeT = 1f;
        }

        hairStage = s;
        hairImg.sprite = newSprite;
        hairImg.enabled = newSprite != null;
    }

    void UpdateHairFade()
    {
        if (hairImg == null || hairFadeT >= 1f) return;
        hairFadeT = Mathf.Min(1f, hairFadeT + Time.unscaledDeltaTime / Mathf.Max(0.01f, hairFadeSeconds));
        if (hairFadeIn) SetAlpha(hairImg, hairFadeT);
        else if (hairFade != null)
        {
            SetAlpha(hairFade, 1f - hairFadeT);
            if (hairFadeT >= 1f) hairFade.enabled = false;
        }
    }

    void ApplyBody(bool animate)
    {
        var stages = CardBodyStages();
        if (bodyImg == null || stages == null || stages.Length == 0) return;
        int s = LookProgress.Stage(bodyShown, stages.Length);
        if (s == bodyStage) return;

        Sprite oldSprite = bodyStage >= 0 ? stages[bodyStage] : null;
        Sprite newSprite = stages[s];

        bodyImg.sprite = newSprite;
        bodyImg.enabled = newSprite != null;
        SetAlpha(bodyImg, 1f);

        if (animate && oldSprite != null && bodyFade != null)
        {
            bodyFade.sprite = oldSprite;
            bodyFade.enabled = true;
            SetAlpha(bodyFade, 1f);
            bodyFadeT = 0f;
        }
        else
        {
            if (bodyFade != null) bodyFade.enabled = false;
            bodyFadeT = 1f;
        }

        bodyStage = s;
    }

    void UpdateBodyFade()
    {
        if (bodyImg == null || bodyFade == null || bodyFadeT >= 1f) return;
        bodyFadeT = Mathf.Min(1f, bodyFadeT + Time.unscaledDeltaTime / Mathf.Max(0.01f, bodyFadeSeconds));
        SetAlpha(bodyFade, 1f - bodyFadeT);
        if (bodyFadeT >= 1f) bodyFade.enabled = false;
    }

    Sprite[] CardBodyStages()
    {
        var m = OutfitManager.Instance;
        if (m != null && m.Current != null && m.Current.HasCardStages) return m.Current.cardStages;
        return bodyStages;
    }

    static void SetAlpha(Image img, float a)
    {
        var c = img.color; c.a = Mathf.Clamp01(a); img.color = c;
    }

    void RefreshText()
    {
        if (skinText == null) return;
        int d = Mathf.RoundToInt((shown - before) * 100f);
        string sign = d > 0 ? "+" + d : d.ToString();
        skinText.text = "Cilt: " + SkinProgress.Label(shown) + "  (" + sign + "%)";
    }

    // ---------- UI (kodla oluşturulur) ----------

    void BuildUI()
    {
        canvasGO = new GameObject("DayEndSkinCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(900, 1600);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Transform root = canvasGO.transform;

        var dim = MakeImage("Dim", root, null, new Color(0f, 0f, 0f, 0.7f));
        Stretch(dim.rectTransform, 0f, 0f, 1f, 1f);

        var title = MakeText("Title", root, font, 58, FontStyle.Bold, TextAnchor.MiddleCenter, White);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 100f));
        title.text = "Gün tamamlandı!";

        Sprite baseSprite = elifSprite != null ? elifSprite : FindPlayerSprite();
        RectTransform elifRT = null;
        patchImgs = null; cleanImg = null;
        hairImg = null; hairFade = null; hairStage = -1; hairFadeT = 1f;
        glassesImg = null; glassesFadeT = 1f;
        bodyImg = null; bodyFade = null; bodyStage = -1; bodyFadeT = 1f;

        if (baseSprite != null)
        {
            float w = elifHeight * baseSprite.rect.width / baseSprite.rect.height;
            var elif = MakeImage("Elif", root, baseSprite, White);
            elif.preserveAspect = true;
            elifRT = elif.rectTransform;
            Place(elifRT, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(w, elifHeight));

            // Vücut
            var cardStages = CardBodyStages();
            if (cardStages != null && cardStages.Length > 0)
            {
                bodyImg = MakeImage("Body", elifRT, null, White);
                bodyFade = MakeImage("BodyFade", elifRT, null, White);
                foreach (var img in new[] { bodyImg, bodyFade })
                {
                    Stretch(img.rectTransform, 0f, 0f, 1f, 1f);
                    img.rectTransform.localScale = new Vector3(bodyScale.x, bodyScale.y, 1f);
                    img.rectTransform.anchoredPosition = bodyOffset;
                    img.enabled = false;
                }
            }

            // Cilt patch'leri
            int n = patchSprites != null ? patchSprites.Length : 0;
            patchImgs = new Image[n];
            for (int i = 0; i < n; i++)
            {
                if (patchSprites[i] == null) continue;
                var p = MakeImage("Patch" + (i + 1), elifRT, patchSprites[i], White);
                Stretch(p.rectTransform, 0f, 0f, 1f, 1f);
                patchImgs[i] = p;
            }

            // Temiz yüz: patch'lerin üstünde, gözlük ve saçın altında
            if (cleanFaceOverlay != null)
            {
                cleanImg = MakeImage("CleanFace", elifRT, cleanFaceOverlay, White);
                Stretch(cleanImg.rectTransform, 0f, 0f, 1f, 1f);
                SetAlpha(cleanImg, 0f);
            }

            // Gözlük
            if (glassesOffOverlay == null) glassesOffOverlay = Resources.Load<Sprite>("elif_glasses_off_overlay");
            if (glassesOffOverlay != null && LookTracker.GlassesRemoved)
            {
                glassesImg = MakeImage("GlassesOff", elifRT, glassesOffOverlay, White);
                Stretch(glassesImg.rectTransform, 0f, 0f, 1f, 1f);
                glassesImg.rectTransform.localScale = new Vector3(glassesScale.x, glassesScale.y, 1f);
                glassesImg.rectTransform.anchoredPosition = glassesOffset;
                bool justRemoved = LookTracker.GlassesRemovedThisRound;
                glassesFadeT = justRemoved ? 0f : 1f;
                SetAlpha(glassesImg, glassesFadeT);
            }

            // Saç
            if (hairStages != null && hairStages.Length > 0)
            {
                hairImg = MakeImage("Hair", elifRT, null, White);
                hairFade = MakeImage("HairFade", elifRT, null, White);
                foreach (var img in new[] { hairImg, hairFade })
                {
                    Stretch(img.rectTransform, 0f, 0f, 1f, 1f);
                    img.rectTransform.localScale = new Vector3(hairScale.x, hairScale.y, 1f);
                    img.rectTransform.anchoredPosition = hairOffset;
                    img.enabled = false;
                }
            }
        }

        skinText = MakeText("SkinText", root, font, 50, FontStyle.Bold, TextAnchor.MiddleCenter, White);
        Place(skinText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 230f), new Vector2(860f, 90f));

        hintText = MakeText("Hint", root, font, 34, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.75f));
        Place(hintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(700f, 70f));
        hintText.text = "devam etmek için dokun  ▼";
        hintText.gameObject.SetActive(false);
    }

    Sprite FindPlayerSprite()
    {
        var go = GameObject.Find("player");
        if (go == null) return null;
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr == null) sr = go.GetComponentInChildren<SpriteRenderer>();
        return sr != null ? sr.sprite : null;
    }

    static bool PressedThisFrame()
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
        return false;
    }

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

    static Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Text MakeText(string name, Transform parent, Font font, int size, FontStyle style, TextAnchor anchor, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font; t.fontSize = size; t.fontStyle = style;
        t.alignment = anchor; t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var o = go.AddComponent<Outline>();
        o.effectColor = new Color(0.30f, 0.15f, 0.15f, 1f);
        o.effectDistance = new Vector2(2f, -2f);
        return t;
    }
}