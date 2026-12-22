using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PowerSaveData
{
    [SerializeField, Min(1)] private int level = 1;
    [SerializeField, Min(0f)] private float currentExperience;
    [SerializeField] private List<PowerUpgradeRankSave> upgradeRanks = new List<PowerUpgradeRankSave>();

    public int Level => level;
    public float CurrentExperience => currentExperience;
    public IReadOnlyList<PowerUpgradeRankSave> UpgradeRanks => upgradeRanks;

    public PowerSaveData()
    {
    }

    public PowerSaveData(
        int level,
        float currentExperience,
        List<PowerUpgradeRankSave> upgradeRanks)
    {
        this.level = level;
        this.currentExperience = currentExperience;
        this.upgradeRanks = upgradeRanks;
    }
}

[Serializable]
public sealed class PowerUpgradeRankSave
{
    [SerializeField] private string upgradeId;
    [SerializeField, Min(0)] private int rank;

    public string UpgradeId => upgradeId;
    public int Rank => rank;

    public PowerUpgradeRankSave()
    {
    }

    public PowerUpgradeRankSave(string upgradeId, int rank)
    {
        this.upgradeId = upgradeId;
        this.rank = rank;
    }
}
