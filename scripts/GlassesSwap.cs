using UnityEngine;

/// <summary>
/// "player" objesine GlassesBootstrap ekler. Elif'in ifade sprite'ını her karede
/// Resources'taki "<ad>_noglasses" karşılığıyla değiştirir. Hangi sprite'ın değişmediğini
/// Console'a yazar (tanı amaçlı; işin bitince debugLog'u kapat).
/// </summary>
[DefaultExecutionOrder(1000)]
public class GlassesSwap : MonoBehaviour
{
    const string Suffix = "_noglasses";
    public bool debugLog = true;

    SpriteRenderer sr;
    readonly System.Collections.Generic.Dictionary<string, Sprite> cache =
        new System.Collections.Generic.Dictionary<string, Sprite>();
    readonly System.Collections.Generic.HashSet<string> logged =
        new System.Collections.Generic.HashSet<string>();

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        if (debugLog)
            Debug.Log("[GlassesSwap] Başladı. Obje: " + name + ", Renderer: " +
                      (sr != null ? sr.name + " / sprite=" + (sr.sprite != null ? sr.sprite.name : "yok") : "BULUNAMADI"));
    }

    void LateUpdate()
    {
        if (sr == null) return;
        var cur = sr.sprite;
        if (cur == null || cur.name.EndsWith(Suffix)) return;

        if (!cache.TryGetValue(cur.name, out var alt))
        {
            alt = Resources.Load<Sprite>(cur.name + Suffix);
            cache[cur.name] = alt;
        }
        if (alt != null) { sr.sprite = alt; return; }

        if (debugLog && logged.Add(cur.name))
            Debug.LogWarning("[GlassesSwap] '" + cur.name + "' için Resources/" + cur.name + Suffix + " bulunamadı.");
    }
}