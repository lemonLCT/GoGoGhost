using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PowerUpgradeDefinition
{
    [SerializeField] private string id = "upgrade_id";
    [SerializeField] private PowerUpgradeEffectType effectType = PowerUpgradeEffectType.MaxHealth;
    [SerializeField] private List<PowerUpgradeLevel> levels = new List<PowerUpgradeLevel>();

    public string Id => id;
    public string Key
    {
        get
        {
            string trimmedId = string.IsNullOrEmpty(id) ? string.Empty : id.Trim();
            return string.IsNullOrEmpty(trimmedId) ? effectType.ToString() : trimmedId;
        }
    }
    public PowerUpgradeEffectType EffectType => effectType;
    public IReadOnlyList<PowerUpgradeLevel> Levels => levels;

    public PowerUpgradeDefinition()
    {
    }

    public PowerUpgradeDefinition(
        string id,
        PowerUpgradeEffectType effectType,
        List<PowerUpgradeLevel> levels)
    {
        this.id = id;
        this.effectType = effectType;
        this.levels = levels;
    }

    public bool CanOfferNextLevel(int currentRank)
    {
        return currentRank >= 0 && levels != null && currentRank < levels.Count;
    }

    public PowerUpgradeOption CreateOption(int currentRank)
    {
        if (!CanOfferNextLevel(currentRank))
        {
            return null;
        }

        PowerUpgradeLevel level = levels[currentRank];
        return level != null ? new PowerUpgradeOption(this, level, currentRank) : null;
    }

    public void Sanitize()
    {
        if (levels == null)
        {
            levels = new List<PowerUpgradeLevel>();
        }
    }
}
