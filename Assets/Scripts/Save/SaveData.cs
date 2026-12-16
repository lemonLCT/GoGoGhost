using System;
using UnityEngine;

[Serializable]
public sealed class SaveData
{
    public const int CurrentVersion = 1;

    [SerializeField] private int version = CurrentVersion;
    [SerializeField] private int slotNumber;
    [SerializeField] private string createdAtUtc;
    [SerializeField] private string updatedAtUtc;
    [SerializeField] private bool hasActiveRun;
    [SerializeField] private RunSaveData activeRun;

    public int Version => version;
    public int SlotNumber => slotNumber;
    public string CreatedAtUtc => createdAtUtc;
    public string UpdatedAtUtc => updatedAtUtc;
    public RunSaveData ActiveRun => hasActiveRun ? activeRun : null;

    public SaveData()
    {
    }

    public SaveData(
        int slotNumber,
        string createdAtUtc,
        string updatedAtUtc,
        RunSaveData activeRun)
    {
        version = CurrentVersion;
        this.slotNumber = slotNumber;
        this.createdAtUtc = createdAtUtc;
        this.updatedAtUtc = updatedAtUtc;
        hasActiveRun = activeRun != null;
        this.activeRun = activeRun;
    }
}
