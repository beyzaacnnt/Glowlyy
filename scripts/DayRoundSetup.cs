using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Game sahnesine koyun (boş bir GameObject). Seçilen görevi tura uygular ve tur bitince ilerlemeyi kaydeder.
/// </summary>
public class DayRoundSetup : MonoBehaviour
{
    [SerializeField] ItemSpawner spawner;
    [SerializeField] float categoryBoost = 2.5f;          // seçilen görevin eşya türü kaç kat sık düşsün
    [SerializeField] string nextScene = "DayPlanner";     // gün sonu özeti sahnesi gelince onun adını yazın
    [SerializeField] float delayAfterRound = 1.5f;
    [SerializeField] bool advanceDayHere = true;          // gün sonu özeti kurulunca kapatın

    void Start()
    {
        GameProgress.EnsureLoaded();

        var gm = GameManager.Instance;
        if (gm != null)
        {
            gm.SetMeters01(GameProgress.Glow01, GameProgress.Confidence01);
            gm.OnRoundEnded += OnRoundEnded;
        }

        if (spawner != null)
        {
            spawner.ClearMultipliers();
            if (GameProgress.HasTask)
                spawner.SetCategoryMultiplier((ItemCategory)GameProgress.TaskCategory, categoryBoost);
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnRoundEnded -= OnRoundEnded;
    }

    void OnRoundEnded(RoundResult r)
    {
        GameProgress.Glow01 = r.glow01;
        GameProgress.Confidence01 = r.confidence01;
        if (advanceDayHere) GameProgress.AdvanceDay(); else GameProgress.Save();
        StartCoroutine(GoNext());
    }

    IEnumerator GoNext()
    {
        yield return new WaitForSecondsRealtime(delayAfterRound);
        SceneManager.LoadScene(nextScene);
    }
}
