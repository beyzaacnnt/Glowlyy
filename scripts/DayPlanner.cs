using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[System.Serializable]
public class DayTask
{
    public string title = "Görev";
    public string effectLabel = "+Glow";
    public Sprite icon;                 // task_skin, task_sport, ...
    public ItemCategory category;       // bu görev seçilince daha sık düşen eşya türü
    public float glowBonus = 5f;        // 0-100 ölçeğinde, "Günü Başlat"a basınca eklenir
    public float confidenceBonus = 0f;
    public int unlockDay = 1;           // bu günden önce kilitli görünür
}

/// <summary>
/// Gün başı görev seçme ekranı. Kurulum: yeni sahne "DayPlanner", arka plan olarak oda görseli,
/// boş bir GameObject'e bu script. UI kodla oluşur.
/// </summary>
public class DayPlanner : MonoBehaviour
{
    [Header("Görseller")]
    [SerializeField] UIKit kit;
    [SerializeField] Sprite elifPortrait;

    [Header("Akış")]
    [SerializeField] string gameSceneName = "Game";
    [SerializeField] string backSceneName = "";      // boşsa "Geri" butonu gizlenir
    [SerializeField] string speakerName = "Elif";
    [SerializeField] bool resetProgressOnStart = false;   // sahneyi tek başına test ederken açın

    [Header("Elif'in gün başı sözü (bölüme göre: gün 1-4, 5-8, 9-12, 13-14)")]
    [SerializeField, TextArea(2, 3)] string[] chapterLines =
    {
        "Mezuniyete {weeks} hafta kaldı. Fotoğraf çektirmek istemiyorum ama belki bir şeyleri değiştirebilirim.",
        "Rutin oturmaya başladı. {weeks} hafta kaldı, devam etmeliyim.",
        "Aynadaki kişiyi sevmeye başlıyorum. {weeks} hafta, az kaldı!",
        "Son {weeks} hafta! Fotoğraf günü için hazırım."
    };

    [Header("Görevler")]
    [SerializeField] DayTask[] tasks =
    {
        new DayTask { title = "Cilt Bakımı", effectLabel = "+Glow",     glowBonus = 6f, confidenceBonus = 0f },
        new DayTask { title = "Spor",        effectLabel = "+Özgüven",  glowBonus = 0f, confidenceBonus = 6f },
        new DayTask { title = "Uyku",        effectLabel = "+Glow",     glowBonus = 5f, confidenceBonus = 1f },
        new DayTask { title = "Sosyal",      effectLabel = "+Özgüven",  glowBonus = 1f, confidenceBonus = 5f },
        new DayTask { title = "Alışveriş",   effectLabel = "+Glow",     glowBonus = 5f, confidenceBonus = 1f, unlockDay = 4 },
        new DayTask { title = "Fotoğraf",    effectLabel = "+Özgüven",  glowBonus = 2f, confidenceBonus = 8f, unlockDay = 8 }
    };

    class CardView
    {
        public RectTransform rt;
        public Image image;
        public int taskIndex;
        public bool locked;
    }

    GameObject canvasGO;
    readonly List<CardView> cards = new List<CardView>();
    RectTransform startRT, backRT;
    Image startImage;
    Text hintText;
    int selected = -1;

    void Start()
    {
        if (resetProgressOnStart) GameProgress.Reset(); else GameProgress.EnsureLoaded();
        BuildUI();
    }

    void OnDestroy() { if (canvasGO != null) Destroy(canvasGO); }

    // ---------- Kart seçimi ----------

    /// <summary>Her gün 3 kart: açık görevlerden gün numarasına göre sabit bir karışım; yaklaşan kilitli görev varsa sonuncu kart o olur.</summary>
    List<int> PickCards(int day)
    {
        var unlocked = new List<int>();
        int nextLocked = -1, bestUnlock = int.MaxValue;
        for (int i = 0; i < tasks.Length; i++)
        {
            if (tasks[i].unlockDay <= day) unlocked.Add(i);
            else if (tasks[i].unlockDay < bestUnlock) { bestUnlock = tasks[i].unlockDay; nextLocked = i; }
        }

        var rng = new System.Random(day * 7919);
        for (int i = unlocked.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            int tmp = unlocked[i]; unlocked[i] = unlocked[j]; unlocked[j] = tmp;
        }

        var result = new List<int>();
        int take = nextLocked >= 0 ? 2 : 3;
        for (int i = 0; i < take && i < unlocked.Count; i++) result.Add(unlocked[i]);
        if (nextLocked >= 0) result.Add(nextLocked);
        return result;
    }

