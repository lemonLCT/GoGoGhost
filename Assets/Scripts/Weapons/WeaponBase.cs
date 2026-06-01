using UnityEngine;

[DisallowMultipleComponent]
public abstract class WeaponBase : MonoBehaviour, IWeapon
{
    [Header("Weapon")]
    [SerializeField] private WeaponInfo weaponInfo;
    [SerializeField] private string weaponName = "Weapon";
    [SerializeField] private FireMode fireMode = FireMode.SemiAuto;

    [Header("Charge")]
    [SerializeField, Min(0.01f)] private float maxCharge = 6f;
    [SerializeField, Min(0f)] private float currentCharge = 6f;
    [SerializeField, Min(0.01f)] private float chargePerShot = 1f;
    [SerializeField, Min(0f)] private float chargeDelay = 0.5f;
    [SerializeField, Min(0.01f)] private float chargePerSecond = 2f;
    [SerializeField] private bool chargeWhileFireHeld = false;

    [Header("Fire Rate")]
    [SerializeField, Min(0.01f)] private float shotsPerSecond = 4f;

    [Header("Recoil")]
    [SerializeField, Min(0f)] private float recoilImpulse = 0f;

    private bool isFireHeld;
    private bool hasFiredSincePressed;
    private float nextFireTime;
    private float nextChargeTime;
    private bool hasRecoilOriginPosition;
    private Vector3 recoilOriginPosition;
    private PlayerController cachedOwnerPlayer;
    private Transform cachedOwnerRoot;

    public event System.Action<Vector3> RecoilImpulseGenerated;

    public WeaponInfo WeaponInfo => weaponInfo;
    public string WeaponName => weaponInfo != null ? weaponInfo.WeaponName : weaponName;
    public FireMode FireMode => fireMode;
    public float CurrentCharge => currentCharge;
    public float MaxCharge => maxCharge;
    public float ChargePerShot => chargePerShot;
    public float ChargePercent => maxCharge <= 0f ? 0f : currentCharge / maxCharge;
    public int CurrentAmmoCount => GetAmmoCount(currentCharge);
    public int MaxAmmoCount => GetAmmoCount(maxCharge);
    public int AmmoCost => GetAmmoCount(chargePerShot);
    public bool IsCharging { get; private set; }
    public bool CanFire => Time.time >= nextFireTime && currentCharge >= chargePerShot;

    protected virtual void Awake()
    {
        currentCharge = Mathf.Clamp(currentCharge, 0f, maxCharge);
    }

    protected virtual void Update()
    {
        UpdateFireInputState();
        UpdateCharge();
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

        currentCharge = Mathf.Max(0f, currentCharge - chargePerShot);
        nextFireTime = Time.time + 1f / shotsPerSecond;
        nextChargeTime = Time.time + chargeDelay;
        IsCharging = false;

        FireShot();
        return true;
    }

    protected abstract void FireShot();

    protected void SetFireMode(FireMode mode)
    {
        fireMode = mode;
    }

    protected void ConfigureFireStats(
        float maxCharge,
        float currentCharge,
        float chargePerShot,
        float chargeDelay,
        float chargePerSecond,
        bool chargeWhileFireHeld,
        float shotsPerSecond)
    {
        this.maxCharge = Mathf.Max(0.01f, maxCharge);
        this.currentCharge = Mathf.Clamp(currentCharge, 0f, this.maxCharge);
        this.chargePerShot = Mathf.Max(0.01f, chargePerShot);
        this.chargeDelay = Mathf.Max(0f, chargeDelay);
        this.chargePerSecond = Mathf.Max(0.01f, chargePerSecond);
        this.chargeWhileFireHeld = chargeWhileFireHeld;
        this.shotsPerSecond = Mathf.Max(0.01f, shotsPerSecond);
    }

    protected void ConfigureRecoil(float impulse)
    {
        recoilImpulse = Mathf.Max(0f, impulse);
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

    protected virtual void OnChargeChanged(float normalizedCharge)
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

    private int GetAmmoCount(float chargeAmount)
    {
        if (chargePerShot <= 0f)
        {
            return Mathf.FloorToInt(Mathf.Max(0f, chargeAmount));
        }

        return Mathf.FloorToInt(Mathf.Max(0f, chargeAmount) / chargePerShot + 0.0001f);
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

    private void UpdateCharge()
    {
        if (currentCharge >= maxCharge)
        {
            currentCharge = maxCharge;
            IsCharging = false;
            return;
        }

        if (isFireHeld && !chargeWhileFireHeld)
        {
            IsCharging = false;
            return;
        }

        if (Time.time < nextChargeTime)
        {
            IsCharging = false;
            return;
        }

        IsCharging = true;
        float previousCharge = currentCharge;
        currentCharge = Mathf.Min(maxCharge, currentCharge + chargePerSecond * Time.deltaTime);

        if (!Mathf.Approximately(previousCharge, currentCharge))
        {
            OnChargeChanged(ChargePercent);
        }
    }
}
