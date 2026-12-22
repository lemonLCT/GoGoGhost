using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class WeaponCardPickup : MonoBehaviour
{
    [Header("Pickup")]
    [SerializeField] private WeaponCard card;
    [SerializeField] private bool destroyAfterPickup = true;

    public WeaponCard Card => card;

    private void Reset()
    {
        // 卡片默认作为触发器使用，角色进入触发范围后自动装载。
        Collider cardCollider = GetComponent<Collider>();
        cardCollider.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // 拾取时从碰撞体根节点向下找武器，避免改动玩家控制脚本。
        WeaponCardSlots slots = FindWeaponCardSlots(other);
        WeaponCardInventory inventory = FindWeaponCardInventory(other);
        if (slots == null || !slots.TryEquip(card))
        {
            if (inventory == null)
            {
                return;
            }

            inventory.AddCard(card);
        }

        if (destroyAfterPickup)
        {
            Destroy(gameObject);
        }
    }

    private static WeaponCardSlots FindWeaponCardSlots(Collider other)
    {
        // 如果碰到的是武器或武器子物体，先从父级直接找卡槽。
        WeaponCardSlots directSlots = other.GetComponentInParent<WeaponCardSlots>();
        if (directSlots != null)
        {
            return directSlots;
        }

        Transform root = other.transform.root;
        WeaponCardSlots childSlots = root.GetComponentInChildren<WeaponCardSlots>(true);
        if (childSlots != null)
        {
            return childSlots;
        }

        WeaponBase weapon = root.GetComponentInChildren<WeaponBase>(true);
        if (weapon == null)
        {
            return null;
        }

        return weapon.gameObject.AddComponent<WeaponCardSlots>();
    }

    private static WeaponCardInventory FindWeaponCardInventory(Collider other)
    {
        WeaponCardInventory directInventory = other.GetComponentInParent<WeaponCardInventory>();
        if (directInventory != null)
        {
            return directInventory;
        }

        return other.transform.root.GetComponentInChildren<WeaponCardInventory>(true);
    }
}
