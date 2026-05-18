public sealed class PowerCard : WeaponCardPickup
{
    // 力量卡提供 10% 伤害增益，具体倍率由武器卡槽统一计算。
    public override WeaponCardType CardType => WeaponCardType.Power;
}
