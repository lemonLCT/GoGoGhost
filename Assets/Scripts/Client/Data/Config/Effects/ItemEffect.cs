using UnityEngine;

public abstract class ItemEffect : ScriptableObject
{
    [Header("效果信息")]
    [SerializeField] private string effectName = "Item Effect";

    public string EffectName => effectName;

    public abstract bool Apply(ItemUseContext context);
}
