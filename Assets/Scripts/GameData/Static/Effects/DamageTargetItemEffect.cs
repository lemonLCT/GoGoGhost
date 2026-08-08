using UnityEngine;

[CreateAssetMenu(fileName = "DamageTargetItemEffect", menuName = "GameData/ItemEffects/DamageTarget")]
public sealed class DamageTargetItemEffect : ItemEffect
{
    [Header("伤害参数")]
    [SerializeField, Min(0f)] private float damage = 10f;

    public float Damage => damage;

    public override bool Apply(ItemUseContext context)
    {
        IDamageable damageable = context.TargetDamageable;
        if (damageable == null || !damageable.IsAlive)
        {
            return false;
        }

        damageable.TakeDamage(new DamageInfo(damage, context.User));
        return true;
    }
}
