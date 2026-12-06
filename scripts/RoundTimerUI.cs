using TMPro;
using UnityEngine;

public class RoundTimerUI : MonoBehaviour
{
    [SerializeField] TMP_Text label;

    void Start() { GameManager.Instance.OnTimeChanged += Show; Show(GameManager.Instance.TimeLeft); }
    void OnDestroy() { if (GameManager.Instance != null) GameManager.Instance.OnTimeChanged -= Show; }
    void Show(float t) { label.text = Mathf.CeilToInt(t).ToString(); }
}
