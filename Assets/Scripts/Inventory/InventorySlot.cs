using System;
using UnityEngine;

[Serializable]
public sealed class InventorySlot
{
    [Header("物品信息")]
    [SerializeField] private ItemsBase itemInfo;
    [SerializeField] private string instanceID;                 // 运行时唯一ID，用于关联动态数据
    [SerializeField, Min(0)] private int quantity;

    public ItemsBase ItemInfo => itemInfo;
    public int Quantity => quantity;
    public string InstanceID => instanceID;

    public bool IsEmpty => itemInfo == null || quantity <= 0;
    public int MaxStackSize => itemInfo != null ? itemInfo.HasRuntimeData ? 1 : Mathf.Max(1, itemInfo.MaxStackSize) : 0;
    public int FreeStackSpace => Mathf.Max(0, MaxStackSize - quantity);

    // 设置槽位的物品信息和数量，允许设置运行时唯一ID
    // 只有当前背包管理代码可以修改，ui只能读取
    // 含有运行时数据的物品，数量只能为1，且必须有唯一实例ID
    internal void SetItem( 
        ItemsBase newItemInfo, 
        int newQuantity,
        string newInstanceID = "")
    {
        itemInfo = newItemInfo;
        // 防止数量超过最大堆叠数，且动态数据物品数量只能为1
        int maxQuantity = newItemInfo.HasRuntimeData ? 1 : Mathf.Max(1, newItemInfo.MaxStackSize);
        quantity = Mathf.Min(newQuantity, maxQuantity); // 限制数量在有效范围内
        if (newItemInfo.HasRuntimeData)
        {
            instanceID = string.IsNullOrEmpty(newInstanceID) ? Guid.NewGuid().ToString() : newInstanceID;
            // 后续提供动态数据
        }
        else
        {
            instanceID = null;
        }
    }


    // 检查当前槽位是否可以与另一个物品堆叠
    // 如果当前槽位为空，或者物品不同，或者物品有运行时数据，或者数量已达最大堆叠数，则不能堆叠
    internal bool CanStack(ItemsBase otherItem)
    {
        return !IsEmpty && itemInfo == otherItem && !itemInfo.HasRuntimeData && quantity < MaxStackSize;
    }
    // 增加当前槽位的物品数量，返回没装进去的数量
    internal int AddQuantity(int amount)
    {
        if (amount <= 0)
        {
            return 0;
        }
        if (IsEmpty)
        {
            return amount; // 空槽位不能增加数量，必须先设置物品信息
        }

        int amountToAdd = Mathf.Min(amount, FreeStackSpace);
        quantity += amountToAdd;
        return amount - amountToAdd;
    }

    // 减少当前槽位的物品数量，返回实际减少的数量
    internal void RemoveQuantity(int amount)
    {
        quantity = quantity - amount;
        // 如果数量减少到0或以下，清空槽位
        if (quantity <= 0)
        {
            Clear();
        }
    }
    // 清空当前槽位的物品信息和数量
    internal void Clear()
    {
        itemInfo = null;
        quantity = 0;
        instanceID = null;
    }
    
}

