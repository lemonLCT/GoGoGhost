public interface IWeapon
{
    string WeaponName { get; }
    FireMode FireMode { get; }
    int CurrentAmmoCount { get; }
    int MaxAmmoCount { get; }
    int AmmoCost { get; }
    float AmmoPercent { get; }
    bool IsReloading { get; }
    float CurrentCharge { get; }
    float MaxCharge { get; }
    float ChargePercent { get; }
    bool IsCharging { get; }
    bool CanFire { get; }

    void StartFire();
    void StopFire();
    bool TryFire();
}
