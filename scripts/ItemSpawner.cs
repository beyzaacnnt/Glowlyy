using System.Collections.Generic;
using UnityEngine;

/// <summary>Üstten rastgele eşya düşürür. Süre geçtikçe hızlanır; günlük görevler kategori ağırlıklarını değiştirebilir.</summary>
public class ItemSpawner : MonoBehaviour
{
    [SerializeField] FallingItem itemPrefab;
    [SerializeField] ItemData[] items;
    [SerializeField] Transform player;      // boş bırakırsan "player" objesini kendisi bulur
    [SerializeField] float feetOffset = 0f;

    [Header("Tempo")]
    [SerializeField] float startInterval = 1.1f;
    [SerializeField] float minInterval = 0.45f;
    [SerializeField] float startSpeed = 3.5f;
    [SerializeField] float maxSpeed = 7f;
    [SerializeField] float rampSeconds = 40f;


    [Header("Yerleşim")]
    [SerializeField] float edgePadding = 0.7f;
    [SerializeField] float spawnAboveScreen = 1f;
    [SerializeField] int maxBadInARow = 2;           // arka arkaya en fazla kaç kötü eşya

    readonly Dictionary<ItemCategory, float> multipliers = new Dictionary<ItemCategory, float>();
    Camera cam;
    float timer, elapsed;
    FallingItem current;
    int badStreak;

    void Awake() { cam = Camera.main; }

    void Start()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnRoundStarted += ResetRun;
        ResetRun();
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnRoundStarted -= ResetRun;
    }

    void ResetRun() { elapsed = 0f; timer = 0.6f; badStreak = 0; }

    // Günlük görev seçimi bunu çağırır. Örn: SetCategoryMultiplier(ItemCategory.Skincare, 2f)
    public void SetCategoryMultiplier(ItemCategory c, float m) { multipliers[c] = Mathf.Max(0f, m); }
    public void ClearMultipliers() { multipliers.Clear(); }
    float FeetY()
    {
        if (player == null)
        {
            var go = GameObject.Find("player");
            if (go != null) player = go.transform;
        }
        if (player == null) return cam.transform.position.y - cam.orthographicSize; // yedek: ekranın altı

        var sr = player.GetComponentInChildren<SpriteRenderer>();
        float y = sr != null ? sr.bounds.min.y : player.position.y;
        return y + feetOffset;
    }
    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

        elapsed += Time.deltaTime;

        // Düşen eşya yakalanana veya sahneden çıkana kadar yenisini üretme
        if (current != null && current.gameObject.activeInHierarchy)
        {
            if (current.transform.position.y > FeetY()) return;   // hâlâ ayağın üstünde, bekle
            Destroy(current.gameObject);                          // ayağın altına indi, kaldır
            current = null;
        }

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        float k = Mathf.Clamp01(elapsed / rampSeconds);
        timer = Mathf.Lerp(startInterval, minInterval, k);
        Spawn(Mathf.Lerp(startSpeed, maxSpeed, k));
    }

    void Spawn(float speed)
    {
        ItemData data = PickItem();
        if (data == null) return;

        float halfW = cam.orthographicSize * cam.aspect;
        float cx = cam.transform.position.x;
        float x = Random.Range(cx - halfW + edgePadding, cx + halfW - edgePadding);
        float top = cam.transform.position.y + cam.orthographicSize + spawnAboveScreen;
        float bottom = cam.transform.position.y - cam.orthographicSize - 1.5f;

        FallingItem item = Instantiate(itemPrefab, new Vector3(x, top, 0f), Quaternion.identity);
        item.Init(data, speed, bottom);
        current = item;

        badStreak = data.isGood ? 0 : badStreak + 1;
    }

    ItemData PickItem()
    {
        bool forceGood = badStreak >= maxBadInARow;
        float total = 0f;
        foreach (var d in items) total += Weight(d, forceGood);
        if (total <= 0f) return null;

        float r = Random.value * total;
        foreach (var d in items)
        {
            r -= Weight(d, forceGood);
            if (r <= 0f) return d;
        }
        return items[items.Length - 1];
    }

    float Weight(ItemData d, bool forceGood)
    {
        if (d == null || (forceGood && !d.isGood)) return 0f;
        float m = multipliers.TryGetValue(d.category, out float v) ? v : 1f;
        return d.spawnWeight * m;
    }
}
