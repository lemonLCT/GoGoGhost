using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeaponCardInventory : MonoBehaviour
{
    [Header("Cards")]
    [SerializeField] private List<WeaponCard> storedCards = new List<WeaponCard>();

    public event Action CardsChanged;

    public int Count => storedCards.Count;

    private void OnValidate()
    {
        for (int i = storedCards.Count - 1; i >= 0; i--)
        {
            if (storedCards[i] == null)
            {
                storedCards.RemoveAt(i);
            }
        }
    }

    public void AddCard(WeaponCard card)
    {
        if (card == null)
        {
            return;
        }

        storedCards.Add(card);
        CardsChanged?.Invoke();
    }

    public WeaponCard GetCardAt(int index)
    {
        if (index < 0 || index >= storedCards.Count)
        {
            return null;
        }

        return storedCards[index];
    }

    public bool TryTakeCardAt(int index, out WeaponCard card)
    {
        card = null;

        if (index < 0 || index >= storedCards.Count)
        {
            return false;
        }

        card = storedCards[index];
        storedCards.RemoveAt(index);
        CardsChanged?.Invoke();
        return true;
    }

    public List<string> CaptureSaveData()
    {
        List<string> cardIds = new List<string>(storedCards.Count);
        for (int i = 0; i < storedCards.Count; i++)
        {
            cardIds.Add(storedCards[i].Id);
        }

        return cardIds;
    }

    public void RestoreSaveData(List<string> cardIds, WeaponCardDatabase database)
    {
        storedCards.Clear();
        for (int i = 0; i < cardIds.Count; i++)
        {
            WeaponCard card = database.GetCardOrDefault(cardIds[i]);
            if (card == null)
            {
                Debug.LogWarning($"找不到武器卡牌 ID：{cardIds[i]}，已跳过该卡牌。", this);
                continue;
            }

            storedCards.Add(card);
        }

        CardsChanged?.Invoke();
    }
}
