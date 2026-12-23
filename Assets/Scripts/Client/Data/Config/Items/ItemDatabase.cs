using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Database/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [SerializeField] private List<ItemsBase> allItems = new List<ItemsBase>();

    private ItemIndex index;
    private ItemIndex Index => index ??= new ItemIndex(allItems);

    internal bool HasCompleteIndex => Index.IsComplete;

    public void Init()
    {
        index = new ItemIndex(allItems);
    }

    private void OnEnable()
    {
        Init();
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
        return Index.GetItemOrDefault(id);
    }

    public T GetItem<T>(string id) where T : ItemsBase
    {
        return GetItem(id) as T;
    }
}
