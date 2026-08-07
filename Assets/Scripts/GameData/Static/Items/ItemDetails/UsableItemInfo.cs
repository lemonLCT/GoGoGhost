using UnityEngine;

[CreateAssetMenu(fileName = "UsableItemInfo", menuName = "GameData/UsableItemInfo")]
public class UsableItemInfo : ItemsBase
{
    [Header("使用规则")]
    [SerializeField] private bool consumeOnUse = true;

    [Header("效果列表")]
    [SerializeField] private ItemEffect[] effects;

    public bool ConsumeOnUse => consumeOnUse;
    public ItemEffect[] Effects => effects;

    public bool ApplyEffects(ItemUseContext context)
    {
        bool appliedAny = false;

        if (effects == null)
        {
            return false;
        }

        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i] != null && effects[i].Apply(context))
            {
                appliedAny = true;
            }
        }

        return appliedAny;
    }
}
