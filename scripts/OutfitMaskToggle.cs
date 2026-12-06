using UnityEngine;

/// <summary>
/// Maske + Head katmanını SADECE tam boy kıyafetlerde kullanır.
/// Varsayılan kıyafette (Elif_Body_*, y=414'ten başlar, gövdenin üstü için taban sprite'a güvenir)
/// maske eski küçük değerlerine döner ve Head katmanı kapanır; böylece vücut kaybolmaz.
///
/// Kurulum: player objesine ekle. BodyMask'i ve Head'i ata.
/// Sahnede şu an ayarlı (uzatılmış) maske değerleri "tam boy" değerleri olarak okunur.
/// Varsayılan (eski) değerleri aşağıdan gir: Position 0,0,0  Scale 1.119, 1.125, 1
/// </summary>
public class OutfitMaskToggle : MonoBehaviour
{
    [SerializeField] Transform bodyMask;
    [SerializeField] SpriteRenderer head;
    [Tooltip("İsteğe bağlı: player'ın kendi Sprite Renderer'ı. Tam boy kıyafette kapatılır; eski ceket tamamen kaybolur.")]
    [SerializeField] SpriteRenderer baseRenderer;
    [SerializeField] Vector3 defaultPosition = Vector3.zero;
    [SerializeField] Vector3 defaultScale = new Vector3(1.119f, 1.125f, 1f);

    Vector3 fullPosition, fullScale;
    bool captured, lastFull;
    OutfitManager subscribed;

    static readonly System.Reflection.FieldInfo IgnoreField =
        typeof(LookVisual).GetField("IgnoreOutfit", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
    static readonly System.Reflection.PropertyInfo IgnoreProp =
        typeof(LookVisual).GetProperty("IgnoreOutfit", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);

    static bool IgnoreOutfit
    {
        get
        {
            if (IgnoreField != null) return (bool)IgnoreField.GetValue(null);
            if (IgnoreProp != null) return (bool)IgnoreProp.GetValue(null);
            return false;
        }
    }

    void Awake()
    {
        if (bodyMask != null)
        {
            fullPosition = bodyMask.localPosition;
            fullScale = bodyMask.localScale;
            captured = true;
        }
    }

    void OnEnable() { Apply(true); }
    void OnDisable() { Unsubscribe(); }

    void LateUpdate()
    {
        // OutfitSystem DontDestroyOnLoad ile sonradan gelebilir; ona bağlan ve durumu izle
        if (subscribed == null && OutfitManager.Instance != null)
        {
            subscribed = OutfitManager.Instance;
            subscribed.Changed += OnChanged;
        }
        Apply(false);
    }

    void Unsubscribe()
    {
        if (subscribed != null) subscribed.Changed -= OnChanged;
        subscribed = null;
    }

    void OnChanged() { Apply(true); }

    static bool IsFullBody()
    {
        if (IgnoreOutfit) return false;
        var m = OutfitManager.Instance;
        if (m == null || m.Current == null) return false;
        return !m.Current.previewUsesIcon;
    }

    void Apply(bool force)
    {
        if (!captured) return;
        bool full = IsFullBody();
        if (!force && full == lastFull) return;
        lastFull = full;
        if (bodyMask != null)
        {
            bodyMask.localPosition = full ? fullPosition : defaultPosition;
            bodyMask.localScale = full ? fullScale : defaultScale;
        }
        if (head != null) head.enabled = full;
        if (baseRenderer != null) baseRenderer.enabled = !full;
    }
}
