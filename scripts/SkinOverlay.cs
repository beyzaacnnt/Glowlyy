using UnityEngine;

/// <summary>
/// Cilt düzeldikçe Elif'in yüzündeki sivilceleri tek tek kapatır.
/// "skin_patch_1..5" sprite'larını Elif'in üstüne (aynı pozisyona) koy, Patches listesine sırayla ata.
/// Yama alpha'sı 0 = sivilce görünür, 1 = sivilce kapalı. Sırada son yama (5) ilk kapanır, 1 en son.
///
/// TEMİZ YÜZ: Cilt clearAt'e yaklaşırken "Clean Face" (patch'lerle aynı tuvalde, sadece yüz dolu,
/// kenarları yumuşak, geri kalanı saydam PNG) yumuşakça belirir ve patch birleşim yerlerindeki
/// yama görüntüsünü örter. Boş bırakılırsa eski davranış aynen çalışır.
/// Sorting: Clean Face'in Order in Layer değeri patch'lerden BÜYÜK, Hair / GlassOff'tan KÜÇÜK olmalı.
/// </summary>
public class SkinOverlay : MonoBehaviour
{
    [Tooltip("skin_patch_1 ... skin_patch_5 sırasıyla")]
    [SerializeField] SpriteRenderer[] patches;

    [Tooltip("elif_clean_face_overlay için SpriteRenderer. Boşsa temiz yüz katmanı kullanılmaz.")]
    [SerializeField] SpriteRenderer cleanFace;

    [Tooltip("Bu cilt değerinde tüm sivilceler kapanır (0-1)")]
    [SerializeField, Range(0.5f, 1f)] float clearAt = 0.9f;

    [Tooltip("Temiz yüz, cilt (clearAt - bu değer) ile clearAt arasında belirir.")]
    [SerializeField, Range(0.01f, 0.3f)] float cleanFadeRange = 0.08f;

    void Start() { Apply(); }
    void OnEnable() { Apply(); }

    public void Apply()
    {
        float skin = SkinProgress.Value;

        if (patches != null && patches.Length > 0)
        {
            int n = patches.Length;
            for (int i = 0; i < n; i++)
            {
                if (patches[i] == null) continue;
                float pimpleAlpha = Mathf.Clamp01((1f - Mathf.Clamp01(skin / clearAt)) * n - i);
                var c = patches[i].color;
                c.a = 1f - pimpleAlpha;
                patches[i].color = c;
            }
        }

        if (cleanFace != null)
        {
            var c = cleanFace.color;
            c.a = Mathf.InverseLerp(clearAt - cleanFadeRange, clearAt, skin);
            cleanFace.color = c;
        }
    }
}