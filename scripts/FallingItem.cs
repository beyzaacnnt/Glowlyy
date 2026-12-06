using System.Collections.Generic;
using UnityEngine;

/// <summary>Düşen eşya. Prefab'da SpriteRenderer + CircleCollider2D (Is Trigger) + Rigidbody2D (Kinematic) olmalı.</summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D))]
public class FallingItem : MonoBehaviour
{
    public static readonly List<FallingItem> Active = new List<FallingItem>();

    ItemData data;
    float speed, killY, startX, t, rotSpeed, swayAmp, swayFreq;

    public static void ClearAll()
    {
        for (int i = Active.Count - 1; i >= 0; i--)
            if (Active[i] != null) Destroy(Active[i].gameObject);
        Active.Clear();
    }

    void OnEnable()  { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    void Awake()
    {
        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
    }

    public void Init(ItemData d, float fallSpeed, float killLineY)
    {
        data = d;
        speed = fallSpeed;
        killY = killLineY;
        GetComponent<SpriteRenderer>().sprite = d.sprite;
        startX = transform.position.x;
        rotSpeed = Random.Range(-35f, 35f);
        swayAmp = Random.Range(0f, 0.25f);
        swayFreq = Random.Range(1f, 2.5f);
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        t += Time.deltaTime;
        Vector3 p = transform.position;
        p.y -= speed * Time.deltaTime;
        p.x = startX + Mathf.Sin(t * swayFreq) * swayAmp;
        transform.position = p;
        transform.Rotate(0f, 0f, rotSpeed * Time.deltaTime);

        if (p.y < killY) Destroy(gameObject);
    }

    bool collected;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;
        collected = true;
        if (GameManager.Instance != null) GameManager.Instance.Collect(data);
        Destroy(gameObject);
    }
}
