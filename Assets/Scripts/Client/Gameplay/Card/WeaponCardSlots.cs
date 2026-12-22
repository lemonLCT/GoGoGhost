using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeaponCardSlots : MonoBehaviour
{
    private const int DefaultCardSlots = 3;

    [Header("Cards")]
    [SerializeField, Min(0)] private int maxCardSlots = DefaultCardSlots;
    [SerializeField] private List<WeaponCard> equippedCards = new List<WeaponCard>(DefaultCardSlots);
    [SerializeField] private bool allowDuplicateCards = false;

    public event Action CardsChanged;

    public int Capacity => maxCardSlots;
    public int EquippedCount => CountEquippedCards();

    private void Awake()
    {
        EnsureSlotCapacity();
    }

    private void OnValidate()
    {
        EnsureSlotCapacity();
    }

    public bool TryEquip(WeaponCard card)
    {
        if (!CanEquip(card))
        {
            return false;
        }

        int emptyIndex = GetFirstEmptySlotIndex();
        if (emptyIndex < 0)
        {
            return false;
        }

        equippedCards[emptyIndex] = card;
        CardsChanged?.Invoke();
        return true;
    }

    public WeaponCard GetCardAt(int index)
    {
        if (!IsValidSlotIndex(index))
        {
            return null;
        }

        return equippedCards[index];
    }

    public bool TrySetCardAt(int index, WeaponCard card, out WeaponCard replacedCard)
    {
        replacedCard = null;

        if (!IsValidSlotIndex(index) || !CanPlaceCardAt(index, card))
        {
            return false;
        }

        replacedCard = equippedCards[index];
        equippedCards[index] = card;
        CardsChanged?.Invoke();
        return true;
    }

    public bool TrySwapCards(int firstIndex, int secondIndex)
    {
        if (!IsValidSlotIndex(firstIndex) || !IsValidSlotIndex(secondIndex) || firstIndex == secondIndex)
        {
            return false;
        }

        WeaponCard firstCard = equippedCards[firstIndex];
        equippedCards[firstIndex] = equippedCards[secondIndex];
        equippedCards[secondIndex] = firstCard;
        CardsChanged?.Invoke();
        return true;
    }

    public bool TryClearSlot(int index, out WeaponCard removedCard)
    {
        removedCard = null;

        if (!IsValidSlotIndex(index) || equippedCards[index] == null)
        {
            return false;
        }

        removedCard = equippedCards[index];
        equippedCards[index] = null;
        CardsChanged?.Invoke();
        return true;
    }

    public bool TryRemove(WeaponCard card)
    {
        if (card == null)
        {
            return false;
        }

        for (int i = 0; i < equippedCards.Count; i++)
        {
            if (equippedCards[i] != card)
            {
                continue;
            }

            equippedCards[i] = null;
            CardsChanged?.Invoke();
            return true;
        }

        return false;
    }

    public bool HasCard(WeaponCard card)
    {
        return card != null && equippedCards.Contains(card);
    }

    public bool HasCardType(WeaponCardType cardType)
    {
        return CountCardType(cardType) > 0;
    }

    public void SetCapacity(int capacity)
    {
        int configuredCapacity = Mathf.Max(0, capacity);
        if (maxCardSlots == configuredCapacity)
        {
            EnsureSlotCapacity();
            return;
        }

        maxCardSlots = configuredCapacity;
        EnsureSlotCapacity();
        CardsChanged?.Invoke();
    }

    public List<WeaponCardSlotSave> CaptureSaveData()
    {
        List<WeaponCardSlotSave> saveData = new List<WeaponCardSlotSave>();
        for (int i = 0; i < equippedCards.Count; i++)
        {
            WeaponCard card = equippedCards[i];
            if (card != null)
            {
                saveData.Add(new WeaponCardSlotSave(i, card.Id));
            }
        }

        return saveData;
    }

    public void RestoreSaveData(
        List<WeaponCardSlotSave> saveData,
        WeaponCardDatabase database)
    {
        EnsureSlotCapacity();
        for (int i = 0; i < equippedCards.Count; i++)
        {
            equippedCards[i] = null;
        }

        for (int i = 0; i < saveData.Count; i++)
        {
            WeaponCardSlotSave cardSave = saveData[i];
            if (!IsValidSlotIndex(cardSave.SlotIndex))
            {
                continue;
            }

            WeaponCard card = database.GetCardOrDefault(cardSave.CardId);
            if (card == null)
            {
                Debug.LogWarning($"找不到武器卡牌 ID：{cardSave.CardId}，已跳过该卡牌。", this);
                continue;
            }

            if (CanPlaceCardAt(cardSave.SlotIndex, card))
            {
                equippedCards[cardSave.SlotIndex] = card;
            }
        }

        CardsChanged?.Invoke();
    }

    public float ModifyDamage(float baseDamage)
    {
        float damage = baseDamage;
        for (int i = 0; i < equippedCards.Count; i++)
        {
            WeaponCard card = equippedCards[i];
            if (card != null)
            {
                damage = card.ModifyDamage(damage);
            }
        }

        return damage;
    }

    public float ModifyShotsPerSecond(float baseShotsPerSecond)
    {
        float shotsPerSecond = baseShotsPerSecond;
        for (int i = 0; i < equippedCards.Count; i++)
        {
            WeaponCard card = equippedCards[i];
            if (card != null)
            {
                shotsPerSecond = card.ModifyShotsPerSecond(shotsPerSecond);
            }
        }

        return shotsPerSecond;
    }

    public void ModifyShotContext(WeaponCardShotContext shotContext)
    {
        for (int i = 0; i < equippedCards.Count; i++)
        {
            WeaponCard card = equippedCards[i];
            if (card != null)
            {
                card.ModifyShotContext(shotContext);
            }
        }
    }

    private bool CanEquip(WeaponCard card)
    {
        return card != null && GetFirstEmptySlotIndex() >= 0 && CanPlaceCardAt(-1, card);
    }

    private bool CanPlaceCardAt(int targetIndex, WeaponCard card)
    {
        if (card == null)
        {
            return true;
        }

        if (allowDuplicateCards)
        {
            return true;
        }

        for (int i = 0; i < equippedCards.Count; i++)
        {
            WeaponCard equippedCard = equippedCards[i];
            if (i == targetIndex || equippedCard == null)
            {
                continue;
            }

            if (equippedCard.CardType == card.CardType)
            {
                return false;
            }
        }

        return true;
    }

    private int CountCardType(WeaponCardType cardType)
    {
        int count = 0;
        for (int i = 0; i < equippedCards.Count; i++)
        {
            WeaponCard card = equippedCards[i];
            if (card != null && card.CardType == cardType)
            {
                count++;
            }
        }

        return count;
    }

    private int CountEquippedCards()
    {
        int count = 0;
        for (int i = 0; i < equippedCards.Count; i++)
        {
            if (equippedCards[i] != null)
            {
                count++;
            }
        }

        return count;
    }

    private int GetFirstEmptySlotIndex()
    {
        for (int i = 0; i < equippedCards.Count; i++)
        {
            if (equippedCards[i] == null)
            {
                return i;
            }
        }

        return -1;
    }

    private bool IsValidSlotIndex(int index)
    {
        return index >= 0 && index < maxCardSlots;
    }

    private void EnsureSlotCapacity()
    {
        if (equippedCards == null)
        {
            equippedCards = new List<WeaponCard>(maxCardSlots);
        }

        maxCardSlots = Mathf.Max(0, maxCardSlots);

        while (equippedCards.Count > maxCardSlots)
        {
            equippedCards.RemoveAt(equippedCards.Count - 1);
        }

        while (equippedCards.Count < maxCardSlots)
        {
            equippedCards.Add(null);
        }
    }
}
