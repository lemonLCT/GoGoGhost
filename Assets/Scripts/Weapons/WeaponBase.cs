using UnityEngine;

[DisallowMultipleComponent]
public abstract class WeaponBase : MonoBehaviour, IWeapon
{
    [Header("Weapon")]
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

    private bool isFireHeld;
    private bool hasFiredSincePressed;
    private float nextFireTime;
    private float nextChargeTime;

    public string WeaponName => weaponName;
    public FireMode FireMode => fireMode;
    public float CurrentCharge => currentCharge;
    public float MaxCharge => maxCharge;
    public float ChargePercent => maxCharge <= 0f ? 0f : currentCharge / maxCharge;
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

    protected virtual void OnChargeChanged(float normalizedCharge)
    {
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
