using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeaponCardInventory : MonoBehaviour
{
    [Header("Cards")]
    [SerializeField] private List<WeaponCardType> storedCards = new List<WeaponCardType>();

    public event Action CardsChanged;

    public int Count => storedCards.Count;

    private void OnValidate()
    {
        for (int i = storedCards.Count - 1; i >= 0; i--)
        {
            if (storedCards[i] == WeaponCardType.None)
            {
                storedCards.RemoveAt(i);
            }
        }
    }

    public void AddCard(WeaponCardType cardType)
    {
        if (cardType == WeaponCardType.None)
        {
            return;
        }

        storedCards.Add(cardType);
        CardsChanged?.Invoke();
    }

    public WeaponCardType GetCardAt(int index)
    {
        if (index < 0 || index >= storedCards.Count)
        {
            return WeaponCardType.None;
        }

        return storedCards[index];
    }

    public bool TryTakeCardAt(int index, out WeaponCardType cardType)
    {
        cardType = WeaponCardType.None;

        if (index < 0 || index >= storedCards.Count)
        {
            return false;
        }

        cardType = storedCards[index];
        storedCards.RemoveAt(index);
        CardsChanged?.Invoke();
        return true;
    }
}
