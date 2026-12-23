using UnityEngine;

[CreateAssetMenu(fileName = "SplitCard", menuName = "GoGoGhost/Weapon Cards/Split")]
public sealed class SplitCard : WeaponCard
{
    [SerializeField, Min(1)] private int projectileCount = 3;
    [SerializeField, Min(0f)] private float angleStep = 8f;

    public override WeaponCardType CardType => WeaponCardType.Split;

    public override void ModifyShotContext(WeaponCardShotContext shotContext)
    {
        if (shotContext == null)
        {
            return;
        }

        shotContext.SetHorizontalSpread(projectileCount, angleStep);
    }
}
