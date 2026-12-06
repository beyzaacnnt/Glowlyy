using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;   // Yeni Input System paketi (Player Settings'te Input System seçiliyse bu gerekir)

/// <summary>Sürükleme kontrolü: parmak (veya editörde fare) sağa sola kaydıkça karakter x ekseninde takip eder.</summary>
public class PlayerController : MonoBehaviour
{
    [SerializeField] float followSpeed = 18f;     // büyük = parmağa daha sıkı yapışır
    [SerializeField] float edgePadding = 0.6f;    // ekran kenarından boşluk (dünya birimi)

    Camera cam;
    float minX, maxX, targetX;
    bool ignoringThisTouch;

    void Awake()
    {
        cam = Camera.main;
        targetX = transform.position.x;
    }

    void Start() { RecalculateBounds(); }

    void RecalculateBounds()
    {
        float halfW = cam.orthographicSize * cam.aspect;
        float cx = cam.transform.position.x;
        minX = cx - halfW + edgePadding;
        maxX = cx + halfW - edgePadding;
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        // Pointer.current: fare, dokunmatik ekran veya kalem, hangisi son kullanıldıysa o.
        Pointer pointer = Pointer.current;
        if (pointer != null)
        {
            if (pointer.press.wasPressedThisFrame)
                ignoringThisTouch = IsPointerOverUI();

            if (pointer.press.isPressed && !ignoringThisTouch)
            {
                Vector2 screenPos = pointer.position.ReadValue();
                Vector3 sp = new Vector3(screenPos.x, screenPos.y,
                    Mathf.Abs(cam.transform.position.z - transform.position.z));
                targetX = Mathf.Clamp(cam.ScreenToWorldPoint(sp).x, minX, maxX);
            }
        }

        Vector3 p = transform.position;
        p.x = Mathf.Lerp(p.x, targetX, 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime));
        transform.position = p;
    }

    // Duraklat butonu gibi UI'a dokunulduysa karakter kımıldamasın.
    static bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;
        var ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.isPressed)
            return EventSystem.current.IsPointerOverGameObject(ts.primaryTouch.touchId.ReadValue());
        return EventSystem.current.IsPointerOverGameObject();
    }
}
