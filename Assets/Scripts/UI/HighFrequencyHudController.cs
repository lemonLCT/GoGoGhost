using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class HighFrequencyHudController : MonoBehaviour
{
    [Header("Refresh")]
    [SerializeField, Min(0f)] private float refreshInterval = 0f;

    [Header("Weapon Charge")]
    [SerializeField] private Slider weaponChargeSlider;

    [Header("Player Health")]
    [SerializeField] private Slider playerHealthSlider;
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
        if (weaponChargeSlider == null)
        {
            return;
        }

        WeaponBase currentWeapon = playerWeaponController != null
            ? playerWeaponController.CurrentWeapon
            : null;

        float chargePercent = currentWeapon != null ? currentWeapon.ChargePercent : 0f;
        weaponChargeSlider.SetValueWithoutNotify(Mathf.Clamp01(chargePercent));
    }

    private void RefreshPlayerHealth()
    {
        if (playerHealthSlider == null)
        {
            return;
        }

        float healthPercent = 0f;
        if (playerController != null && playerController.MaxHealth > 0f)
        {
            healthPercent = playerController.CurrentHealth / playerController.MaxHealth;
        }

        playerHealthSlider.SetValueWithoutNotify(Mathf.Clamp01(healthPercent));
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
