using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class CharacterReactions : MonoBehaviour
{
    public float minBlinkDelay = 2f;
    public float maxBlinkDelay = 5f;
    public float smileHoldTime = 1.2f;   // her yakalamadan sonra gülümseme süresi

    [System.Serializable]
    public class SpritePair
    {
        public Sprite withGlasses;      // orijinal ifade sprite'ı (char_idle, char_blink, ...)
        public Sprite withoutGlasses;   // gözlüksüz karşılığı (char_idle_noglasses, ...)
    }

    [Header("Gözlük")]
    public SpriteRenderer sr;           // boşsa otomatik bulunur
    public SpritePair[] glassesPairs;   // 4 çift: idle, blink, smile, sad

    bool glassesRemoved;
    Dictionary<Sprite, Sprite> swapMap;

    static readonly int BlinkH = Animator.StringToHash("Blink");
    static readonly int SmilingH = Animator.StringToHash("smiling");
    static readonly int SadH = Animator.StringToHash("sad");

    Animator anim;
    Coroutine smileRoutine;

    void Awake()
    {
        anim = GetComponent<Animator>();
        if (anim == null) Debug.LogError("Player üzerinde Animator yok!");

        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr == null) Debug.LogError("Player üzerinde SpriteRenderer yok!");

        swapMap = new Dictionary<Sprite, Sprite>();
        foreach (var p in glassesPairs)
            if (p.withGlasses != null && p.withoutGlasses != null)
                swapMap[p.withGlasses] = p.withoutGlasses;
    }

    void OnEnable() { StartCoroutine(BlinkLoop()); }

    // LookTracker gözlük hedefi tamamlanınca (veya kayıt yüklenince) çağırır
    public void SetGlassesRemoved(bool removed) { glassesRemoved = removed; }

    IEnumerator BlinkLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minBlinkDelay, maxBlinkDelay));
            var st = anim.GetCurrentAnimatorStateInfo(0);
            if (st.IsName("Idle") && !anim.IsInTransition(0))
            {
                anim.ResetTrigger(SadH);
                anim.SetTrigger(BlinkH);
            }
        }
    }

    public void Smile()
    {
        anim.ResetTrigger(BlinkH);
        anim.ResetTrigger(SadH);
        anim.SetBool(SmilingH, true);

        // Her yakalamada süre yenilenir
        if (smileRoutine != null) StopCoroutine(smileRoutine);
        smileRoutine = StartCoroutine(EndSmile());
    }

    IEnumerator EndSmile()
    {
        yield return new WaitForSeconds(smileHoldTime);
        anim.SetBool(SmilingH, false);
        smileRoutine = null;
    }

    public void Sad()
    {
        if (smileRoutine != null) { StopCoroutine(smileRoutine); smileRoutine = null; }
        anim.SetBool(SmilingH, false);
        anim.ResetTrigger(BlinkH);
        anim.SetTrigger(SadH);
    }

    public void PlayGood() { Smile(); }
    public void PlayBad() { Sad(); }

    void Update()
    {
        if (Keyboard.current == null) return;
        if (Keyboard.current.bKey.wasPressedThisFrame) anim.SetTrigger(BlinkH);
        if (Keyboard.current.sKey.wasPressedThisFrame) Smile();
        if (Keyboard.current.dKey.wasPressedThisFrame) Sad();
        if (Keyboard.current.gKey.wasPressedThisFrame) SetGlassesRemoved(!glassesRemoved); // test
    }

    string lastState;

    void LateUpdate()
    {
        // Animator sprite'ı seçtikten sonra, gözlük kalktıysa karşılığıyla değiştir
        if (glassesRemoved && sr != null && sr.sprite != null &&
            swapMap.TryGetValue(sr.sprite, out var clean))
            sr.sprite = clean;

        var st = anim.GetCurrentAnimatorStateInfo(0);
        string name = st.IsName("Idle") ? "Idle" : st.IsName("smile") ? "smile"
                    : st.IsName("Blink") ? "Blink" : st.IsName("sad") ? "sad" : "?";
        if (name != lastState)
        {
            Debug.Log($"State: {name} t={Time.time:F1}");
            lastState = name;
        }
    }
}