using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class WeaponCardSlotSave
{
    [SerializeField] private int slotIndex;
    [SerializeField] private string cardId;

    public int SlotIndex => slotIndex;
    public string CardId => cardId;

    public WeaponCardSlotSave()
        : this(0, string.Empty)
    {
    }

    public WeaponCardSlotSave(int slotIndex, string cardId)
    {
        this.slotIndex = slotIndex;
        this.cardId = cardId;
    }
}

[Serializable]
public sealed class WeaponSaveData
{
    [SerializeField] private string weaponId;
    [SerializeField] private int currentAmmo;
    [SerializeField] private List<WeaponCardSlotSave> equippedCards = new List<WeaponCardSlotSave>();
    [SerializeField] private List<string> storedCardIds = new List<string>();

    public string WeaponId => weaponId;
    public int CurrentAmmo => currentAmmo;
    public List<WeaponCardSlotSave> EquippedCards => equippedCards;
    public List<string> StoredCardIds => storedCardIds;

    public WeaponSaveData()
        : this(
            string.Empty,
            0,
            new List<WeaponCardSlotSave>(),
            new List<string>())
    {
    }

    public WeaponSaveData(
        string weaponId,
        int currentAmmo,
        List<WeaponCardSlotSave> equippedCards,
        List<string> storedCardIds)
    {
        this.weaponId = weaponId;
        this.currentAmmo = currentAmmo;
        this.equippedCards = equippedCards;
        this.storedCardIds = storedCardIds;
    }
}
