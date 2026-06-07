using UnityEngine;

[CreateAssetMenu(fileName = "HealItemEffect", menuName = "GameData/ItemEffects/Heal")]
public sealed class HealItemEffect : ItemEffect
{
    [Header("治疗参数")]
    [SerializeField, Min(0f)] private float amount = 20f;

    public float Amount => amount;

    public override bool Apply(ItemUseContext context)
    {
        PlayerController player = context.UserPlayer;
        if (player == null)
        {
            return false;
        }

        return player.RestoreHealth(amount);
    }
}
