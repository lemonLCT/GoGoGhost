using System.Collections.Generic;
using UnityEngine;

internal sealed class ItemIndex
{
    private readonly Dictionary<string, ItemsBase> byId;

    internal bool IsComplete { get; }

    internal ItemIndex(IReadOnlyList<ItemsBase> items)
    {
        byId = new Dictionary<string, ItemsBase>(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            ItemsBase item = items[i];
            if (item == null)
                continue;

            if (string.IsNullOrEmpty(item.ItemID))
            {
                Debug.LogError($"物品 {item.name} 的 ID 为空");
                continue;
            }

            if (byId.ContainsKey(item.ItemID))
            {
                Debug.LogError($"发现重复物品 ID：{item.ItemID}，重复物品：{item.name}");
                continue;
            }

            byId.Add(item.ItemID, item);
        }

        IsComplete = items.Count > 0 && byId.Count == items.Count;
    }

    internal ItemsBase GetItemOrDefault(string id)
    {
        return byId.TryGetValue(id, out ItemsBase item) ? item : null;
    }
}
