using UnityEngine;

[CreateAssetMenu(fileName = "UrgencyCard", menuName = "GoGoGhost/Weapon Cards/Urgency")]
public sealed class UrgencyCard : WeaponCard
{
    [SerializeField, Min(0f)] private float fireRateBonus = 0.1f;

    public override WeaponCardType CardType => WeaponCardType.Urgency;

    public override float ModifyShotsPerSecond(float baseShotsPerSecond)
    {
        return baseShotsPerSecond * (1f + fireRateBonus);
    }
}
