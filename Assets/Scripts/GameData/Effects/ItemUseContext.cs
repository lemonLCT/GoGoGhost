using UnityEngine;

public readonly struct ItemUseContext
{
    public ItemUseContext(GameObject user, GameObject target, InventoryStorage inventory)
    {
        User = user;
        Target = target;
        Inventory = inventory;
    }

    public GameObject User { get; }
    public GameObject Target { get; }
    public InventoryStorage Inventory { get; }

    public PlayerController UserPlayer => User != null ? User.GetComponentInParent<PlayerController>() : null;
    public IDamageable TargetDamageable => Target != null ? Target.GetComponentInParent<IDamageable>() : null;
}
