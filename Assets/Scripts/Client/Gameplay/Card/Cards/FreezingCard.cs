using UnityEngine;

[CreateAssetMenu(fileName = "FreezingCard", menuName = "GoGoGhost/Weapon Cards/Freezing")]
public sealed class FreezingCard : WeaponCard
{
    [SerializeField] private Bullet bulletPrefab;

    public override WeaponCardType CardType => WeaponCardType.Freezing;

    public override void ModifyShotContext(WeaponCardShotContext shotContext)
    {
        if (shotContext != null)
        {
            shotContext.SetBulletPrefab(bulletPrefab);
        }
    }
}
