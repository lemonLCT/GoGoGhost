using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public class HighFrequencyHudController : MonoBehaviour
{
    [Header("刷新")]
    [SerializeField, Min(0f)] private float refreshInterval = 0f;

    [Header("武器弹药")]
    [SerializeField] private Slider weaponChargeSlider = null;
    [SerializeField] private TMP_Text ammoText = null;
    [SerializeField] private TMP_Text currentShotText = null;        // 当前可用弹药数量的 CurrentShot 文本。
    [SerializeField] private TMP_Text allShotText = null;            // 当前武器弹药容量的 AllShot 文本。
    [SerializeField] private Image[] ammoPips = null;
    [SerializeField] private Image weaponIcon = null;
    [SerializeField] private Transform weaponHudRoot = null;
    [SerializeField] private GameObject defaultWeaponHudPrefab = null;
    [SerializeField] private Color ammoPipReadyColor = new Color(0.94f, 0.99f, 1f, 1f);
    [SerializeField] private Color ammoPipEmptyColor = new Color(0.94f, 0.99f, 1f, 0.25f);

    [Header("玩家生命")]
    [SerializeField] private Slider playerHealthSlider = null;
    [SerializeField] private TMP_Text playerHealthText = null;
    [SerializeField] private PlayerController playerController = null;
    [SerializeField] private bool findPlayerControllerOnAwake = true;

    [Header("战斗")]
    [SerializeField] private TMP_Text timerText = null;
    [SerializeField] private bool useUnscaledTime = false;
    [SerializeField] private TMP_Text killText = null;
    [SerializeField, Min(0)] private int killCount;

    [Header("等级")]
    [SerializeField] private TMP_Text levelText = null;
    [SerializeField] private Slider experienceSlider = null;
    [SerializeField] private Power playerPower = null;
    [SerializeField] private bool findPlayerPowerOnAwake = true;

    [Header("引用")]
    [SerializeField] private PlayerWeaponController playerWeaponController = null;
    [SerializeField] private bool findPlayerWeaponControllerOnAwake = true;

    private float nextRefreshTime;
    private WeaponHudBinding activeWeaponHud;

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

        if (playerPower == null && findPlayerPowerOnAwake)
        {
            playerPower = FindPlayerPower();
        }

        ConfigureNormalizedSlider(weaponChargeSlider);
        ConfigureNormalizedSlider(playerHealthSlider);
        ConfigureNormalizedSlider(experienceSlider);

        if (currentShotText == null)
        {
            currentShotText = ResolveNamedText("CurrentShot");
        }

        if (allShotText == null)
        {
            allShotText = ResolveNamedText("AllShot");
        }
    }

    private void OnEnable()
    {
        if (playerWeaponController != null)
        {
            playerWeaponController.CurrentWeaponChanged += HandleCurrentWeaponChanged;
            HandleCurrentWeaponChanged(playerWeaponController.CurrentWeapon);
        }

        if (playerPower != null)
        {
            playerPower.ExperienceChanged += HandleExperienceChanged;
            playerPower.LevelChanged += HandleLevelChanged;
        }

        nextRefreshTime = 0f;
        RefreshHud();
    }

    private void OnDisable()
    {
        if (playerWeaponController != null)
        {
            playerWeaponController.CurrentWeaponChanged -= HandleCurrentWeaponChanged;
        }

        if (playerPower != null)
        {
            playerPower.ExperienceChanged -= HandleExperienceChanged;
            playerPower.LevelChanged -= HandleLevelChanged;
        }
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
        RefreshWeaponAmmo();
        RefreshPlayerHealth();
        RefreshCombat();
    }

    public void SetKillCount(int value)
    {
        killCount = Mathf.Max(0, value);
        RefreshKills();
    }

    public void AddKill()
    {
        SetKillCount(killCount + 1);
    }

    private void RefreshWeaponAmmo()
    {
        WeaponBase currentWeapon = playerWeaponController != null
            ? playerWeaponController.CurrentWeapon
            : null;

        float ammoPercent = currentWeapon != null ? currentWeapon.AmmoPercent : 0f;
        int currentAmmo = currentWeapon != null ? currentWeapon.CurrentAmmoCount : 0;
        int maxAmmo = currentWeapon != null ? currentWeapon.MaxAmmoCount : 0;

        if (weaponChargeSlider != null)
        {
            weaponChargeSlider.SetValueWithoutNotify(Mathf.Clamp01(ammoPercent));
        }

        if (ammoText != null)
        {
            ammoText.SetText("{0}/{1}", currentAmmo, maxAmmo);
        }

        if (currentShotText != null)
        {
            currentShotText.SetText("{0}", currentAmmo);
        }

        if (allShotText != null)
        {
            allShotText.SetText("{0}", maxAmmo);
        }

        RefreshAmmoPips(currentAmmo, maxAmmo);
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

    private void RefreshCombat()
    {
        RefreshTimer();
        RefreshKills();
        RefreshLevel();
        RefreshExperience();
    }

    private void RefreshTimer()
    {
        if (timerText == null)
        {
            return;
        }

        float elapsed = useUnscaledTime ? Time.unscaledTime : Time.timeSinceLevelLoad;
        int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(elapsed));
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerText.SetText("{0:00}:{1:00}", minutes, seconds);
    }

    private void RefreshKills()
    {
        if (killText != null)
        {
            killText.SetText("Kills {0}", killCount);
        }
    }

    private void RefreshLevel()
    {
        if (levelText == null)
        {
            return;
        }

        int level = playerPower != null ? playerPower.Level : 1;
        levelText.SetText("Lv.{0}", level);
    }

    private void RefreshExperience()
    {
        if (playerPower == null)
        {
            SetExperience(0f, 1f);
            return;
        }

        SetExperience(playerPower.CurrentExperience, playerPower.ExperienceToNextLevel);
    }

    private void HandleExperienceChanged(float currentExperience, float experienceToNextLevel)
    {
        SetExperience(currentExperience, experienceToNextLevel);
    }

    private void HandleLevelChanged(int level)
    {
        if (levelText != null)
        {
            levelText.SetText("Lv.{0}", level);
        }

        RefreshExperience();
    }

    private void SetExperience(float currentExperience, float experienceToNextLevel)
    {
        if (experienceSlider == null)
        {
            return;
        }

        float normalized = experienceToNextLevel > 0f ? currentExperience / experienceToNextLevel : 0f;
        experienceSlider.SetValueWithoutNotify(Mathf.Clamp01(normalized));
    }

    private void RefreshAmmoPips(int currentAmmo, int maxAmmo)
    {
        RefreshAmmoPipArray(ammoPips, currentAmmo, maxAmmo);

        if (activeWeaponHud != null)
        {
            RefreshAmmoPipArray(activeWeaponHud.AmmoPips, currentAmmo, maxAmmo);
        }
    }

    private void RefreshAmmoPipArray(Image[] pips, int currentAmmo, int maxAmmo)
    {
        if (pips == null)
        {
            return;
        }

        for (int index = 0; index < pips.Length; index++)
        {
            Image pip = pips[index];
            if (pip == null)
            {
                continue;
            }

            bool isWithinCapacity = index < maxAmmo;
            pip.enabled = isWithinCapacity;
            pip.color = index < currentAmmo ? ammoPipReadyColor : ammoPipEmptyColor;
        }
    }

    private void HandleCurrentWeaponChanged(WeaponBase weapon)
    {
        if (weaponIcon != null)
        {
            weaponIcon.sprite = LoadWeaponIcon(weapon);
            weaponIcon.enabled = weaponIcon.sprite != null;
            weaponIcon.preserveAspect = true;
        }

        if (weaponHudRoot != null)
        {
            if (activeWeaponHud != null)
            {
                Destroy(activeWeaponHud.gameObject);
                activeWeaponHud = null;
                currentShotText = ResolveNamedText("CurrentShot");
                allShotText = ResolveNamedText("AllShot");
            }

            GameObject prefab = weapon != null && weapon.WeaponInfo != null && weapon.WeaponInfo.HudPrefab != null
                ? weapon.WeaponInfo.HudPrefab
                : defaultWeaponHudPrefab;
            if (prefab != null)
            {
                GameObject instance = Instantiate(prefab, weaponHudRoot, false);
                activeWeaponHud = instance.GetComponent<WeaponHudBinding>();
                if (activeWeaponHud != null)
                {
                    activeWeaponHud.Bind(LoadWeaponIcon(weapon));
                    ammoText = activeWeaponHud.AmmoText;
                    currentShotText = activeWeaponHud.CurrentShotText != null
                        ? activeWeaponHud.CurrentShotText
                        : ResolveNamedText("CurrentShot");
                    allShotText = activeWeaponHud.AllShotText != null
                        ? activeWeaponHud.AllShotText
                        : ResolveNamedText("AllShot");
                    ammoPips = activeWeaponHud.AmmoPips;
                    weaponIcon = activeWeaponHud.WeaponIcon;
                }
            }
        }

        RefreshWeaponAmmo();
    }

    private static Sprite LoadWeaponIcon(WeaponBase weapon)
    {
        if (weapon == null || weapon.WeaponInfo == null || weapon.WeaponInfo.ItemIcon == null)
        {
            return null;
        }

        return weapon.WeaponInfo.ItemIcon;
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

    private TMP_Text ResolveNamedText(string objectName)
    {
        Transform searchRoot = transform;
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            searchRoot = parentCanvas.transform;
        }

        TMP_Text[] texts = searchRoot.GetComponentsInChildren<TMP_Text>(true);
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

    private static Power FindPlayerPower()
    {
#if UNITY_2023_1_OR_NEWER
        return FindAnyObjectByType<Power>();
#else
        return FindObjectOfType<Power>();
#endif
    }
}
