using UnityEngine;

public class DataManager : MonoBehaviour, IWeaponCatalog
{
    [SerializeField] private ItemDatabase itemDatabase;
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
        if (weaponCardDatabase != null)
            return weaponCardDatabase.TryGetWeaponCard(cardId, out card);

        card = null;
        return false;
    }
}
