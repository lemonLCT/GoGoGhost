using System;
using System.Collections.Generic;
using UnityEngine;

public enum WeaponEnhancementAffixType
{
    Damage,
    FireRate,
    ProjectileCount,
    AmmoCapacity
}

[Serializable]
public struct WeaponEnhancementAffix
{
    [SerializeField] private WeaponEnhancementAffixType affixType; // 普通武器强化词条类型。
    [SerializeField] private float value;                          // 当前词条提供的数值。

    public WeaponEnhancementAffixType AffixType => affixType;
    public float Value => value;

    public WeaponEnhancementAffix(WeaponEnhancementAffixType affixType, float value)
    {
        this.affixType = affixType;
        this.value = value;
    }
}

[Serializable]
public sealed class WeaponEnhancementRuntimeData : InventoryRuntimeData
{
    [Header("强化等级")]
    [SerializeField, Min(0)] private int level; // 普通武器当前强化等级。

    [Header("强化词条")]
    [SerializeField] private List<WeaponEnhancementAffix> affixes = new List<WeaponEnhancementAffix>(); // 普通武器强化词条列表。

    public override InventoryRuntimeDataKind Kind => InventoryRuntimeDataKind.WeaponEnhancement;
    public int Level => level;
    public IReadOnlyList<WeaponEnhancementAffix> Affixes => affixes;

    // 设置普通武器强化等级。
    public void SetLevel(int level)
    {
        this.level = Mathf.Max(0, level);
    }

    // 添加普通武器强化词条。
    public void AddAffix(WeaponEnhancementAffix affix)
    {
        affixes.Add(affix);
    }
}
