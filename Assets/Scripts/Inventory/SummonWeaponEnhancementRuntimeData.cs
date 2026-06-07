using System;
using System.Collections.Generic;
using UnityEngine;

public enum SummonWeaponEnhancementAffixType
{
    ServantDamage,
    ServantHealth,
    ServantCount,
    ServantDuration
}

[Serializable]
public struct SummonWeaponEnhancementAffix
{
    [SerializeField] private SummonWeaponEnhancementAffixType affixType; // 召唤武器强化词条类型。
    [SerializeField] private float value;                                // 当前词条提供的数值。

    public SummonWeaponEnhancementAffixType AffixType => affixType;
    public float Value => value;

    public SummonWeaponEnhancementAffix(SummonWeaponEnhancementAffixType affixType, float value)
    {
        this.affixType = affixType;
        this.value = value;
    }
}

[Serializable]
public sealed class SummonWeaponEnhancementRuntimeData : InventoryRuntimeData
{
    [Header("强化等级")]
    [SerializeField, Min(0)] private int level; // 召唤武器当前强化等级。

    [Header("召唤强化词条")]
    [SerializeField] private List<SummonWeaponEnhancementAffix> affixes = new List<SummonWeaponEnhancementAffix>(); // 召唤武器强化词条列表。

    public override InventoryRuntimeDataKind Kind => InventoryRuntimeDataKind.SummonWeaponEnhancement;
    public int Level => level;
    public IReadOnlyList<SummonWeaponEnhancementAffix> Affixes => affixes;

    // 设置召唤武器强化等级。
    public void SetLevel(int level)
    {
        this.level = Mathf.Max(0, level);
    }

    // 添加召唤武器强化词条。
    public void AddAffix(SummonWeaponEnhancementAffix affix)
    {
        affixes.Add(affix);
    }
}
