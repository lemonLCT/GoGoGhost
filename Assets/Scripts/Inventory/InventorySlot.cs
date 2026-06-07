using System;
using UnityEngine;

[Serializable]
public sealed class InventorySlot
{
    [Header("物品信息")]
    [SerializeField] private ItemsBase itemInfo; // 当前槽位持有的静态物品数据。
    [SerializeField, Min(0)] private int quantity; // 当前槽位内的物品数量。

    [Header("动态数据")]
    [SerializeField] private InventoryRuntimeDataKind runtimeDataKind; // 槽位动态数据类型。
    [SerializeField] private WeaponEnhancementRuntimeData weaponEnhancementData; // 普通武器强化运行时数据。
    [SerializeField] private SummonWeaponEnhancementRuntimeData summonWeaponEnhancementData; // 召唤武器强化运行时数据。

    public ItemsBase ItemInfo => itemInfo;
    public int Quantity => quantity;
    public InventoryRuntimeDataKind RuntimeDataKind => runtimeDataKind;
    public InventoryRuntimeData RuntimeData => GetRuntimeData();
    public bool IsEmpty => itemInfo == null || quantity <= 0;
    public int MaxStackSize => itemInfo != null ? Mathf.Max(1, itemInfo.MaxStackSize) : 0;
    public int FreeStackSpace => Mathf.Max(0, MaxStackSize - quantity);

    public static InventorySlot Create(ItemsBase itemInfo, int requestedQuantity, out int acceptedQuantity)
    {
        InventorySlot slot = new InventorySlot();
        int maxStackSize = itemInfo != null ? Mathf.Max(1, itemInfo.MaxStackSize) : 0;
        acceptedQuantity = Mathf.Clamp(requestedQuantity, 0, maxStackSize);
        slot.SetItem(itemInfo, acceptedQuantity, InventoryRuntimeDataFactory.Create(itemInfo));
        return slot;
    }

    public static InventorySlot FromSaveData(InventorySlotSaveData saveData, DataManager dataManager)
    {
        ItemsBase savedItem = dataManager.GetItem(saveData.ItemID);
        InventorySlot slot = new InventorySlot();
        slot.SetItem(savedItem, saveData.Quantity, null);
        return slot;
    }

    public bool CanStackWith(ItemsBase targetItemInfo)
    {
        return !IsEmpty
            && RuntimeDataKind == InventoryRuntimeDataKind.None
            && itemInfo == targetItemInfo
            && FreeStackSpace > 0;
    }

    public int AddQuantity(int amount)
    {
        int acceptedQuantity = Mathf.Clamp(amount, 0, FreeStackSpace);
        quantity += acceptedQuantity;
        return acceptedQuantity;
    }

    public InventorySlotSaveData ToSaveData()
    {
        return new InventorySlotSaveData(itemInfo.ItemID, quantity);
    }

    public void SetItem(ItemsBase itemInfo, int quantity, InventoryRuntimeData runtimeData)
    {
        this.itemInfo = itemInfo;
        this.quantity = itemInfo != null ? Mathf.Clamp(quantity, 0, MaxStackSize) : 0;
        SetRuntimeData(runtimeData);
    }

    private InventoryRuntimeData GetRuntimeData()
    {
        switch (runtimeDataKind)
        {
            case InventoryRuntimeDataKind.WeaponEnhancement:
                return weaponEnhancementData;
            case InventoryRuntimeDataKind.SummonWeaponEnhancement:
                return summonWeaponEnhancementData;
            default:
                return null;
        }
    }

    private void SetRuntimeData(InventoryRuntimeData runtimeData)
    {
        runtimeDataKind = InventoryRuntimeDataKind.None;
        weaponEnhancementData = null;
        summonWeaponEnhancementData = null;

        if (runtimeData == null)
        {
            return;
        }

        runtimeDataKind = runtimeData.Kind;

        switch (runtimeData.Kind)
        {
            case InventoryRuntimeDataKind.WeaponEnhancement:
                weaponEnhancementData = (WeaponEnhancementRuntimeData)runtimeData;
                break;
            case InventoryRuntimeDataKind.SummonWeaponEnhancement:
                summonWeaponEnhancementData = (SummonWeaponEnhancementRuntimeData)runtimeData;
                break;
        }
    }
}

[Serializable]
public sealed class InventorySlotSaveData
{
    [SerializeField] private string itemID; // 槽位内物品的静态数据 ID。
    [SerializeField] private int quantity; // 槽位内物品数量。

    public string ItemID => itemID;
    public int Quantity => quantity;

    public InventorySlotSaveData()
    {
    }

    public InventorySlotSaveData(string itemID, int quantity)
    {
        this.itemID = itemID;
        this.quantity = Mathf.Max(0, quantity);
    }
}
