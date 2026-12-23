using System;
using UnityEngine;

public class PlayerPresenter
{
    // 绑定时是否自动查找玩家控制器。
    private readonly bool findPlayerOnBind;
    // 绑定时是否自动查找玩家武器控制器。
    private readonly bool findPlayerWeaponControllerOnBind;
    // 玩家血量 UI 是否使用平滑过渡。
    private readonly bool smoothHealthChange;
    // 玩家血量 UI 平滑过渡所需时间。
    private readonly float healthChangeDuration;

    // 玩家数据来源，用于读取当前生命值和最大生命值。
    private PlayerController player;
    // 玩家武器数据来源，用于监听武器切换事件。
    private PlayerWeaponController playerWeaponController;
    // 当前已订阅弹药变化事件的武器。
    private WeaponBase currentWeapon;
    // 当前 presenter 是否已经订阅玩家武器切换事件。
    private bool isBound;
    // 当前显示在 UI 上的血量值，用于平滑过渡。
    private float displayedHealth;
    // 上一次发送到 UI 的当前血量文本值。
    private int lastCurrentHealthText = int.MinValue;
    // 上一次发送到 UI 的最大血量文本值。
    private int lastMaxHealthText = int.MinValue;
    // 上一次发送到 UI 的血量百分比。
    private float lastHealthPercent = -1f;

    // 武器 UI 使用的只读 ViewModel 数据。
    private readonly PlayerPanelWeaponViewModel weaponViewModel = new PlayerPanelWeaponViewModel();
    // 血量 UI 使用的只读 ViewModel 数据。
    private readonly PlayerPanelHealthViewModel healthViewModel = new PlayerPanelHealthViewModel();

    // 武器 ViewModel 变化时通知 Panel 刷新武器 UI。
    public event Action WeaponViewModelChanged;
    // 血量 ViewModel 变化时通知 Panel 刷新血量 UI。
    public event Action HealthViewModelChanged;
    public event Action<int> KillCountChanged;
    // 兼容旧事件命名的武器 ViewModel 变化通知。
    public event Action<PlayerPanelWeaponViewModel> OnPlayerPanelWeaponViewModelChanged;

    // 当前武器 UI ViewModel。
    public PlayerPanelWeaponViewModel WeaponViewModel => weaponViewModel;
    // 当前血量 UI ViewModel。
    public PlayerPanelHealthViewModel HealthViewModel => healthViewModel;

    // 创建玩家 HUD presenter，并保存外部指定或后续自动查找的数据源配置。
    public PlayerPresenter(
        PlayerController player = null,
        PlayerWeaponController playerWeaponController = null,
        bool findPlayerOnBind = true,
        bool findPlayerWeaponControllerOnBind = true,
        bool smoothHealthChange = true,
        float healthChangeDuration = 0.18f)
    {
        this.player = player;
        this.playerWeaponController = playerWeaponController;
        this.findPlayerOnBind = findPlayerOnBind;
        this.findPlayerWeaponControllerOnBind = findPlayerWeaponControllerOnBind;
        this.smoothHealthChange = smoothHealthChange;
        this.healthChangeDuration = Mathf.Max(0.01f, healthChangeDuration);
    }

    // 绑定玩家、武器控制器和当前武器事件，并立即推送一次初始 ViewModel。
    public void Bind()
    {
        ResolveReferences();
        if (player != null)
        {
            player.KillCountChanged -= OnKillCountChanged;
            player.KillCountChanged += OnKillCountChanged;
        }
        OnKillCountChanged(player != null ? player.KillCount : 0);

        if (!isBound && playerWeaponController != null)
        {
            playerWeaponController.CurrentWeaponChanged += OnWeaponChanged;
            isBound = true;
        }

        OnWeaponChanged(playerWeaponController != null ? playerWeaponController.CurrentWeapon : null);
        RefreshHealth(true, 0f);
    }

    // 解绑玩家武器切换事件和当前武器弹药事件。
    public void Unbind()
    {
        if (player != null) player.KillCountChanged -= OnKillCountChanged;
        if (playerWeaponController != null && isBound)
        {
            playerWeaponController.CurrentWeaponChanged -= OnWeaponChanged;
        }

        isBound = false;
        UnsubscribeWeaponAmmo();
    }

    // 驱动需要逐帧检测的显示逻辑，目前用于血量平滑变化。
    public void Tick(float deltaTime)
    {
        RefreshHealth(false, deltaTime);
    }

    private void OnKillCountChanged(int count)
    {
        KillCountChanged?.Invoke(count);
    }

    public void RefreshNow()
    {
        OnKillCountChanged(player != null ? player.KillCount : 0);
        RefreshWeaponViewModel();
        RefreshHealth(true, 0f);
    }

    // 立即刷新血量 ViewModel。
    public void RefreshHealthNow()
    {
        RefreshHealth(true, 0f);
    }

    // 计算任意可受伤对象的血量百分比。
    public static float CalculateHealthPercent(IDamageable damageable)
    {
        if (damageable == null || damageable.MaxHealth <= 0f)
        {
            return 0f;
        }

        return Mathf.Clamp01(damageable.CurrentHealth / damageable.MaxHealth);
    }

