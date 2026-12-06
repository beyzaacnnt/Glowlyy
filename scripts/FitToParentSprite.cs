using UnityEngine;

/// <summary>
/// Üst objenin (player) sprite'ına, bu objenin sprite'ını tam üst üste oturtur.
/// Sprite'ların Pixels Per Unit, Pivot ya da tuval boyutu (536x800 / 600x900) farklı olsa bile hizalar.
/// Kullanım: saç katmanları, gözlüksüz katman, cilt yamaları gibi Elif'in çocuğu olan her SpriteRenderer'a ekle.
/// Not: Katmanın sprite'ı Elif'le AYNI tuvali (tam görsel, şeffaf zemin) göstermelidir.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class FitToParentSprite : MonoBehaviour
{
    SpriteRenderer self, parent;
    Sprite lastParent, lastSelf;

    void OnEnable()
    {
        self = GetComponent<SpriteRenderer>();
        parent = transform.parent != null ? transform.parent.GetComponent<SpriteRenderer>() : null;
        lastParent = lastSelf = null;
        Fit();
    }

    void LateUpdate() { Fit(); }

    void Fit()
    {
        if (self == null || parent == null) return;
        Sprite ps = parent.sprite, ss = self.sprite;
        if (ps == null || ss == null) return;
        if (ps == lastParent && ss == lastSelf) return;
        lastParent = ps; lastSelf = ss;

        Vector3 pSize = ps.bounds.size, sSize = ss.bounds.size;
        if (sSize.x <= 0f || sSize.y <= 0f) return;

        Vector3 scale = new Vector3(pSize.x / sSize.x, pSize.y / sSize.y, 1f);
        transform.localScale = scale;
        transform.localPosition = ps.bounds.center - Vector3.Scale(ss.bounds.center, scale);
    }
}
