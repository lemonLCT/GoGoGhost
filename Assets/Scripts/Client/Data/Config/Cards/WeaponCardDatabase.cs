using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Database/Weapon Card Database")]
public sealed class WeaponCardDatabase : ScriptableObject
{
    [SerializeField] private List<WeaponCard> allCards = new List<WeaponCard>();

    private Dictionary<string, WeaponCard> cardDictionary;

    internal bool HasCompleteIndex => allCards.Count > 0 && cardDictionary.Count == allCards.Count;

    public void Init()
    {
        BuildDictionary();
    }

    private void OnEnable()
    {
        BuildDictionary();
    }

    public WeaponCard GetCardOrDefault(string id)
    {
        if (cardDictionary == null)
        {
            BuildDictionary();
        }

        return !string.IsNullOrEmpty(id)
            && cardDictionary.TryGetValue(id, out WeaponCard card)
                ? card
                : null;
    }

    private void BuildDictionary()
    {
        cardDictionary = new Dictionary<string, WeaponCard>();

        for (int i = 0; i < allCards.Count; i++)
        {
            WeaponCard card = allCards[i];
            if (card == null || string.IsNullOrEmpty(card.Id))
            {
                continue;
            }

            if (cardDictionary.ContainsKey(card.Id))
            {
                Debug.LogError($"发现重复武器卡牌 ID：{card.Id}，重复卡牌：{card.name}");
                continue;
            }

            cardDictionary.Add(card.Id, card);
        }
    }
}
