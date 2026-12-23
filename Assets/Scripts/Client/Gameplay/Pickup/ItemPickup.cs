using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class ItemPickup : MonoBehaviour
{
    internal static event System.Action<ItemPickup> Initializing;

    [Header("物品数据")]
    [SerializeField] private ItemsBase itemInfo;
    [SerializeField, Min(1)] private int quantity = 1;

    private InventoryManager inventory;

    public ItemsBase ItemInfo => itemInfo;
    public int Quantity => quantity;

    private void Awake()
    {
        Initializing?.Invoke(this);
    }

    internal void Init(InventoryManager inventory)
    {
        this.inventory = inventory;
    }

    private void Reset()
    {
        Collider pickupCollider = GetComponent<Collider>();
        pickupCollider.isTrigger = true;
    }

    private void OnValidate()
    {
        quantity = Mathf.Max(1, quantity);
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        int remainingQuantity = inventory.AddItem(itemInfo, quantity);
        if (remainingQuantity == quantity)
        {
            return;
        }

        quantity = remainingQuantity;
        if (quantity == 0)
        {
            gameObject.SetActive(false);
        }
    }
}
