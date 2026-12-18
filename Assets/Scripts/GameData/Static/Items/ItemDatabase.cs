using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Database/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [SerializeField] private List<ItemsBase> allItems = new List<ItemsBase>();

    private Dictionary<string, ItemsBase> itemDict;

    internal bool HasCompleteIndex => allItems.Count > 0 && itemDict.Count == allItems.Count;

    public void Init()
    {
        BuildDictionary();
    }

    private void OnEnable()
    {
        BuildDictionary();
    }

    private void BuildDictionary()
    {
        itemDict = new Dictionary<string, ItemsBase>();

        foreach (ItemsBase item in allItems)
        {
            if (item == null)
            {
                continue;
            }

            if (string.IsNullOrEmpty(item.ItemID))
            {
                Debug.LogError($"物品 {item.name} 的 ID 为空");
                continue;
            }

            if (itemDict.ContainsKey(item.ItemID))
            {
                Debug.LogError($"发现重复物品 ID：{item.ItemID}，重复物品：{item.name}");
                continue;
            }

            itemDict.Add(item.ItemID, item);
        }
    }

    public ItemsBase GetItem(string id)
    {
        ItemsBase item = GetItemOrDefault(id);
        if (item != null)
        {
            return item;
        }

        Debug.LogError($"ItemDatabase 找不到物品 ID：{id}");
        return null;
    }

    public ItemsBase GetItemOrDefault(string id)
    {
        if (itemDict == null)
        {
            BuildDictionary();
        }

        return itemDict.TryGetValue(id, out ItemsBase item) ? item : null;
    }

    public T GetItem<T>(string id) where T : ItemsBase
    {
        return GetItem(id) as T;
    }
}
