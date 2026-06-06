using UnityEngine;

public enum SkillKind
{
    Active,
    Passive
}

[CreateAssetMenu(fileName = "SkillInfo", menuName = "GameData/SkillInfo")]
public class SkillInfo : ItemsBase
{
    [Header("技能种类")]
    [SerializeField] private SkillKind skillKind = SkillKind.Active;

    [Header("技能属性")]
    [SerializeField, Min(0f)] private float damage;
    [SerializeField, Min(0f)] private float cooldown;
    [SerializeField, Min(0f)] private float duration;
    [SerializeField, Min(0f)] private float range;
    [SerializeField, Min(0)] private int cost;
    [SerializeField, Min(1)] private int maxLevel = 1;

    public string SkillName => ItemName;
    public string IconPath => ItemIconPath;
    public SkillKind SkillKind => skillKind;
    public float Damage => damage;
    public float Cooldown => cooldown;
    public float Duration => duration;
    public float Range => range;
    public int Cost => cost;
    public int MaxLevel => maxLevel;
}
