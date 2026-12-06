using UnityEngine;

/// <summary>
/// UI kit görsellerini tek yerde toplar. Bir kere oluşturun:
/// Project'te sağ tık → Create → Glowup → UI Kit, sonra sprite'ları sürükleyin.
/// Tüm sahnelerdeki script'ler bu asset'i kullanır.
/// </summary>
[CreateAssetMenu(menuName = "Glowup/UI Kit", fileName = "UIKit")]
public class UIKit : ScriptableObject
{
    [Header("Paneller")]
    public Sprite panelDialog;
    public Sprite nametag;
    public Sprite portraitFrame;
    public Sprite ribbonHeader;
    public Sprite badgeDay;

    [Header("Ölçer")]
    public Sprite barTrack;
    public Sprite barFillGlow;
    public Sprite barFillConfidence;
    public Sprite iconGlow;
    public Sprite iconConfidence;

    [Header("Kartlar")]
    public Sprite cardNormal;
    public Sprite cardSelected;
    public Sprite cardLocked;

    [Header("Butonlar")]
    public Sprite btnPrimary;
    public Sprite btnSecondary;
    public Sprite btnSuccess;
}
