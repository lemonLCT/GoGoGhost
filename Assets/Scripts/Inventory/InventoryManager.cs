using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class InventoryManager : MonoBehaviour
{
    public event Action InventoryChanged;

    [Header("数据管理器")]
    [SerializeField] private DataManager dataManager; // 静态物品数据查询入口，用于按 itemID 还原背包槽位。

    [Header("背包容量")]
    [SerializeField, Min(1)] private int capacity = 20; // 背包最多可容纳的槽位数量。

    [Header("物品槽位")]
    [SerializeField] private List<InventorySlot> slots; // 当前背包持有的物品槽位列表。

    public IReadOnlyList<InventorySlot> Slots => slots != null ? slots : Array.Empty<InventorySlot>();
    public int Capacity => capacity;
    public int Count => slots != null ? slots.Count : 0;
    public bool IsFull => Count >= capacity;

    private void OnValidate()
    {
        capacity = Mathf.Max(1, capacity);
        if (slots == null)
        {
            return;
        }

        for (int i = slots.Count - 1; i >= 0; i--)
        {
            if (slots[i] == null || slots[i].IsEmpty)
            {
                slots.RemoveAt(i);
            }
        }
    }

    public void Init(DataManager dataManager)
    {
        this.dataManager = dataManager;
        EnsureSlots();
    }
    // 获得背包存储数据，用于存档。
    public InventorySave CaptureSaveData()
    {
        EnsureSlots();
        
        InventorySave slotData = new InventorySave
        {
            capacity = capacity
        };
        for (int i = 0;i< slots.Count;i++){
            InventorySlot slot = slots[i];
            if(slot == null || slot.IsEmpty){
                continue;
            }
            InventorySlotSave tmpSlotData = new InventorySlotSave();
            tmpSlotData.slotIndex = i;
            tmpSlotData.itemId = slot.ItemInfo.ItemID;
            tmpSlotData.quantity = slot.Quantity;
            
            slotData.slots.Add(tmpSlotData);
        }
        return slotData;
    }
    // 从存档数据还原背包状态。
    public void RestoreSaveData(InventorySave data)
    {
        EnsureSlots();
        slots.Clear();                      // 先清空原有背包数据。
        for(int i =0;i<capacity;i++){
            slots.Add(new InventorySlot());   // 初始化空槽位。
        }

        foreach(InventorySlotSave slotData in data.slots)
        {
            ItemsBase itemInfo = dataManager.GetItem(slotData.itemId);
            if(itemInfo == null)
            {
                Debug.LogWarning($"无法还原背包槽位{slotData.slotIndex}，物品ID {slotData.itemId} 不存在于数据表中。");
                continue;
            }
            InventorySlot tmpSlot = new InventorySlot();
            tmpSlot.SetItem( itemInfo,
                slotData.quantity,
                slotData.instanceId
                );
            slots[slotData.slotIndex] = tmpSlot;
        }
        InventoryChanged?.Invoke();
    }

    private void EnsureSlots()
    {
        if (slots == null)
        {
            slots = new List<InventorySlot>();
        }
    }
}

// [Serializable]
// public sealed class InventorySaveData
// {
//     [SerializeField] private int capacity; // 背包容量。
//     [SerializeField] private List<InventorySlotSaveData> slots; // 背包槽位静态存档数据。

//     public int Capacity => capacity;
//     public IReadOnlyList<InventorySlotSaveData> Slots => slots != null ? slots : Array.Empty<InventorySlotSaveData>();

//     public InventorySaveData()
//     {
//         capacity = 20;
//         slots = new List<InventorySlotSaveData>();
//     }

//     public InventorySaveData(int capacity, List<InventorySlotSaveData> slots)
//     {
//         this.capacity = Mathf.Max(1, capacity);
//         this.slots = slots != null ? slots : new List<InventorySlotSaveData>();
//     }
// }
