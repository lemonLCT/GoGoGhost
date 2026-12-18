using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class Panel : BasePanel
{
    // 玩家 HUD 面板在 UIManager 中使用的面板键。
    public const string PanelKey = "PlayerPanel";
    // 兼容已有命名的玩家 HUD 面板键。
    public const string Panelname = PanelKey;

    [Header("武器显示")]
    // 当前武器图标显示对象。
    [SerializeField] private Image weaponIcon;
    // 当前武器唯一 ID 文本。
    [SerializeField] private TMP_Text weaponUidText;
    // 当前剩余弹药文本。
    [SerializeField] private TMP_Text currentAmmoText;
    // 当前武器弹药上限文本。
    [SerializeField] private TMP_Text maxAmmoText;
    // 弹药槽图标数组，用于显示弹药百分比。
    [SerializeField] private Image[] ammoPips;
    // 弹药槽可用状态颜色。
    [SerializeField] private Color ammoPipReadyColor = new Color(0.92f, 0.98f, 1f, 0.95f);
    // 弹药槽空状态颜色。
    [SerializeField] private Color ammoPipEmptyColor = new Color(0.92f, 0.98f, 1f, 0.22f);

    [Header("血条显示")]
    // 玩家血量百分比滑条。
    [SerializeField] private Slider healthSlider;
    // 玩家血量数值文本。
    [SerializeField] private TMP_Text healthText;
    // 血量变化是否平滑过渡。
    [SerializeField] private bool smoothHealthChange = true;
    // 血条从当前显示值过渡到目标值的时间。
    [SerializeField, Min(0.01f)] private float healthChangeDuration = 0.18f;

    // 玩家 HUD 的数据整合与事件分发对象。
    private PlayerPresenter playerPresenter;
    private TMP_Text killCountText;

    // 当前武器唯一 ID，供外部只读查询。
    public string CurrentWeaponUid => playerPresenter != null ? playerPresenter.WeaponViewModel.WeaponUid : string.Empty;

    // 初始化 UI 引用、血条配置和 presenter。
    private void Awake()
    {
        ResolveReferences();
        ConfigureHealthSlider();
        CreatePresenter();
    }

    // 面板启用时订阅 presenter 事件并刷新一次 UI。
    private void OnEnable()
    {
        CreatePresenter();
        SubscribePresenterEvents();
        playerPresenter.Bind();
    }

    // 面板禁用时解绑 presenter 事件，避免重复订阅。
    private void OnDisable()
    {
        if (playerPresenter == null)
        {
            return;
        }

        UnsubscribePresenterEvents();
        playerPresenter.Unbind();
    }

    // 每帧末尾驱动 presenter 检查血量显示变化。
    private void LateUpdate()
    {
        if (playerPresenter != null)
        {
            playerPresenter.Tick(Time.deltaTime);
        }
    }

    // 打开玩家 HUD 面板，并让 presenter 立即同步当前数据。
    public override void OpenPanel(string panelName)
    {
        bool wasActive = gameObject.activeSelf;
        base.OpenPanel(panelName);

        if (wasActive && playerPresenter != null)
        {
            playerPresenter.RefreshNow();
        }
    }

    // 关闭玩家 HUD 面板；保留实例以适配 UIManager 缓存逻辑。
    public override void ClosePanel(string panelName)
    {
        gameObject.SetActive(false);
    }

    // 使用默认面板键打开玩家 HUD。
    public void OpenPanel()
    {
        OpenPanel(PanelKey);
    }

    // 使用默认面板键关闭玩家 HUD。
    public void ClosePanel()
    {
        ClosePanel(PanelKey);
    }

    // 立即刷新血量显示，不等待平滑过渡。
    public void RefreshHealthNow()
    {
        if (playerPresenter != null)
        {
            playerPresenter.RefreshHealthNow();
        }
    }

    // 懒创建 presenter，避免 OnEnable 早于 Awake 时没有数据源。
    private void CreatePresenter()
    {
        if (playerPresenter != null)
        {
            return;
        }

        playerPresenter = new PlayerPresenter(
            null,
            null,
            true,
            true,
            smoothHealthChange,
            healthChangeDuration);
    }

    // 订阅 presenter 的 ViewModel 变化事件。
    private void SubscribePresenterEvents()
    {
        playerPresenter.WeaponViewModelChanged -= UpdateWeaponUI;
        playerPresenter.HealthViewModelChanged -= UpdateHealthUI;
        playerPresenter.KillCountChanged -= UpdateKillCount;
        playerPresenter.WeaponViewModelChanged += UpdateWeaponUI;
        playerPresenter.HealthViewModelChanged += UpdateHealthUI;
        playerPresenter.KillCountChanged += UpdateKillCount;
    }

    // 取消订阅 presenter 的 ViewModel 变化事件。
    private void UnsubscribePresenterEvents()
    {
        playerPresenter.WeaponViewModelChanged -= UpdateWeaponUI;
        playerPresenter.HealthViewModelChanged -= UpdateHealthUI;
        playerPresenter.KillCountChanged -= UpdateKillCount;
    }

    private void UpdateKillCount(int count)
    {
        if (killCountText != null) killCountText.text = $"击杀 {count}";
    }

    // 根据武器 ViewModel 更新图标、ID、弹药文本和弹药槽。
    private void UpdateWeaponUI()
    {
        PlayerPanelWeaponViewModel weaponViewModel = playerPresenter.WeaponViewModel;

        if (weaponIcon != null)
        {
            weaponIcon.sprite = weaponViewModel.WeaponIcon;
            weaponIcon.enabled = weaponIcon.sprite != null;
        }

        if (weaponUidText != null)
        {
            weaponUidText.text = weaponViewModel.WeaponUid;
        }

        if (currentAmmoText != null)
        {
            currentAmmoText.text = weaponViewModel.CurrentAmmo.ToString();
        }

        if (maxAmmoText != null)
        {
            maxAmmoText.text = "/" + weaponViewModel.MaxAmmo;
        }

        RefreshAmmoPips(weaponViewModel.AmmoPercent);
    }

    // 根据血量 ViewModel 更新血条和血量文本。
    private void UpdateHealthUI()
    {
        PlayerPanelHealthViewModel healthViewModel = playerPresenter.HealthViewModel;

        if (healthSlider != null)
        {
            healthSlider.SetValueWithoutNotify(healthViewModel.HealthPercent);
        }

        if (healthText != null)
        {
            healthText.text = healthViewModel.CurrentHealthText + "/" + healthViewModel.MaxHealthText;
        }
    }

    // 根据弹药百分比刷新每个弹药槽的颜色。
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

    // 自动查找未在 Inspector 中绑定的 UI 控件引用。
    private void ResolveReferences()
    {
        killCountText = FindChild<TMP_Text>("KillNums");
        weaponIcon = weaponIcon != null ? weaponIcon : FindChild<Image>("WeaponIcon");
        currentAmmoText = currentAmmoText != null ? currentAmmoText : FindChild<TMP_Text>("CurrentShot");
        maxAmmoText = maxAmmoText != null ? maxAmmoText : FindChild<TMP_Text>("AllShot");
        weaponUidText = weaponUidText != null ? weaponUidText : FindChild<TMP_Text>("WeaponUidText");
        healthSlider = healthSlider != null ? healthSlider : FindChild<Slider>("HealthSlider");
        healthText = healthText != null ? healthText : FindChild<TMP_Text>("HealthText");

        if (ammoPips == null || ammoPips.Length == 0)
        {
            ammoPips = FindAmmoPips();
        }
    }

    // 初始化血条 Slider 的取值范围。
    private void ConfigureHealthSlider()
    {
        if (healthSlider == null)
        {
            return;
        }

        healthSlider.minValue = 0f;
        healthSlider.maxValue = 1f;
        healthSlider.wholeNumbers = false;
    }

    // 按子物体名称查找指定类型的 UI 组件。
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

    // 查找并按名称排序所有弹药槽图标。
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
