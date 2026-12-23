using UnityEngine;

[CreateAssetMenu(fileName = "PowerCard", menuName = "GoGoGhost/Weapon Cards/Power")]
public sealed class PowerCard : WeaponCard
{
    [SerializeField, Min(0f)] private float damageBonus = 0.1f;

    public override WeaponCardType CardType => WeaponCardType.Power;

    public override float ModifyDamage(float baseDamage)
    {
        return baseDamage * (1f + damageBonus);
    }
}
