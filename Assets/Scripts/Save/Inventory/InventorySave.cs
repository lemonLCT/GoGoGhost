using System;
using UnityEngine;  
using System.Collections.Generic;
[System.Serializable]
public class InventorySave
{
    public int capacity;
    public List<InventorySlotSave> slots = new List<InventorySlotSave>();
}

[System.Serializable]
public class InventorySlotSave
{
    public int slotIndex;

    // 静态配置 id，例如 weapon_auto_rifle_001
    public string itemId;

    // 数量，药品一般用这个
    public int quantity;

    // 实例 id，武器、铭文这种有独立强化数据的物品需要
    public string instanceId;

    // 动态数据
    // public ItemRuntimeSaveData runtimeData;
}