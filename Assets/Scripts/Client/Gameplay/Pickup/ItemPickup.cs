using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class ItemPickup : MonoBehaviour
{
    [Header("物品数据")]
    [SerializeField] private ItemsBase itemInfo;
    [SerializeField, Min(1)] private int quantity = 1;
    // 
    public ItemsBase ItemInfo => itemInfo;
    public int Quantity => quantity;

    private void Reset()
    {
        Collider pickupCollider = GetComponent<Collider>();
        pickupCollider.isTrigger = true;
    }


    // 当脚本被加载，或者你在 Inspector 中修改序列化字段时，Unity 会自动调用它
    private void OnValidate()
    {
        quantity = Mathf.Max(1, quantity);
    }


    // 触发器回调函数
    private void OnTriggerEnter(Collider other)
    {
        // 玩家对象子物体碰到了也可以触发，并向上查找
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if(player == null)
        {
            return;
        }
        // 尝试将物品添加到玩家的背包中，返回剩余未添加的数量
        int remainingQuantity = GameRoot.Instance.Inventory.AddItem(itemInfo, quantity);

        // 需要处理装不下的物品，是重新掉在地上还是直接销毁？
        if(remainingQuantity == quantity){return ;} // 如果没有任何物品被添加，直接返回，不销毁物品

        // 如果有部分物品被添加，将当前可拾取物品剩余数量更新
        
        quantity = remainingQuantity;
        if(quantity == 0)
        {
            // fix！！！！！
            gameObject.SetActive(false);// 设置不可见，会存在大量物体。暂时先隐藏，后续考虑对象池
        }
    }
}
