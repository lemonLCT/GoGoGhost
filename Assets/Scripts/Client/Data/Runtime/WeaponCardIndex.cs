using System.Collections.Generic;
using UnityEngine;

internal sealed class WeaponCardIndex
{
    private readonly Dictionary<string, WeaponCard> byId;

    internal bool IsComplete { get; }

    internal WeaponCardIndex(IReadOnlyList<WeaponCard> cards)
    {
        byId = new Dictionary<string, WeaponCard>(cards.Count);
        for (int i = 0; i < cards.Count; i++)
        {
            WeaponCard card = cards[i];
            if (card == null || string.IsNullOrEmpty(card.Id))
                continue;

            if (byId.ContainsKey(card.Id))
            {
                Debug.LogError($"发现重复武器卡牌 ID：{card.Id}，重复卡牌：{card.name}");
                continue;
            }

            byId.Add(card.Id, card);
        }

        IsComplete = cards.Count > 0 && byId.Count == cards.Count;
    }

    internal WeaponCard GetCardOrDefault(string id)
    {
        return !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out WeaponCard card)
            ? card
            : null;
    }
}
