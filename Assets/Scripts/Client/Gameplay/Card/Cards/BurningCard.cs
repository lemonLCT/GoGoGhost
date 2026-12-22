using UnityEngine;

[CreateAssetMenu(fileName = "BurningCard", menuName = "GoGoGhost/Weapon Cards/Burning")]
public sealed class BurningCard : WeaponCard
{
    [SerializeField] private Bullet bulletPrefab;

    public override WeaponCardType CardType => WeaponCardType.Burning;

    public override void ModifyShotContext(WeaponCardShotContext shotContext)
    {
        if (shotContext != null)
        {
            shotContext.SetBulletPrefab(bulletPrefab);
        }
    }
}
