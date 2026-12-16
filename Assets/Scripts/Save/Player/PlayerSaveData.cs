using System;
using UnityEngine;

[Serializable]
public sealed class PlayerSaveData
{
    [SerializeField, Min(0f)] private float currentHealth = 100f;

    public float CurrentHealth => currentHealth;

    public PlayerSaveData()
    {
    }

    public PlayerSaveData(float currentHealth)
    {
        this.currentHealth = currentHealth;
    }
}
