using UnityEngine;

public abstract class WeaponCard : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;

    public abstract WeaponCardType CardType { get; }
    public string Id => id;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? CardType.ToString() : displayName;

    public virtual float ModifyDamage(float baseDamage)
    {
        return baseDamage;
    }

    public virtual float ModifyShotsPerSecond(float baseShotsPerSecond)
    {
        return baseShotsPerSecond;
    }

    public virtual void ModifyShotContext(WeaponCardShotContext shotContext)
    {
    }
}
