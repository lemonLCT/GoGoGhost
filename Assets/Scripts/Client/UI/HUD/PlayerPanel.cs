using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class PlayerPanel : BasePanel
{
    public const string PanelKey = "PlayerPanel";

    [Header("玩家武器")]
    [SerializeField] private PlayerWeaponController playerWeaponController;
    // 是否初始化playercontroller，可以优化掉吗
    [SerializeField] private bool findPlayerWeaponControllerOnAwake = true;

    [Header("武器显示")]
    [SerializeField] private Image weaponIcon;
    [SerializeField] private TMP_Text weaponUidText;
    [SerializeField] private TMP_Text currentAmmoText;
    // ammo
    [SerializeField] private TMP_Text maxAmmoText;
    [SerializeField] private Image[] ammoPips;
    [SerializeField] private Color ammoPipReadyColor = new Color(0.92f, 0.98f, 1f, 0.95f);
    [SerializeField] private Color ammoPipEmptyColor = new Color(0.92f, 0.98f, 1f, 0.22f);

    private WeaponBase currentWeapon;
    private string currentWeaponUid;

    public string CurrentWeaponUid => currentWeaponUid;

    private void Awake()
    {
        if (playerWeaponController == null && findPlayerWeaponControllerOnAwake)
        {
            playerWeaponController = FindAnyObjectByType<PlayerWeaponController>();
        }

        weaponIcon = weaponIcon != null ? weaponIcon : FindChild<Image>("WeaponIcon");
        currentAmmoText = currentAmmoText != null ? currentAmmoText : FindChild<TMP_Text>("CurrentShot");
        maxAmmoText = maxAmmoText != null ? maxAmmoText : FindChild<TMP_Text>("AllShot");
        weaponUidText = weaponUidText != null ? weaponUidText : FindChild<TMP_Text>("WeaponUidText");

        if (ammoPips == null || ammoPips.Length == 0)
        {
            ammoPips = FindAmmoPips();
        }
    }

    private void OnEnable()
    {
        if (playerWeaponController != null)
        {
            playerWeaponController.CurrentWeaponChanged += HandleCurrentWeaponChanged;
            HandleCurrentWeaponChanged(playerWeaponController.CurrentWeapon);
        }
        else
        {
            HandleCurrentWeaponChanged(null);
        }
    }

    private void OnDisable()
    {
        if (playerWeaponController != null)
        {
            playerWeaponController.CurrentWeaponChanged -= HandleCurrentWeaponChanged;
        }

        if (currentWeapon != null)
        {
            currentWeapon.AmmoChanged -= HandleWeaponAmmoChanged;
            currentWeapon = null;
        }
    }

    public override void OpenPanel(string panelName)
    {
        base.OpenPanel(panelName);
        RefreshWeaponDisplay();
    }

    public override void ClosePanel(string panelName)
    {
        gameObject.SetActive(false);
    }

    public void OpenPanel()
    {
        OpenPanel(PanelKey);
    }

    public void ClosePanel()
    {
        ClosePanel(PanelKey);
    }

    private void HandleCurrentWeaponChanged(WeaponBase weapon)
    {
        if (currentWeapon != null)
        {
            currentWeapon.AmmoChanged -= HandleWeaponAmmoChanged;
        }

        currentWeapon = weapon;

        if (currentWeapon != null)
        {
            currentWeapon.AmmoChanged += HandleWeaponAmmoChanged;
        }

        RefreshWeaponDisplay();
    }

    private void HandleWeaponAmmoChanged(WeaponBase weapon)
    {
        RefreshWeaponDisplay();
    }

    private void RefreshWeaponDisplay()
    {
        WeaponInfo weaponInfo = currentWeapon != null ? currentWeapon.WeaponInfo : null;
        currentWeaponUid = weaponInfo != null ? weaponInfo.ItemID : string.Empty;

        if (weaponIcon != null)
        {
            weaponIcon.sprite = weaponInfo != null ? weaponInfo.Icon : null;
            weaponIcon.enabled = weaponIcon.sprite != null;
        }

        if (weaponUidText != null)
        {
            weaponUidText.text = currentWeaponUid;
        }

        int currentAmmo = currentWeapon != null ? currentWeapon.CurrentAmmoCount : 0;
        int maxAmmo = ResolveMaxAmmo(weaponInfo);

        if (currentAmmoText != null)
        {
            currentAmmoText.text = currentAmmo.ToString();
        }

        if (maxAmmoText != null)
        {
            maxAmmoText.text = "/" + maxAmmo;
        }

        RefreshAmmoPips(currentWeapon != null ? currentWeapon.AmmoPercent : 0f);
    }

    private int ResolveMaxAmmo(WeaponInfo weaponInfo)
    {
        if (weaponInfo != null && weaponInfo.AmmoCapacity > 0)
        {
            return weaponInfo.AmmoCapacity;
        }

        return currentWeapon != null ? currentWeapon.MaxAmmoCount : 0;
    }

    private void RefreshAmmoPips(float ammoPercent)
    {
        if (ammoPips == null)
        {
            return;
        }

        int readyCount = Mathf.CeilToInt(Mathf.Clamp01(ammoPercent) * ammoPips.Length);
        for (int i = 0; i < ammoPips.Length; i++)
        {
            if (ammoPips[i] != null)
            {
                ammoPips[i].color = i < readyCount ? ammoPipReadyColor : ammoPipEmptyColor;
            }
        }
    }

    private T FindChild<T>(string childName) where T : Component
    {
        T[] components = GetComponentsInChildren<T>(true);
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i].name == childName)
            {
                return components[i];
            }
        }

        return null;
    }

    private Image[] FindAmmoPips()
    {
        Image[] images = GetComponentsInChildren<Image>(true);
        Image[] pips = new Image[images.Length];
        int count = 0;

        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].name.StartsWith("AmmoPip_"))
            {
                pips[count] = images[i];
                count++;
            }
        }

        System.Array.Resize(ref pips, count);
        System.Array.Sort(pips, (left, right) => string.CompareOrdinal(left.name, right.name));
        return pips;
    }
}
