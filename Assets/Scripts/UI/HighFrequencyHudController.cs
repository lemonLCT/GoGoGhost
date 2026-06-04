using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public class HighFrequencyHudController : MonoBehaviour
{
    [Header("Refresh")]
    [SerializeField, Min(0f)] private float refreshInterval = 0f;

    [Header("Weapon Charge")]
    [SerializeField] private Slider weaponChargeSlider;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private Image weaponIconImage;
    [SerializeField] private Image[] ammoPips;
    [SerializeField, Min(1)] private int visibleAmmoPipCount = 4;
    [SerializeField] private Color ammoPipReadyColor = new Color(0.94f, 0.99f, 1f, 1f);
    [SerializeField] private Color ammoPipEmptyColor = new Color(0.94f, 0.99f, 1f, 0.25f);

    [Header("Player Health")]
    [SerializeField] private Slider playerHealthSlider;
    [SerializeField] private TMP_Text playerHealthText;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private bool findPlayerControllerOnAwake = true;

    [Header("References")]
    [SerializeField] private PlayerWeaponController playerWeaponController;
    [SerializeField] private bool findPlayerWeaponControllerOnAwake = true;

    private float nextRefreshTime;

    private void Awake()
    {
        if (playerWeaponController == null && findPlayerWeaponControllerOnAwake)
        {
            playerWeaponController = FindPlayerWeaponController();
        }

        if (playerController == null && findPlayerControllerOnAwake)
        {
            playerController = FindPlayerController();
        }

        ConfigureNormalizedSlider(weaponChargeSlider);
        ConfigureNormalizedSlider(playerHealthSlider);
    }

    private void OnEnable()
    {
        nextRefreshTime = 0f;
        RefreshHud();
    }

    private void Update()
    {
        if (refreshInterval > 0f && Time.unscaledTime < nextRefreshTime)
        {
            return;
        }

        RefreshHud();
        nextRefreshTime = Time.unscaledTime + refreshInterval;
    }

    public void RefreshHud()
    {
        RefreshWeaponCharge();
        RefreshPlayerHealth();
    }

    private void RefreshWeaponCharge()
    {
        WeaponBase currentWeapon = playerWeaponController != null
            ? playerWeaponController.CurrentWeapon
            : null;

        float chargePercent = currentWeapon != null ? currentWeapon.ChargePercent : 0f;
        int currentCharge = currentWeapon != null ? Mathf.CeilToInt(currentWeapon.CurrentCharge) : 0;
        int maxCharge = currentWeapon != null ? Mathf.CeilToInt(currentWeapon.MaxCharge) : 0;
        int currentAmmo = currentWeapon != null ? currentWeapon.CurrentAmmoCount : 0;
        int maxAmmo = currentWeapon != null ? currentWeapon.MaxAmmoCount : 0;

        RefreshWeaponIcon(currentWeapon);

        if (weaponChargeSlider != null)
        {
            weaponChargeSlider.SetValueWithoutNotify(Mathf.Clamp01(chargePercent));
        }

        if (ammoText != null)
        {
            ammoText.SetText("{0}/{1}", currentCharge, maxCharge);
        }

        RefreshAmmoPips(currentAmmo, maxAmmo);
    }

    private void RefreshWeaponIcon(WeaponBase currentWeapon)
    {
        if (weaponIconImage == null)
        {
            return;
        }

        Sprite hudIcon = currentWeapon != null ? currentWeapon.HudIcon : null;
        weaponIconImage.sprite = hudIcon;
        weaponIconImage.enabled = hudIcon != null;
    }

    private void RefreshPlayerHealth()
    {
        float healthPercent = 0f;
        int currentHealth = 0;
        int maxHealth = 0;
        if (playerController != null && playerController.MaxHealth > 0f)
        {
            healthPercent = playerController.CurrentHealth / playerController.MaxHealth;
            currentHealth = Mathf.CeilToInt(playerController.CurrentHealth);
            maxHealth = Mathf.CeilToInt(playerController.MaxHealth);
        }

        if (playerHealthSlider != null)
        {
            playerHealthSlider.SetValueWithoutNotify(Mathf.Clamp01(healthPercent));
        }

        if (playerHealthText != null)
        {
            playerHealthText.SetText("{0}/{1}", currentHealth, maxHealth);
        }
    }

    private void RefreshAmmoPips(int currentAmmo, int maxAmmo)
    {
        if (ammoPips == null)
        {
            return;
        }

        int pipCapacity = Mathf.Min(maxAmmo, visibleAmmoPipCount, ammoPips.Length);
        int readyPipCount = maxAmmo > 0 ? Mathf.CeilToInt((float)currentAmmo / maxAmmo * pipCapacity) : 0;

        for (int index = 0; index < ammoPips.Length; index++)
        {
            Image pip = ammoPips[index];
            if (pip == null)
            {
                continue;
            }

            bool isWithinCapacity = index < pipCapacity;
            pip.enabled = isWithinCapacity;
            pip.color = index < readyPipCount ? ammoPipReadyColor : ammoPipEmptyColor;
        }
    }

    private static void ConfigureNormalizedSlider(Slider slider)
    {
        if (slider == null)
        {
            return;
        }

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }

    private static PlayerWeaponController FindPlayerWeaponController()
    {
#if UNITY_2023_1_OR_NEWER
        return FindAnyObjectByType<PlayerWeaponController>();
#else
        return FindObjectOfType<PlayerWeaponController>();
#endif
    }

    private static PlayerController FindPlayerController()
    {
#if UNITY_2023_1_OR_NEWER
        return FindAnyObjectByType<PlayerController>();
#else
        return FindObjectOfType<PlayerController>();
#endif
    }
}
