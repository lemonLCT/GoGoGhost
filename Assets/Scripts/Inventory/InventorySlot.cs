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
    public int MaxStackSize => itemInfo != null ? Mathf.Max(1, itemInfo.MaxStackSize) : 0;
    public int FreeStackSpace => Mathf.Max(0, MaxStackSize - quantity);

    
    public void SetItem( ItemsBase newItemInfo, 
    int quantity,
    string instanceID = ""
    )
    {
        this.itemInfo = newItemInfo;
        this.quantity = quantity;
        if (newItemInfo.HasRuntimeData)
        {
            this.instanceID = string.IsNullOrEmpty(instanceID) ? Guid.NewGuid().ToString() : instanceID;
            // 后续提供动态数据
        }
        else
        {
            this.instanceID = null;
        }
    }

    
}

