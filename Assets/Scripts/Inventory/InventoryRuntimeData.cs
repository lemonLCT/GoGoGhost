using System;

[Serializable]
public abstract class InventoryRuntimeData
{
    // 当前动态数据的类型，用于槽位选择正确的具体数据。
    public abstract InventoryRuntimeDataKind Kind { get; }
}
