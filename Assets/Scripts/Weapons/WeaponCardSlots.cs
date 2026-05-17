using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeaponCardSlots : MonoBehaviour
{
    private const int MaxCardSlots = 3;
    private const float PowerDamageBonusPerCard = 0.1f;
    private const float UrgencyFireRateBonusPerCard = 0.1f;

    [Header("Cards")]
    [SerializeField] private List<WeaponCardType> equippedCards = new List<WeaponCardType>(MaxCardSlots);
    [SerializeField] private bool allowDuplicateCards = false;

    [Header("Split")]
    [SerializeField, Min(1)] private int splitProjectileCount = 3;
    [SerializeField, Min(0f)] private float splitAngleStep = 8f;

    public event Action CardsChanged;

    public int Capacity => MaxCardSlots;
    public int EquippedCount => equippedCards.Count;
    public float DamageMultiplier => 1f + CountCard(WeaponCardType.Power) * PowerDamageBonusPerCard;
    public float FireRateMultiplier => 1f + CountCard(WeaponCardType.Urgency) * UrgencyFireRateBonusPerCard;
    public bool HasSplit => CountCard(WeaponCardType.Split) > 0;
    public int ProjectileCount => HasSplit ? splitProjectileCount : 1;
    public float SplitAngleStep => splitAngleStep;

    private void OnValidate()
    {
        // 编辑器中保持卡槽数量和分裂参数合法，避免运行时读取到越界配置。
        TrimOverflowCards();
        splitProjectileCount = Mathf.Max(1, splitProjectileCount);
        splitAngleStep = Mathf.Max(0f, splitAngleStep);
    }

    public bool TryEquip(WeaponCardType cardType)
    {
        // 卡片装载入口集中处理容量、空卡和重复规则，拾取物只关心成功与否。
        if (cardType == WeaponCardType.None || equippedCards.Count >= MaxCardSlots)
        {
            return false;
        }

        if (!allowDuplicateCards && equippedCards.Contains(cardType))
        {
            return false;
        }

        equippedCards.Add(cardType);
        CardsChanged?.Invoke();
        return true;
    }

    public bool HasCard(WeaponCardType cardType)
    {
        // 对外提供只读查询，自动步枪用它判断是否启用具体效果。
        return equippedCards.Contains(cardType);
    }

    private int CountCard(WeaponCardType cardType)
    {
        // 计数方法让倍率规则支持未来打开重复卡时自然叠加。
        int count = 0;
        for (int i = 0; i < equippedCards.Count; i++)
        {
            if (equippedCards[i] == cardType)
            {
                count++;
            }
        }

        return count;
    }

    private void TrimOverflowCards()
    {
        // Inspector 手动编辑列表时，保留最前面的 3 张卡。
        while (equippedCards.Count > MaxCardSlots)
        {
            equippedCards.RemoveAt(equippedCards.Count - 1);
        }
    }
}
