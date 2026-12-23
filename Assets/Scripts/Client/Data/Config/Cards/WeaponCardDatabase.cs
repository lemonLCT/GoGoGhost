using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Database/Weapon Card Database")]
public sealed class WeaponCardDatabase : ScriptableObject, IWeaponCardLookup
{
    [SerializeField] private List<WeaponCard> allCards = new List<WeaponCard>();

    private WeaponCardIndex index;
    private WeaponCardIndex Index => index ??= new WeaponCardIndex(allCards);

    internal bool HasCompleteIndex => Index.IsComplete;

    public void Init()
    {
        index = new WeaponCardIndex(allCards);
    }

    private void OnEnable()
    {
        Init();
    }

    public bool TryGetWeaponCard(string cardId, out WeaponCard card)
    {
        card = GetCardOrDefault(cardId);
        return card != null;
    }

    public WeaponCard GetCardOrDefault(string id)
    {
        return Index.GetCardOrDefault(id);
    }
}
