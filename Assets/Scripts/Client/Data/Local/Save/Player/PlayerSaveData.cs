using System;
using UnityEngine;

[Serializable]
public sealed class PlayerSaveData
{
    [SerializeField, Min(0f)] private float currentHealth = 100f;

    [SerializeField, Min(0)] private int killCount;

    public float CurrentHealth => currentHealth;
    public int KillCount => killCount;

    public PlayerSaveData()
    {
    }

    public PlayerSaveData(float currentHealth) : this(currentHealth, 0)
    {
    }

    public PlayerSaveData(float currentHealth, int killCount)
    {
        this.currentHealth = currentHealth;
        this.killCount = killCount;
    }
}