    // ---------- UI ----------

    Sprite K(System.Func<UIKit, Sprite> pick) { return kit != null ? pick(kit) : null; }

    void BuildUI()
    {
        canvasGO = UIBuild.MakeCanvas("DayPlannerCanvas");
        Transform root = canvasGO.transform;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        int day = GameProgress.Day;

        // --- Gün rozeti ---
        var badge = UIBuild.MakeImage("Badge", root, K(k => k.badgeDay), new Color(0.98f, 0.95f, 0.90f));
        UIBuild.PlaceTL(badge.rectTransform, 30, 30, 230, UIBuild.H(K(k => k.badgeDay), 230, 105));
        var badgeText = UIBuild.MakeText("Text", badge.transform, font, 36, FontStyle.Bold, TextAnchor.MiddleCenter, UIBuild.Brown, false);
        UIBuild.Stretch(badgeText.rectTransform, 0.05f, 0.1f, 0.95f, 0.9f);
        badgeText.text = "Gün " + day + " / " + GameProgress.TotalDays;

        // --- Ölçerler ---
        MakeBar(root, font, "Glow", K(k => k.iconGlow), K(k => k.barTrack), K(k => k.barFillGlow),
            150f, GameProgress.Glow01, new Color(0.93f, 0.45f, 0.62f));
        MakeBar(root, font, "Özgüven", K(k => k.iconConfidence), K(k => k.barTrack), K(k => k.barFillConfidence),
            270f, GameProgress.Confidence01, new Color(0.35f, 0.55f, 0.90f));

        // --- Başlık ---
        var title = UIBuild.MakeText("Title", root, font, 54, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        UIBuild.PlaceTL(title.rectTransform, 0, 395, 900, 80);
        title.text = "Bugün için 1 görev seç";

        // --- Kartlar ---
        var pick = PickCards(day);
        float cw = 235f;
        float ch = UIBuild.H(K(k => k.cardNormal), cw, 292f);
        float[] centers = { 170f, 450f, 730f };
        for (int n = 0; n < pick.Count && n < 3; n++)
        {
            var task = tasks[pick[n]];
            bool locked = task.unlockDay > day;

            var img = UIBuild.MakeImage("Card", root, locked ? K(k => k.cardLocked) : K(k => k.cardNormal),
                locked ? new Color(0.70f, 0.68f, 0.75f) : new Color(0.98f, 0.95f, 0.90f));
            UIBuild.PlaceTL(img.rectTransform, centers[n] - cw / 2f, 480, cw, ch);

            var icon = UIBuild.MakeImage("Icon", img.transform, task.icon, new Color(0.9f, 0.6f, 0.7f));
            UIBuild.Place(icon.rectTransform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cw * 0.60f, cw * 0.60f));
            if (locked) icon.color = new Color(0.62f, 0.62f, 0.66f, 1f);

            var t1 = UIBuild.MakeText("Title", img.transform, font, 30, FontStyle.Bold, TextAnchor.MiddleCenter,
                locked ? new Color(0.45f, 0.45f, 0.50f) : UIBuild.Brown, false);
            UIBuild.Stretch(t1.rectTransform, 0.08f, 0.25f, 0.92f, 0.41f);
            t1.text = task.title;

            var t2 = UIBuild.MakeText("Effect", img.transform, font, 26, FontStyle.Bold, TextAnchor.MiddleCenter,
                locked ? new Color(0.50f, 0.50f, 0.55f) : new Color(0.78f, 0.30f, 0.28f), false);
            UIBuild.Stretch(t2.rectTransform, 0.08f, 0.12f, 0.92f, 0.26f);
            t2.text = locked ? "Gün " + task.unlockDay : task.effectLabel;

            cards.Add(new CardView { rt = img.rectTransform, image = img, taskIndex = pick[n], locked = locked });
        }

        // --- Günü Başlat ---
        float sw = 430f;
        startImage = UIBuild.MakeImage("StartButton", root, K(k => k.btnPrimary), new Color(0.88f, 0.42f, 0.38f));
        startRT = startImage.rectTransform;
        float sh = UIBuild.H(K(k => k.btnPrimary), sw, 130f);
        UIBuild.PlaceTL(startRT, 450f - sw / 2f, 480 + ch + 40, sw, sh);
        var st = UIBuild.MakeText("Label", startImage.transform, font, 54, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        UIBuild.Stretch(st.rectTransform, 0.05f, 0.12f, 0.95f, 0.95f);
        st.text = "Günü Başlat";

        hintText = UIBuild.MakeText("Hint", root, font, 28, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.85f), true);
        UIBuild.PlaceTL(hintText.rectTransform, 0, 480 + ch + 40 + sh + 4, 900, 40);
        hintText.text = "Önce bir görev seç";

        // --- Geri ---
        if (!string.IsNullOrEmpty(backSceneName))
        {
            float bw = 330f;
            var back = UIBuild.MakeImage("BackButton", root, K(k => k.btnSecondary), new Color(0.95f, 0.92f, 0.86f));
            backRT = back.rectTransform;
            float bh = UIBuild.H(K(k => k.btnSecondary), bw, 100f);
            UIBuild.PlaceTL(backRT, 450f - bw / 2f, 480 + ch + 40 + sh + 50, bw, bh);
            var bt = UIBuild.MakeText("Label", back.transform, font, 46, FontStyle.Bold, TextAnchor.MiddleCenter, UIBuild.Brown, false);
            UIBuild.Stretch(bt.rectTransform, 0.05f, 0.12f, 0.95f, 0.95f);
            bt.text = "Geri";
        }

        BuildDialog(root, font);
        RefreshSelection();
    }

