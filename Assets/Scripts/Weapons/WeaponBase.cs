using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public abstract class WeaponBase : MonoBehaviour, IWeapon
{
    [Header("武器")]
    [SerializeField] private WeaponInfo weaponInfo;
    [SerializeField] private string weaponName = "Weapon";
    [SerializeField] private FireMode fireMode = FireMode.SemiAuto;

    [Header("弹药")]
    [SerializeField, FormerlySerializedAs("maxCharge"), Min(1)] private int maxAmmo = 6;
    [SerializeField, FormerlySerializedAs("currentCharge"), Min(0)] private int currentAmmo = 6;
    [SerializeField, FormerlySerializedAs("chargePerShot"), Min(1)] private int ammoPerShot = 1;
    [SerializeField, FormerlySerializedAs("chargeDelay"), Min(0f)] private float reloadDuration = 0.5f;

    [Header("射速")]
    [SerializeField, Min(0.01f)] private float shotsPerSecond = 4f;

    [Header("后坐力")]
    [SerializeField, Min(0f)] private float recoilImpulse = 0f;

    private bool isFireHeld;
    private bool hasFiredSincePressed;
    private float nextFireTime;
    private float reloadCompleteTime;
    private bool hasConfiguredAmmoStats;
    private bool hasRecoilOriginPosition;
    private Vector3 recoilOriginPosition;
    private PlayerController cachedOwnerPlayer;
    private Transform cachedOwnerRoot;

    public event System.Action<Vector3> RecoilImpulseGenerated;

    public WeaponInfo WeaponInfo => weaponInfo;
    public string WeaponName => weaponInfo != null ? weaponInfo.WeaponName : weaponName;
    public FireMode FireMode => fireMode;
    public int CurrentAmmoCount => currentAmmo;
    public int MaxAmmoCount => maxAmmo;
    public int AmmoCost => ammoPerShot;
    public float AmmoPercent => maxAmmo <= 0 ? 0f : (float)currentAmmo / maxAmmo;
    public bool IsReloading { get; private set; }
    public float CurrentCharge => currentAmmo;
    public float MaxCharge => maxAmmo;
    public float ChargePerShot => ammoPerShot;
    public float ChargePercent => AmmoPercent;
    public bool IsCharging => IsReloading;
    public bool CanFire => !IsReloading && Time.time >= nextFireTime && currentAmmo >= ammoPerShot;

    protected virtual void Awake()
    {
        currentAmmo = Mathf.Clamp(currentAmmo, 0, maxAmmo);
    }

    protected virtual void Update()
    {
        UpdateFireInputState();
        UpdateReload();
    }

    public void StartFire()
    {
        isFireHeld = true;

        if (fireMode == FireMode.SemiAuto)
        {
            TryFire();
            hasFiredSincePressed = true;
        }
    }

    public void StopFire()
    {
        isFireHeld = false;
        hasFiredSincePressed = false;
    }

    public void SetRecoilOriginPosition(Vector3 position)
    {
        recoilOriginPosition = position;
        hasRecoilOriginPosition = true;
    }

    public void RefreshRuntimeStats()
    {
        OnRuntimeStatsChanged();
    }

    public bool TryFire()
    {
        if (!CanFire)
        {
            return false;
        }

        currentAmmo = Mathf.Max(0, currentAmmo - ammoPerShot);
        nextFireTime = Time.time + 1f / shotsPerSecond;
        OnAmmoChanged(AmmoPercent);

        FireShot();
        if (currentAmmo < ammoPerShot)
        {
            StartReload();
        }

        return true;
    }

    protected abstract void FireShot();

    protected void SetFireMode(FireMode mode)
    {
        fireMode = weaponInfo != null ? weaponInfo.FireMode : mode;
    }

    protected void ConfigureFireStats(
        int maxAmmo,
        int currentAmmo,
        int ammoPerShot,
        float reloadDuration,
        float shotsPerSecond)
    {
        int configuredMaxAmmo = weaponInfo != null && weaponInfo.AmmoCapacity > 0 ? weaponInfo.AmmoCapacity : maxAmmo;
        int configuredAmmoPerShot = weaponInfo != null && weaponInfo.AmmoCost > 0 ? weaponInfo.AmmoCost : ammoPerShot;
        int configuredCurrentAmmo = weaponInfo != null && weaponInfo.AmmoCapacity > 0 ? configuredMaxAmmo : currentAmmo;

        this.maxAmmo = Mathf.Max(1, configuredMaxAmmo);
        this.ammoPerShot = Mathf.Clamp(configuredAmmoPerShot, 1, this.maxAmmo);
        this.reloadDuration = Mathf.Max(0f, reloadDuration);
        this.shotsPerSecond = Mathf.Max(0.01f, shotsPerSecond);

        if (!hasConfiguredAmmoStats)
        {
            this.currentAmmo = Mathf.Clamp(configuredCurrentAmmo, 0, this.maxAmmo);
            hasConfiguredAmmoStats = true;
        }
        else
        {
            this.currentAmmo = Mathf.Clamp(this.currentAmmo, 0, this.maxAmmo);
        }

        if (this.currentAmmo >= this.ammoPerShot)
        {
            IsReloading = false;
        }
    }

    protected void ConfigureRecoil(float impulse)
    {
        recoilImpulse = Mathf.Max(0f, impulse);
    }

    protected float GetConfiguredDamage(float fallbackDamage)
    {
        return weaponInfo != null ? weaponInfo.Damage : fallbackDamage;
    }

    protected float GetConfiguredShotsPerSecond(float fallbackShotsPerSecond)
    {
        return weaponInfo != null && weaponInfo.ShotsPerSecond > 0f
            ? weaponInfo.ShotsPerSecond
            : fallbackShotsPerSecond;
    }

    protected float ApplyOwnerDamageMultiplier(float baseDamage)
    {
        return Mathf.Max(0f, baseDamage) * GetOwnerDamageMultiplier();
    }

    protected float ApplyOwnerFireRateMultiplier(float baseShotsPerSecond)
    {
        return Mathf.Max(0.01f, baseShotsPerSecond) * GetOwnerFireRateMultiplier();
    }

    protected Vector3 GetRecoilOriginPosition(Vector3 fallbackPosition)
    {
        return hasRecoilOriginPosition ? recoilOriginPosition : fallbackPosition;
    }

    protected void NotifyRecoilImpulse(
        Vector3 fireDirection,
        Vector3 fallbackDirection = default(Vector3),
        Vector3 secondaryFallbackDirection = default(Vector3))
    {
        if (recoilImpulse <= 0f)
        {
            return;
        }

        Vector3 recoilDirection = ResolveRecoilDirection(fireDirection, fallbackDirection, secondaryFallbackDirection);
        Vector3 recoilVector = -recoilDirection * recoilImpulse;
        RecoilImpulseGenerated?.Invoke(recoilVector);
    }

    private Vector3 ResolveRecoilDirection(Vector3 fireDirection, Vector3 fallbackDirection, Vector3 secondaryFallbackDirection)
    {
        if (fireDirection.sqrMagnitude > 0.0001f)
        {
            return fireDirection.normalized;
        }

        if (fallbackDirection.sqrMagnitude > 0.0001f)
        {
            return fallbackDirection.normalized;
        }

        if (secondaryFallbackDirection.sqrMagnitude > 0.0001f)
        {
            return secondaryFallbackDirection.normalized;
        }

        return transform.forward;
    }

    protected virtual void OnAmmoChanged(float normalizedAmmo)
    {
    }

    protected virtual void OnRuntimeStatsChanged()
    {
    }

    private float GetOwnerDamageMultiplier()
    {
        PlayerController ownerPlayer = ResolveOwnerPlayer();
        return ownerPlayer != null ? ownerPlayer.OutgoingDamageMultiplier : 1f;
    }

    private float GetOwnerFireRateMultiplier()
    {
        PlayerController ownerPlayer = ResolveOwnerPlayer();
        return ownerPlayer != null ? ownerPlayer.WeaponFireRateMultiplier : 1f;
    }

    private PlayerController ResolveOwnerPlayer()
    {
        Transform currentRoot = transform.root;
        if (cachedOwnerPlayer != null && cachedOwnerRoot == currentRoot)
        {
            return cachedOwnerPlayer;
        }

        cachedOwnerRoot = currentRoot;
        cachedOwnerPlayer = GetComponentInParent<PlayerController>();
        return cachedOwnerPlayer;
    }

    private void UpdateFireInputState()
    {
        if (!isFireHeld)
        {
            return;
        }

        if (fireMode == FireMode.FullAuto)
        {
            TryFire();
            return;
        }

        if (!hasFiredSincePressed)
        {
            TryFire();
            hasFiredSincePressed = true;
        }
    }

    private void StartReload()
    {
        if (IsReloading)
        {
            return;
        }

        IsReloading = true;
        reloadCompleteTime = Time.time + reloadDuration;
    }

    private void UpdateReload()
    {
        if (!IsReloading || Time.time < reloadCompleteTime)
        {
            return;
        }

        currentAmmo = maxAmmo;
        IsReloading = false;
        OnAmmoChanged(AmmoPercent);
    }
}
