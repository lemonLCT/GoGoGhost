public static class InventoryRuntimeDataFactory
{
    // 根据静态物品信息创建槽位需要保存的动态数据。
    public static InventoryRuntimeData Create(ItemsBase itemInfo)
    {
        if (itemInfo is WeaponInfo weaponInfo)
        {
            return weaponInfo.WeaponKind == WeaponKind.Summon
                ? new SummonWeaponEnhancementRuntimeData()
                : new WeaponEnhancementRuntimeData();
        }

        return null;
    }
}
