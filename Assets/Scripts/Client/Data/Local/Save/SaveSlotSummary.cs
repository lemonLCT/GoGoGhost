public enum SaveSlotState
{
    Empty,
    NoActiveRun,
    ActiveRun,
    Corrupted
}

public sealed class SaveSlotSummary
{
    public int SlotNumber { get; }
    public SaveSlotState State { get; }
    public string UpdatedAtUtc { get; }
    public int NextWave { get; }
    public int PlayerLevel { get; }

    public SaveSlotSummary(
        int slotNumber,
        SaveSlotState state,
        string updatedAtUtc,
        int nextWave,
        int playerLevel)
    {
        SlotNumber = slotNumber;
        State = state;
        UpdatedAtUtc = updatedAtUtc;
        NextWave = nextWave;
        PlayerLevel = playerLevel;
    }
}