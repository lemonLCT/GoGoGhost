using UnityEngine;
using UnityEngine.Serialization;
using System;

// 可存入背包的物品的基类，包含所有物品共有的基础属性和功能。具体的物品类型（如武器、消耗品等）可以继承自这个基类，添加特定的属性和方法。
[System.Serializable]
public abstract class ItemsBase : ScriptableObject
{
    [Header("基础信息")]
    [SerializeField] private string itemID;                                 // 物品ID，唯一标识一个物品，建议从1开始递增，0表示无效ID。
    [SerializeField] private string itemName = "Item";                      // 物品名称，显示在UI界面上，建议简洁明了。
    [SerializeField] private ItemType itemType = ItemType.None;             // 物品类型，决定物品的分类和使用方式，建议根据游戏设计定义枚举类型。
    [SerializeField] private Sprite itemIcon;                               // 物品图标，用于在UI界面上显示物品，建议使用清晰的图片资源。

    [Header("描述")]
    [SerializeField] private string description;

    [Header("堆叠上限")]
    [SerializeField, Min(1)] private int maxStackSize = 1;

    [Header("是否可使用")]
    [SerializeField] private bool canUse;
    [SerializeField] private bool hasRuntimeData; // 是否有运行时数据需要保存，决定在保存时是否为这个物品创建对应的运行时数据结构。

    public string ItemID => itemID;
    public string ItemName => itemName;
    public ItemType ItemType => itemType;
    public Sprite ItemIcon => itemIcon;
    public string Description => description;
    public int MaxStackSize => maxStackSize;
    public bool CanUse => canUse;
    public bool HasRuntimeData => hasRuntimeData;

    #if UNITY_EDITOR
    // 在编辑器中自动生成唯一ID，确保每个物品都有独特的标识符，避免运行时重复ID导致的问题。
    protected virtual void OnValidate()
    {
        if(itemID == null || itemID.Trim() == "")
        {
            itemID = Guid.NewGuid().ToString();         // 生成一个新的唯一ID
            UnityEditor.EditorUtility.SetDirty(this);   // 确保在编辑器中保存更改。
        }

    }
    #endif
}
