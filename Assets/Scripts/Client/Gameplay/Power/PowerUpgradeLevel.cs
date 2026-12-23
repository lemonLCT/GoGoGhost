using System;
using UnityEngine;

[Serializable]
public sealed class PowerUpgradeLevel
{
    [SerializeField] private string displayName = "强化I";
    [SerializeField, TextArea] private string description;
    [SerializeField] private float value;

    public string DisplayName => displayName;
    public string Description => description;
    public float Value => value;

    public PowerUpgradeLevel()
    {
    }

    public PowerUpgradeLevel(string displayName, string description, float value)
    {
        this.displayName = displayName;
        this.description = description;
        this.value = value;
    }
}
