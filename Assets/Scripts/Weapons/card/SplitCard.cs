public sealed class SplitCard : WeaponCardPickup
{
    // 分裂卡让支持的武器一次生成多发弹丸，具体发射方向由武器实现。
    public override WeaponCardType CardType => WeaponCardType.Split;
}
