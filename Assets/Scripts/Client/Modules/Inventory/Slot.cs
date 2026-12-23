using UnityEngine;

public sealed class Slot
{
    [Header("物品信息")]
    [SerializeField] private ItemsBase itemInfo;
    [SerializeField] private int runtimeID;                 // 运行时唯一ID，用于关联动态数据
    [SerializeField, Min(0)] private int quantity;

    public ItemsBase ItemInfo => itemInfo;
    public int Quantity => quantity;
    public int RuntimeID => runtimeID;

    public bool IsEmpty => itemInfo == null || quantity <= 0;
    public int MaxStackSize => itemInfo != null ? Mathf.Max(1, itemInfo.MaxStackSize) : 0;
    public int FreeStackSpace => Mathf.Max(0, MaxStackSize - quantity);


}
