public sealed class PowerUpgradeOption
{
    public PowerUpgradeDefinition Definition { get; }
    public PowerUpgradeLevel Level { get; }
    public int RankIndex { get; }

    public string Key => Definition.Key;
    public string DisplayName => Level.DisplayName;
    public string Description => Level.Description;
    public float Value => Level.Value;
    public int DisplayRank => RankIndex + 1;
    public PowerUpgradeEffectType EffectType => Definition.EffectType;

    public PowerUpgradeOption(PowerUpgradeDefinition definition, PowerUpgradeLevel level, int rankIndex)
    {
        Definition = definition;
        Level = level;
        RankIndex = rankIndex;
    }
}
