using UnityEngine;

/// <summary>Glow aşaması değişince karakter sprite'ını değiştirir (ham, düzen, stil, parlayan).
/// Şimdilik tek SpriteRenderer; katmanlı karaktere geçince her katman için diziyi çoğalt.</summary>
public class GlowStageVisual : MonoBehaviour
{
    [SerializeField] SpriteRenderer target;
    [SerializeField] Sprite[] stageSprites = new Sprite[4];   // Raw, Tidy, Styled, Radiant
    [SerializeField] ParticleSystem levelUpBurst;             // opsiyonel

    void Start()
    {
        GameManager.Instance.OnStageChanged += OnStage;
        Apply(GameManager.Instance.CurrentStage);
    }

    void OnDestroy() { if (GameManager.Instance != null) GameManager.Instance.OnStageChanged -= OnStage; }

    void OnStage(GlowStage s)
    {
        Apply(s);
        if (levelUpBurst != null) levelUpBurst.Play();
    }

    void Apply(GlowStage s)
    {
        int i = (int)s;
        if (target != null && i < stageSprites.Length && stageSprites[i] != null)
            target.sprite = stageSprites[i];
    }
}
