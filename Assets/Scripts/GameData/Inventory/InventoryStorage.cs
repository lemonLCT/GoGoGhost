using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class InventoryStorage : MonoBehaviour
{
    public static InventoryStorage Instance { get; private set; }

    [Header("背包容量")]
    [SerializeField, Min(1)] private int capacity = 20;

    [Header("物品槽位")]
    [SerializeField] private List<InventorySlot> slots = new List<InventorySlot>();

    public event Action InventoryChanged;

    public IReadOnlyList<InventorySlot> Slots => slots;
    public int Capacity => capacity;
    public int Count => slots.Count;
    public bool IsFull => slots.Count >= capacity;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnValidate()
    {
        capacity = Mathf.Max(1, capacity);

        for (int i = slots.Count - 1; i >= 0; i--)
        {
            if (slots[i] == null || slots[i].IsEmpty)
            {
                slots.RemoveAt(i);
            }
        }
    }

    public bool AddItem(ItemsBase itemInfo, int quantity = 1)
    {
        if (itemInfo == null || quantity <= 0)
        {
            return false;
        }

        int remaining = quantity;

        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            InventorySlot slot = slots[i];
            if (slot.Matches(itemInfo))
            {
                remaining -= slot.AddQuantity(remaining);
            }
        }

        while (remaining > 0 && slots.Count < capacity)
        {
            InventorySlot slot = new InventorySlot();
            slot.Set(itemInfo, remaining);
            remaining -= slot.Quantity;
            slots.Add(slot);
        }

        if (remaining != quantity)
        {
            InventoryChanged?.Invoke();
        }

        return remaining == 0;
    }

    public InventorySlot GetSlotAt(int index)
    {
        return IsValidIndex(index) ? slots[index] : null;
    }

    public ItemsBase GetItemInfoAt(int index)
    {
        InventorySlot slot = GetSlotAt(index);
        return slot != null ? slot.ItemInfo : null;
    }

    public int GetQuantity(ItemsBase itemInfo)
    {
        if (itemInfo == null)
        {
            return 0;
        }

        int total = 0;

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].Matches(itemInfo))
            {
                total += slots[i].Quantity;
            }
        }

        return total;
    }

    public bool UseItemAt(int index, GameObject user, GameObject target = null)
    {
        InventorySlot slot = GetSlotAt(index);
        UsableItemInfo usableItem = slot != null ? slot.ItemInfo as UsableItemInfo : null;
        if (usableItem == null)
        {
            return false;
        }

        ItemUseContext context = new ItemUseContext(user, target, this);
        if (!usableItem.ApplyEffects(context))
        {
            return false;
        }

        if (usableItem.ConsumeOnUse)
        {
            TryRemoveAt(index);
        }

        return true;
    }

    public bool TryRemoveAt(int index, int quantity = 1)
    {
        if (!IsValidIndex(index) || quantity <= 0)
        {
            return false;
        }

        InventorySlot slot = slots[index];
        int removed = slot.RemoveQuantity(quantity);
        if (slot.IsEmpty)
        {
            slots.RemoveAt(index);
        }

        if (removed > 0)
        {
            InventoryChanged?.Invoke();
        }

        return removed > 0;
    }

    private bool IsValidIndex(int index)
    {
        return index >= 0 && index < slots.Count;
    }
}
