public sealed class UrgencyCard : WeaponCardPickup
{
    // 急迫卡提供 10% 攻速增益，具体倍率由武器卡槽统一计算。
    public override WeaponCardType CardType => WeaponCardType.Urgency;
}
