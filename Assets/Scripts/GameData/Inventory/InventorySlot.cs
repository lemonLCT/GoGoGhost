using System;
using UnityEngine;

[Serializable]
public sealed class InventorySlot
{
    [Header("物品信息")]
    [SerializeField] private ItemsBase itemInfo;
    [SerializeField, Min(0)] private int quantity;

    public ItemsBase ItemInfo => itemInfo;
    public int Quantity => quantity;
    public bool IsEmpty => itemInfo == null || quantity <= 0;
    public String ItemID => itemInfo != null ? itemInfo.ItemID : string.Empty;
    public string ItemName => itemInfo != null ? itemInfo.ItemName : string.Empty;
    public ItemType ItemType => itemInfo != null ? itemInfo.ItemType : ItemType.None;
    public string ItemIconPath => itemInfo != null ? itemInfo.ItemIconPath : null;
    public string Description => itemInfo != null ? itemInfo.Description : string.Empty;
    public int MaxStackSize => itemInfo != null ? Mathf.Max(1, itemInfo.MaxStackSize) : 0;
    public int FreeStackSpace => itemInfo != null ? Mathf.Max(0, MaxStackSize - quantity) : 0;

    public bool Matches(ItemsBase item)
    {
        return itemInfo == item;
    }

    public void Set(ItemsBase item, int amount)
    {
        itemInfo = item;
        quantity = item != null ? Mathf.Clamp(amount, 0, MaxStackSize) : 0;
    }

    public int AddQuantity(int amount)
    {
        int added = Mathf.Min(Mathf.Max(0, amount), FreeStackSpace);
        quantity += added;
        return added;
    }

    public int RemoveQuantity(int amount)
    {
        int removed = Mathf.Min(Mathf.Max(0, amount), quantity);
        quantity -= removed;

        if (quantity <= 0)
        {
            itemInfo = null;
            quantity = 0;
        }

        return removed;
    }
}
