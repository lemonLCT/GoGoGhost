public interface IWeapon
{
    string WeaponName { get; }
    FireMode FireMode { get; }
    float CurrentCharge { get; }
    float MaxCharge { get; }
    float ChargePercent { get; }
    bool IsCharging { get; }
    bool CanFire { get; }

    void StartFire();
    void StopFire();
    bool TryFire();
}