    void MakeBar(Transform root, Font font, string label, Sprite icon, Sprite track, Sprite fill, float y, float value01, Color fallbackFill)
    {
        var ic = UIBuild.MakeImage("Icon", root, icon, fallbackFill);
        UIBuild.PlaceTL(ic.rectTransform, 30, y - 4, 90, UIBuild.H(icon, 90, 90));

        var lbl = UIBuild.MakeText("Label", root, font, 28, FontStyle.Bold, TextAnchor.LowerLeft, Color.white, true);
        UIBuild.PlaceTL(lbl.rectTransform, 135, y - 6, 300, 38);
        lbl.text = label;

        float tw = 440f;
        float th = UIBuild.H(track, tw, 48f);
        var tr = UIBuild.MakeImage("Track", root, track, new Color(0.95f, 0.90f, 0.80f));
        UIBuild.PlaceTL(tr.rectTransform, 135, y + 34, tw, th);

        var fl = UIBuild.MakeImage("Fill", tr.transform, fill, fallbackFill);
        UIBuild.Stretch(fl.rectTransform, 0.012f, 0.12f, 0.988f, 0.88f);
        value01 = Mathf.Clamp01(value01);
        if (fill != null)
        {
            fl.type = Image.Type.Filled;
            fl.fillMethod = Image.FillMethod.Horizontal;
            fl.fillOrigin = 0;
            fl.fillAmount = value01;
        }
        else
        {
            fl.rectTransform.anchorMax = new Vector2(0.012f + 0.976f * value01, 0.88f);
        }
    }

    void BuildDialog(Transform root, Font font)
    {
        var panelSprite = K(k => k.panelDialog);
        float pw = 784f;
        float ph = UIBuild.H(panelSprite, pw, 324f);
        var panel = UIBuild.MakeImage("Dialog", root, panelSprite, new Color(0.98f, 0.95f, 0.90f));
        UIBuild.Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(pw, ph));

