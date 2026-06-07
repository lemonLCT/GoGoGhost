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

    public bool TryAddItem(ItemsBase itemInfo, int quantity)
    {
        if (itemInfo == null || quantity <= 0)
        {
            return false;
        }

        EnsureSlots();

        int remainingQuantity = Mathf.Max(0, quantity);
        for (int i = 0; i < slots.Count && remainingQuantity > 0; i++)
        {
            if (!slots[i].CanStackWith(itemInfo))
            {
                continue;
            }

            remainingQuantity -= slots[i].AddQuantity(remainingQuantity);
        }

        while (remainingQuantity > 0 && slots.Count < capacity)
        {
            InventorySlot slot = InventorySlot.Create(itemInfo, remainingQuantity, out int acceptedQuantity);
            if (acceptedQuantity <= 0)
            {
                break;
            }

            slots.Add(slot);
            remainingQuantity -= acceptedQuantity;
        }

        bool changed = remainingQuantity < quantity;
        if (changed)
        {
            InventoryChanged?.Invoke();
        }

        return remainingQuantity == 0;
    }

    public InventorySaveData ToSaveData()
    {
        EnsureSlots();

        List<InventorySlotSaveData> slotSaveData = new List<InventorySlotSaveData>();
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null || slots[i].IsEmpty)
            {
                continue;
            }

            slotSaveData.Add(slots[i].ToSaveData());
        }

        return new InventorySaveData(capacity, slotSaveData);
    }

    public void LoadFromSaveData(InventorySaveData saveData, DataManager dataManager)
    {
        this.dataManager = dataManager;
        capacity = saveData != null ? Mathf.Max(1, saveData.Capacity) : capacity;
        slots = new List<InventorySlot>();

        if (saveData != null)
        {
            IReadOnlyList<InventorySlotSaveData> savedSlots = saveData.Slots;
            for (int i = 0; i < savedSlots.Count; i++)
            {
                InventorySlot slot = InventorySlot.FromSaveData(savedSlots[i], this.dataManager);
                if (slot != null && !slot.IsEmpty)
                {
                    slots.Add(slot);
                }
            }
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

[Serializable]
public sealed class InventorySaveData
{
    [SerializeField] private int capacity; // 背包容量。
    [SerializeField] private List<InventorySlotSaveData> slots; // 背包槽位静态存档数据。

    public int Capacity => capacity;
    public IReadOnlyList<InventorySlotSaveData> Slots => slots != null ? slots : Array.Empty<InventorySlotSaveData>();

    public InventorySaveData()
    {
        capacity = 20;
        slots = new List<InventorySlotSaveData>();
    }

    public InventorySaveData(int capacity, List<InventorySlotSaveData> slots)
    {
        this.capacity = Mathf.Max(1, capacity);
        this.slots = slots != null ? slots : new List<InventorySlotSaveData>();
    }
}
