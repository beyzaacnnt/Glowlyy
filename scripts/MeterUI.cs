using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Glow veya Özgüven çubuğunu yumuşakça doldurur. Fill görseline bir Image (Filled/Horizontal) ver.</summary>
public class MeterUI : MonoBehaviour
{
    enum Which { Glow, Confidence }

    [SerializeField] Which meter;
    [SerializeField] Image fill;
    [SerializeField] TMP_Text label;                // opsiyonel: "62%"
    [SerializeField] RectTransform punchTarget;     // opsiyonel: artınca zıplayan ikon
    [SerializeField] float smooth = 8f;

    float target, current;
    Vector3 baseScale = Vector3.one;
    float punch;

    void Awake()
    {
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        if (punchTarget != null) baseScale = punchTarget.localScale;
    }

    void Start()
    {
        var gm = GameManager.Instance;
        gm.OnMetersChanged += Handle;
        target = current = meter == Which.Glow ? gm.Glow01 : gm.Confidence01;
        Apply();
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnMetersChanged -= Handle;
    }

    void Handle(float glow01, float conf01)
    {
        float v = meter == Which.Glow ? glow01 : conf01;
        if (v > target) punch = 1f;
        target = v;
    }

    void Update()
    {
        current = Mathf.Lerp(current, target, 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
        Apply();

        if (punchTarget != null)
        {
            punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 4f);
            punchTarget.localScale = baseScale * (1f + 0.25f * Mathf.Sin(punch * Mathf.PI));
        }
    }

    void Apply()
    {
        fill.fillAmount = current;
        if (label != null) label.text = Mathf.RoundToInt(current * 100f) + "%";
    }
}
