using System;
using UnityEngine;

public enum GlowStage { Raw, Tidy, Styled, Radiant }   // ham, düzen, stil, parlayan

public struct RoundResult
{
    public float glow01, confidence01;
    public GlowStage stage;
    public int goodCollected, badHit;
}

/// <summary>Glow/Özgüven değerleri, tur süresi ve aşama olaylarını yönetir. Sahneye bir kez koy.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Ölçerler")]
    [SerializeField] float maxValue = 100f;
    [SerializeField, Range(0f, 1f)] float startGlow01 = 0.1f;
    [SerializeField, Range(0f, 1f)] float startConfidence01 = 0.1f;

    [Header("Glow aşama eşikleri (0-1): Düzen, Stil, Parlayan")]
    [SerializeField] float[] stageThresholds = { 0.25f, 0.5f, 0.75f };

    [Header("Tur")]
    [SerializeField] float roundDuration = 40f;
    [SerializeField] bool autoStartRound = true;

    float glow, confidence, timeLeft;
    int good, bad;
    GlowStage stage;

    public bool IsPlaying { get; private set; }
    public float Glow01 => glow / maxValue;
    public float Confidence01 => confidence / maxValue;
    public float TimeLeft => timeLeft;
    public GlowStage CurrentStage => stage;

    public event Action<float, float> OnMetersChanged;   // glow01, confidence01
    public event Action<GlowStage> OnStageChanged;
    public event Action<float> OnTimeChanged;
    public event Action OnRoundStarted;
    public event Action<RoundResult> OnRoundEnded;
    public event Action<RoundResult> OnTimeUp;      // süre doldu, özet gösterilir
    public event Action<ItemData> ItemCollected;    // her toplanan eşya
    RoundResult pendingResult;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        glow = startGlow01 * maxValue;
        confidence = startConfidence01 * maxValue;
        stage = ComputeStage();
        if (character == null) character = FindAnyObjectByType<CharacterReactions>();
    }

    void Start()
    {
        OnMetersChanged?.Invoke(Glow01, Confidence01);
        if (autoStartRound) StartRound();
    }

    void Update()
    {
        if (!IsPlaying) return;
        timeLeft -= Time.deltaTime;
        OnTimeChanged?.Invoke(Mathf.Max(0f, timeLeft));
        if (timeLeft <= 0f) EndRound();
    }

    /// <summary>Hikaye katmanından gelen kayıtlı değerleri yüklemek için (0-1).</summary>
    public void SetMeters01(float glow01, float confidence01)
    {
        glow = Mathf.Clamp01(glow01) * maxValue;
        confidence = Mathf.Clamp01(confidence01) * maxValue;
        RefreshStage();
        OnMetersChanged?.Invoke(Glow01, Confidence01);
    }

    public void StartRound()
    {
        timeLeft = roundDuration;
        good = bad = 0;
        FallingItem.ClearAll();
        IsPlaying = true;
        OnRoundStarted?.Invoke();
        OnTimeChanged?.Invoke(timeLeft);
    }

    public void EndRound()
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        pendingResult = new RoundResult
        {
            glow01 = Glow01,
            confidence01 = Confidence01,
            stage = stage,
            goodCollected = good,
            badHit = bad
        };

        if (OnTimeUp != null) OnTimeUp(pendingResult);   // HUD özet ekranını gösterir
        else ConfirmRoundEnd();                           // HUD yoksa eskisi gibi hemen bitir
    }

    /// <summary>Özetteki "Sonraki Gün" butonuna basılınca çağrılır.</summary>
    public void ConfirmRoundEnd()
    {
        OnRoundEnded?.Invoke(pendingResult);
    }
    public void SetPaused(bool paused) { Time.timeScale = paused ? 0f : 1f; }

    public void Collect(ItemData item)
    {
        if (!IsPlaying || item == null) return;
        glow = Mathf.Clamp(glow + item.glowDelta, 0f, maxValue);
        confidence = Mathf.Clamp(confidence + item.confidenceDelta, 0f, maxValue);
        if (item.isGood) good++; else bad++;
        ItemCollected?.Invoke(item);
        OnMetersChanged?.Invoke(Glow01, Confidence01);
        RefreshStage();
        OnItemCollected(item.isGood);
        Debug.Log($"Collect: good={item.isGood} t={Time.time:F1}");
    }

    void RefreshStage()
    {
        var s = ComputeStage();
        if (s == stage) return;
        stage = s;
        OnStageChanged?.Invoke(stage);
    }

    GlowStage ComputeStage()
    {
        int idx = 0;
        for (int i = 0; i < stageThresholds.Length; i++)
            if (Glow01 >= stageThresholds[i]) idx = i + 1;
        return (GlowStage)Mathf.Clamp(idx, 0, 3);
    }
    public CharacterReactions character;

    public void OnItemCollected(bool isGood)
    {
        if (character == null) return;
        if (isGood) character.PlayGood();
        else character.PlayBad();
    }
}
