using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class WeaponHudBinding : MonoBehaviour
{
    [Header("武器弹药")]
    [SerializeField] private Image weaponIcon;                  // 当前武器图标显示。
    [SerializeField] private TMP_Text ammoText;                 // 兼容旧 HUD 的当前弹药/弹药容量组合文本。
    [SerializeField] private TMP_Text currentShotText;          // PlayerPanel 中名为 CurrentShot 的当前可用弹药文本。
    [SerializeField] private TMP_Text allShotText;              // PlayerPanel 中名为 AllShot 的当前武器弹药容量文本。
    [SerializeField] private Image[] ammoPips;                  // 弹药格图像数组，用颜色表示可用和空弹药。

    public Image WeaponIcon => weaponIcon;
    public TMP_Text AmmoText => ammoText;
    public TMP_Text CurrentShotText => currentShotText;
    public TMP_Text AllShotText => allShotText;
    public Image[] AmmoPips => ammoPips;

    private void Awake()
    {
        if (currentShotText == null)
        {
            currentShotText = ResolveNamedText("CurrentShot");
        }

        if (allShotText == null)
        {
            allShotText = ResolveNamedText("AllShot");
        }
    }

    public void Bind(Sprite icon)
    {
        if (weaponIcon == null)
        {
            return;
        }

        weaponIcon.sprite = icon;
        weaponIcon.enabled = icon != null;
        weaponIcon.preserveAspect = true;
    }

    private TMP_Text ResolveNamedText(string objectName)
    {
        TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
        for (int index = 0; index < texts.Length; index++)
        {
            TMP_Text text = texts[index];
            if (text != null && text.name == objectName)
            {
                return text;
            }
        }

        return null;
    }
}
