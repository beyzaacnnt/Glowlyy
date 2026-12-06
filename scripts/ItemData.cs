using UnityEngine;

public enum ItemCategory
{
    Water, Skincare, Sleep, Sport, Fashion, Sunscreen,   // iyiler
    FastFood, Candy, Smoke, Hands, Stress, Phone,Hair         // kötüler
}

/// <summary>Her düşen eşyanın verisi. Project > Create > GlowUp > Item Data ile oluştur.</summary>
[CreateAssetMenu(menuName = "GlowUp/Item Data", fileName = "NewItem")]
public class ItemData : ScriptableObject
{
    public string displayName;
    public Sprite sprite;
    public ItemCategory category;
    public bool isGood = true;

    [Header("Etki (0-100 ölçeğinde)")]
    public float glowDelta = 5f;
    public float confidenceDelta = 0f;

    [Header("Düşme ihtimali (göreli ağırlık)")]
    [Min(0f)] public float spawnWeight = 1f;
}