        bool hasPortrait = elifPortrait != null;
        if (hasPortrait)
        {
            var frameSprite = K(k => k.portraitFrame);
            float fw = 175f;
            float fh = UIBuild.H(frameSprite, fw, fw);
            var rootGO = new GameObject("Portrait", typeof(RectTransform));
            rootGO.transform.SetParent(panel.transform, false);
            var prt = (RectTransform)rootGO.transform;
            UIBuild.Place(prt, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(80f, 25f), new Vector2(fw, fh));

            var mask = UIBuild.MakeImage("Mask", prt, null, Color.white);
            mask.sprite = UIBuild.MakeCircleSprite();
            UIBuild.Place(mask.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(fw * 0.84f, fh * 0.84f));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var face = UIBuild.MakeImage("Face", mask.transform, elifPortrait, Color.white);
            face.preserveAspect = true;
            UIBuild.Stretch(face.rectTransform, 0f, 0f, 1f, 1f);

            var frame = UIBuild.MakeImage("Frame", prt, frameSprite, new Color(0.85f, 0.75f, 0.40f, 0.9f));
            UIBuild.Stretch(frame.rectTransform, 0f, 0f, 1f, 1f);
        }

        var tagSprite = K(k => k.nametag);
        float tw = 250f;
        var tag = UIBuild.MakeImage("Nametag", panel.transform, tagSprite, new Color(0.85f, 0.40f, 0.35f));
        UIBuild.Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(330f, 8f), new Vector2(tw, UIBuild.H(tagSprite, tw, 86f)));
        var nameText = UIBuild.MakeText("Name", tag.transform, font, 34, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, true);
        UIBuild.Stretch(nameText.rectTransform, 0.08f, 0.1f, 0.92f, 0.9f);
        nameText.text = speakerName;

        var body = UIBuild.MakeText("Body", panel.transform, font, 32, FontStyle.Bold, TextAnchor.UpperLeft, UIBuild.Brown, false);
        UIBuild.Stretch(body.rectTransform, hasPortrait ? 0.27f : 0.07f, 0.12f, 0.95f, 0.72f);
        string line = (chapterLines != null && chapterLines.Length > 0)
            ? chapterLines[Mathf.Min(GameProgress.Chapter, chapterLines.Length - 1)] : "";
        body.text = line.Replace("{weeks}", GameProgress.WeeksLeft.ToString());
    }

    // ---------- Seçim ve giriş ----------

    void RefreshSelection()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            if (c.locked) continue;
            var s = (i == selected) ? K(k => k.cardSelected) : K(k => k.cardNormal);
            if (s != null) c.image.sprite = s;
            else c.image.color = (i == selected) ? new Color(1f, 0.95f, 0.75f) : new Color(0.98f, 0.95f, 0.90f);
        }
        startImage.color = new Color(startImage.color.r, startImage.color.g, startImage.color.b, selected >= 0 ? 1f : 0.5f);
        hintText.gameObject.SetActive(selected < 0);
    }

    void StartDay()
    {
        var task = tasks[cards[selected].taskIndex];
        GameProgress.Glow01 = Mathf.Clamp01(GameProgress.Glow01 + task.glowBonus / 100f);
        GameProgress.Confidence01 = Mathf.Clamp01(GameProgress.Confidence01 + task.confidenceBonus / 100f);
        GameProgress.HasTask = true;
        GameProgress.TaskCategory = (int)task.category;
        GameProgress.TaskTitle = task.title;
        GameProgress.Save();
        SceneManager.LoadScene(gameSceneName);
    }

    void Update()
    {
        if (!PressedThisFrame(out Vector2 pos)) return;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].locked) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint(cards[i].rt, pos, null))
            {
                selected = i;
                RefreshSelection();
                return;
            }
        }

        if (RectTransformUtility.RectangleContainsScreenPoint(startRT, pos, null))
        {
            if (selected >= 0) StartDay();
            return;
        }

        if (backRT != null && RectTransformUtility.RectangleContainsScreenPoint(backRT, pos, null))
            SceneManager.LoadScene(backSceneName);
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
}
