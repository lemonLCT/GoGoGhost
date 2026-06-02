using UnityEngine;
using UnityEngine.Serialization;

public abstract class ItemsBase : ScriptableObject
{
    [Header("Basic Info")]
    [SerializeField, Min(0)] private int itemID;
    [SerializeField, FormerlySerializedAs("weaponName")] private string itemName = "Item";
    [SerializeField] private ItemType itemType = ItemType.None;
    [SerializeField, FormerlySerializedAs("icon")] private Sprite itemIcon;

    [Header("Description")]
    [SerializeField] private string description;

    [Header("Stacking")]
    [SerializeField, Min(1)] private int maxStackSize = 1;

    [Header("Usage")]
    [SerializeField] private bool canUse;

    public int ItemID => itemID;
    public string ItemName => itemName;
    public ItemType ItemType => itemType;
    public Sprite ItemIcon => itemIcon;
    public string Description => description;
    public int MaxStackSize => maxStackSize;
    public bool CanUse => canUse;
}
