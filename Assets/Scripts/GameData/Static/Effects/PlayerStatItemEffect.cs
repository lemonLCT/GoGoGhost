using UnityEngine;

public enum PlayerStatItemEffectType
{
    MaxHealth,
    Armor,
    MagicResist,
    OutgoingDamageMultiplier,
    WeaponFireRateMultiplier,
    MoveSpeedMultiplier
}

[CreateAssetMenu(fileName = "PlayerStatItemEffect", menuName = "GameData/ItemEffects/PlayerStat")]
public sealed class PlayerStatItemEffect : ItemEffect
{
    [Header("属性参数")]
    [SerializeField] private PlayerStatItemEffectType effectType = PlayerStatItemEffectType.MaxHealth;
    [SerializeField] private float amount = 1f;
    [SerializeField] private bool healAddedMaxHealth = true;

    public PlayerStatItemEffectType EffectType => effectType;
    public float Amount => amount;
    public bool HealAddedMaxHealth => healAddedMaxHealth;

    public override bool Apply(ItemUseContext context)
    {
        PlayerController player = context.UserPlayer;
        if (player == null)
        {
            return false;
        }

        switch (effectType)
        {
            case PlayerStatItemEffectType.MaxHealth:
                player.AddMaxHealth(amount, healAddedMaxHealth);
                break;
            case PlayerStatItemEffectType.Armor:
                player.AddArmor(amount);
                break;
            case PlayerStatItemEffectType.MagicResist:
                player.AddMagicResist(amount);
                break;
            case PlayerStatItemEffectType.OutgoingDamageMultiplier:
                player.AddOutgoingDamageMultiplier(amount);
                break;
            case PlayerStatItemEffectType.WeaponFireRateMultiplier:
                player.AddWeaponFireRateMultiplier(amount);
                break;
            case PlayerStatItemEffectType.MoveSpeedMultiplier:
                player.AddMoveSpeedMultiplier(amount);
                break;
        }

        return true;
    }
}
