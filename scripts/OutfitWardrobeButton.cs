using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Herhangi bir UI Button'a ekle (ayarlar, planlayıcı, ana menü...): tıklanınca gardırop açılır.
/// İlk alışverişten önce buton tıklanamaz durumda kalır.
/// Butonu kendin kodla yönetiyorsan doğrudan OutfitSelectionPanel.OpenWardrobe() çağırabilirsin.
/// </summary>
[RequireComponent(typeof(Button))]
public class OutfitWardrobeButton : MonoBehaviour
{
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    private void OnEnable()
    {
        if (button == null) button = GetComponent<Button>();
        button.interactable = OutfitManager.WardrobeUnlocked;
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnClick);
    }

    private void OnClick()
    {
        OutfitSelectionPanel.OpenWardrobe();
    }
}
