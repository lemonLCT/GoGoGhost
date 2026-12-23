using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class InventorySave
{
    [SerializeField, Min(1)] private int capacity = 20;
    [SerializeField] private List<InventorySlotSave> slots = new List<InventorySlotSave>();

    public int Capacity => capacity;
    public IReadOnlyList<InventorySlotSave> Slots => slots;

    public InventorySave()
    {
    }

    public InventorySave(int capacity, List<InventorySlotSave> slots)
    {
        this.capacity = capacity;
        this.slots = slots;
    }
}

[Serializable]
public sealed class InventorySlotSave
{
    [SerializeField] private int slotIndex;
    [SerializeField] private string itemId;
    [SerializeField] private int quantity;
    [SerializeField] private string instanceId;

    public int SlotIndex => slotIndex;
    public string ItemId => itemId;
    public int Quantity => quantity;
    public string InstanceId => instanceId;

    public InventorySlotSave()
    {
    }

    public InventorySlotSave(
        int slotIndex,
        string itemId,
        int quantity,
        string instanceId)
    {
        this.slotIndex = slotIndex;
        this.itemId = itemId;
        this.quantity = quantity;
        this.instanceId = instanceId;
    }
}
