using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class WeaponHudBinding : MonoBehaviour
{
    [SerializeField] private Image weaponIcon;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private Image[] ammoPips;

    public Image WeaponIcon => weaponIcon;
    public TMP_Text AmmoText => ammoText;
    public Image[] AmmoPips => ammoPips;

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
}
