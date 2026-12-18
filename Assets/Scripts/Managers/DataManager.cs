using UnityEngine;

// 数据管理器，负责把所有类型的 ScriptableObject 配置变成可查询的字典，提供查询对应静态数据
// 每种类目设置一个DataBase ScriptableObject，DataManager在游戏开始时加载这些数据，并提供接口供其他系统查询使用。
public class DataManager : MonoBehaviour
{
    [SerializeField] private ItemDatabase itemDatabase;     // 背包物品id映射
    [SerializeField] private WeaponCardDatabase weaponCardDatabase;

    public WeaponCardDatabase WeaponCards => weaponCardDatabase;

    internal void InitForStartup()
    {
        if (itemDatabase == null || weaponCardDatabase == null)
            throw new System.InvalidOperationException("DataManager 未绑定物品或武器卡牌数据库");

        Init();
        if (!itemDatabase.HasCompleteIndex)
            throw new System.InvalidOperationException("物品数据库为空或存在缺失条目/空 ID/重复 ID");
        if (!weaponCardDatabase.HasCompleteIndex)
            throw new System.InvalidOperationException("武器卡牌数据库为空或存在缺失条目/空 ID/重复 ID");
    }

    public void Init()
    {
        itemDatabase.Init();
        if (weaponCardDatabase != null)
        {
            weaponCardDatabase.Init();
        }
    }

    public ItemsBase GetItem(string itemID)
    {
        return itemDatabase.GetItem(itemID);
    }

    public bool TryGetItem(string itemID, out ItemsBase item)
    {
        item = itemDatabase.GetItemOrDefault(itemID);
        return item != null;
    }

    public bool TryGetWeaponCard(string cardId, out WeaponCard card)
    {
        card = weaponCardDatabase != null
            ? weaponCardDatabase.GetCardOrDefault(cardId)
            : null;
        return card != null;
    }
}
