using UnityEngine;

/// <summary>
/// Oyun sahnesinde Elif'in gözlüğünü kaldırır. Oyuncunun sprite'ını DEĞİŞTİRMEZ (cilt yamaları yerinde kalır);
/// onun üstüne gözlüksüz göz bölgesini ayrı bir çocuk katman olarak koyar.
/// Katman, oyuncunun o anki ifadesine (idle / smile / sad / blink) göre sprite seçer.
/// Gözlük, LookTracker.GlassesRemoved true olunca yumuşakça kalkar (eski GlassesSwap'in yerini alır).
/// Kurulum: player'a bu scripti ekle. player'ın altına bir SpriteRenderer çocuk aç (sprite boş) ve "Layer"a ata.
/// Katmanın Order in Layer değeri Elif'ten yüksek, saç katmanından ve cilt yamalarından düşük olsun.
/// </summary>
public class GlassesOffLayer : MonoBehaviour
{
    [Header("Katman")]
    [SerializeField] SpriteRenderer layer;       // player'ın çocuğu, sprite boş
    [SerializeField] SpriteRenderer player;      // boşsa bu objedeki SpriteRenderer

    [Header("Gözlüksüz göz sprite'ları")]
    [SerializeField] Sprite idle;
    [SerializeField] Sprite smile;
    [SerializeField] Sprite sad;
    [SerializeField] Sprite blink;

    [Header("Geçiş")]
    [SerializeField] float fadeSeconds = 0.6f;

    float alpha;

    void Awake()
    {
        if (player == null) player = GetComponent<SpriteRenderer>();
        if (layer != null && layer.GetComponent<FitToParentSprite>() == null)
            layer.gameObject.AddComponent<FitToParentSprite>();
        alpha = LookTracker.GlassesRemoved ? 1f : 0f;
    }

    void LateUpdate()
    {
        if (layer == null || player == null) return;

        float goal = LookTracker.GlassesRemoved ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, goal, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));

        layer.sprite = Pick(player.sprite);
        var c = layer.color; c.a = alpha; layer.color = c;
        layer.enabled = alpha > 0.001f && layer.sprite != null;
    }

    Sprite Pick(Sprite current)
    {
        if (current == null) return idle;
        string n = current.name.ToLowerInvariant();
        if (n.Contains("blink") && blink != null) return blink;
        if (n.Contains("smile") && smile != null) return smile;
        if (n.Contains("sad") && sad != null) return sad;
        return idle;
    }
}