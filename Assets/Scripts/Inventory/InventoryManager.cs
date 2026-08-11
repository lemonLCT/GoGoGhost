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

    private InventorySave defaultInventory;

    public IReadOnlyList<InventorySlot> Slots => slots != null ? slots : Array.Empty<InventorySlot>();
    public int Capacity => capacity;
    public int Count => GetOccupiedSlotCount();
    public bool IsFull => Count >= capacity;

    private void OnValidate()
    {
        capacity = Mathf.Max(1, capacity);
        
    }

    public void Init(DataManager dataManager)
    {
        this.dataManager = dataManager;
        EnsureSlots();
        defaultInventory = CaptureSaveData();
    }

    // 增加物品
    public int AddItem(ItemsBase item, int quantity)
    {
        if (quantity <= 0)
        {
            return 0;
        }

        int remainingQuantity = quantity;

        // 第一轮：优先补充已有的同类堆叠。
        for (int i = 0; i < slots.Count && remainingQuantity > 0; i++)
        {
            InventorySlot slot = slots[i];

            if (!slot.CanStack(item))
            {
                continue;
            }

            remainingQuantity = slot.AddQuantity(remainingQuantity);
        }

        // 第二轮：还有剩余时，再占用空槽。
        for (int i = 0; i < slots.Count && remainingQuantity > 0; i++)
        {
            InventorySlot slot = slots[i];

            if (!slot.IsEmpty)
            {
                continue;
            }

            int addedQuantity = item.HasRuntimeData
                ? 1
                : Mathf.Min(
                    remainingQuantity,
                    Mathf.Max(1, item.MaxStackSize));

            slot.SetItem(item, addedQuantity);
            remainingQuantity -= addedQuantity;
        }

        int storedQuantity = quantity - remainingQuantity;

        if (storedQuantity > 0)
        {
            InventoryChanged?.Invoke();
        }

        return remainingQuantity;
    }


    // 使用第i格的物品,返回是否使用成功
    public bool TryUseItem(int slotIndex, ItemUseContext context)
    {
        InventorySlot slot = slots[slotIndex];
        if(slot.IsEmpty)
        {
            return false;
        }
        UsableItemInfo usableItem = slot.ItemInfo as UsableItemInfo;
        if (usableItem == null || !usableItem.CanUse)
        {
            return false;
        }

        // 先执行效果。满血时治疗失败，因此不会消耗药品。并没有返回是因为什么失败
        if (!usableItem.ApplyEffects(context))
        {
            return false;
        }

        if (usableItem.ConsumeOnUse)
        {
            slot.RemoveQuantity(1);
            InventoryChanged?.Invoke();
        }

        return true;
    }


    // 获得背包存储数据，用于存档。
    public InventorySave CaptureSaveData()
    {
        EnsureSlots();
        
        List<InventorySlotSave> slotSaves = new List<InventorySlotSave>();
        for (int i = 0;i< slots.Count;i++){
            InventorySlot slot = slots[i];
            if(slot == null || slot.IsEmpty){
                continue;
            }

            slotSaves.Add(new InventorySlotSave(
                i,
                slot.ItemInfo.ItemID,
                slot.Quantity,
                slot.InstanceID));
        }
        return new InventorySave(capacity, slotSaves);
    }
    // 从存档数据还原背包状态。
    public void RestoreSaveData(InventorySave data)
    {
        capacity = Mathf.Max(1, data.Capacity);
        slots = new List<InventorySlot>(capacity);
        for(int i =0;i<capacity;i++){
            slots.Add(new InventorySlot());
        }

        IReadOnlyList<InventorySlotSave> savedSlots = data.Slots;
        for (int i = 0; i < savedSlots.Count; i++)
        {
            InventorySlotSave slotData = savedSlots[i];
            if (slotData.SlotIndex < 0
                || slotData.SlotIndex >= capacity
                || slotData.Quantity <= 0
                || string.IsNullOrEmpty(slotData.ItemId))
            {
                Debug.LogWarning($"跳过无效背包记录，槽位：{slotData.SlotIndex}，物品 ID：{slotData.ItemId}。");
                continue;
            }

            if (!dataManager.TryGetItem(slotData.ItemId, out ItemsBase itemInfo))
            {
                Debug.LogWarning($"无法还原背包槽位 {slotData.SlotIndex}，物品 ID {slotData.ItemId} 不存在。");
                continue;
            }

            InventorySlot restoredSlot = new InventorySlot();
            restoredSlot.SetItem(itemInfo, slotData.Quantity, slotData.InstanceId);
            slots[slotData.SlotIndex] = restoredSlot;
        }
        InventoryChanged?.Invoke();
    }

    public void ResetToDefaultInventory()
    {
        RestoreSaveData(defaultInventory);
    }
    // 保证背包槽位列表的完整性和容量限制。只加载存档时引用一次
    private void EnsureSlots()
    {
        if (slots == null)
        {
            // 不存在则初始化槽位列表
            slots = new List<InventorySlot>(capacity);
        }
        // 保证有足的槽位数量，如果不足则添加空槽位
        while(slots.Count < capacity)
        {
            // 不足则添加空槽位
            slots.Add(new InventorySlot());
        }
        // 如果多余的槽位有东西怎么办，一同删了，需要限制超容量存储
        if(slots.Count > capacity)
        {
            // 超过容量则移除多余槽位
            slots.RemoveRange(capacity, slots.Count - capacity);
        }
        // 多重保险，空引用的话重新创建
        for(int i=0;i<slots.Count;i++){
            if(slots[i] == null){
                slots[i] = new InventorySlot();
            }
        }

    }
    // 计算当前背包中已占用的槽位数量
    private int GetOccupiedSlotCount()
    {
        if (slots == null) return 0;
        int count = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && !slots[i].IsEmpty)
            {
                count++;
            }
        }
        return count;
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