    // 查找未从构造函数传入的玩家和武器控制器。
    private void ResolveReferences()
    {
        if (player == null && findPlayerOnBind)
        {
            player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        }

        if (playerWeaponController == null && findPlayerWeaponControllerOnBind)
        {
            playerWeaponController = UnityEngine.Object.FindAnyObjectByType<PlayerWeaponController>();
        }
    }

    // 响应玩家当前武器变化，切换弹药事件订阅并刷新武器 ViewModel。
    private void OnWeaponChanged(WeaponBase weapon)
    {
        if (currentWeapon != weapon)
        {
            UnsubscribeWeaponAmmo();
            currentWeapon = weapon;

            if (currentWeapon != null)
            {
                currentWeapon.AmmoChanged += OnWeaponAmmoChanged;
            }
        }

        RefreshWeaponViewModel();
    }

    // 响应当前武器弹药变化，刷新武器 ViewModel。
    private void OnWeaponAmmoChanged(WeaponBase weapon)
    {
        RefreshWeaponViewModel();
    }

    // 取消订阅当前武器的弹药变化事件。
    private void UnsubscribeWeaponAmmo()
    {
        if (currentWeapon == null)
        {
            return;
        }

        currentWeapon.AmmoChanged -= OnWeaponAmmoChanged;
        currentWeapon = null;
    }

    // 汇总当前武器的图标、ID、弹药数量和弹药百分比。
    private void RefreshWeaponViewModel()
    {
        WeaponInfo weaponInfo = currentWeapon != null ? currentWeapon.WeaponInfo : null;

        weaponViewModel.WeaponIcon = weaponInfo != null ? weaponInfo.Icon : null;
        weaponViewModel.WeaponUid = weaponInfo != null ? weaponInfo.ItemID : string.Empty;
        weaponViewModel.CurrentAmmo = currentWeapon != null ? currentWeapon.CurrentAmmoCount : 0;
        weaponViewModel.MaxAmmo = ResolveMaxAmmo(weaponInfo);
        weaponViewModel.AmmoPercent = currentWeapon != null ? currentWeapon.AmmoPercent : 0f;

        WeaponViewModelChanged?.Invoke();
        OnPlayerPanelWeaponViewModelChanged?.Invoke(weaponViewModel);
    }

    // 优先使用 WeaponInfo 的弹药容量，缺失时回退到武器运行时弹药上限。
    private int ResolveMaxAmmo(WeaponInfo weaponInfo)
    {
        if (weaponInfo != null && weaponInfo.AmmoCapacity > 0)
        {
            return weaponInfo.AmmoCapacity;
        }

        return currentWeapon != null ? currentWeapon.MaxAmmoCount : 0;
    }

    // 计算玩家血量显示值、血量百分比和血量文本，并在变化时通知 Panel。
    private void RefreshHealth(bool immediate, float deltaTime)
    {
        float targetHealth = player != null ? player.CurrentHealth : 0f;
        float targetMaxHealth = player != null ? player.MaxHealth : 0f;

        if (immediate || !smoothHealthChange)
        {
            displayedHealth = targetHealth;
        }
        else
        {
            float changeSpeed = targetMaxHealth / healthChangeDuration;
            displayedHealth = Mathf.MoveTowards(displayedHealth, targetHealth, changeSpeed * deltaTime);
        }

        float healthPercent = targetMaxHealth > 0f ? Mathf.Clamp01(displayedHealth / targetMaxHealth) : 0f;
        int currentHealthText = Mathf.CeilToInt(displayedHealth);
        int maxHealthText = Mathf.CeilToInt(targetMaxHealth);

        if (lastCurrentHealthText == currentHealthText
            && lastMaxHealthText == maxHealthText
            && Mathf.Approximately(lastHealthPercent, healthPercent))
        {
            return;
        }

        lastCurrentHealthText = currentHealthText;
        lastMaxHealthText = maxHealthText;
        lastHealthPercent = healthPercent;

        healthViewModel.CurrentHealth = displayedHealth;
        healthViewModel.MaxHealth = targetMaxHealth;
        healthViewModel.HealthPercent = healthPercent;
        healthViewModel.CurrentHealthText = currentHealthText;
        healthViewModel.MaxHealthText = maxHealthText;

        HealthViewModelChanged?.Invoke();
    }
}

public class PlayerPanelWeaponViewModel
{
    // 当前武器图标。
    public Sprite WeaponIcon { get; set; }
    // 当前武器唯一 ID。
    public string WeaponUid { get; set; }
    // 当前剩余弹药数量。
    public int CurrentAmmo { get; set; }
    // 当前武器弹药上限。
    public int MaxAmmo { get; set; }
    // 当前弹药百分比，供弹药槽 UI 使用。
    public float AmmoPercent { get; set; }
}

public class PlayerPanelHealthViewModel
{
    // 当前用于显示的玩家血量。
    public float CurrentHealth { get; set; }
    // 当前玩家最大血量。
    public float MaxHealth { get; set; }
    // 当前血量百分比，供 Slider 使用。
    public float HealthPercent { get; set; }
    // 当前血量文本数值。
    public int CurrentHealthText { get; set; }
    // 最大血量文本数值。
    public int MaxHealthText { get; set; }
}
