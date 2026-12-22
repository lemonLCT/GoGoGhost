internal sealed class RunCheckpointService
{
    private readonly InventoryManager inventory;
    private readonly PlayerController player;
    private readonly Power power;
    private readonly PlayerWeaponController weapons;
    private readonly IWeaponCatalog catalog;

    public RunCheckpointService(
        InventoryManager inventory,
        PlayerController player,
        Power power,
        PlayerWeaponController weapons,
        IWeaponCatalog catalog)
    {
        this.inventory = inventory;
        this.player = player;
        this.power = power;
        this.weapons = weapons;
        this.catalog = catalog;
    }

    public void ResetForNewRun()
    {
        inventory.ResetToDefaultInventory();
        power.ResetRunProgress();
    }

    public void Restore(RunSaveData run)
    {
        inventory.RestoreSaveData(run.Inventory);
        // 强化重放会重置玩家属性，先恢复生命上限，再写入实际血量。
        power.RestoreSaveData(run.Power);
        player.RestoreSaveData(run.Player);
        weapons.RestoreSaveData(run.Weapon, catalog);
    }

    public RunSaveData Capture(int nextWave, int? restoredLevel = null)
    {
        return new RunSaveData(
            nextWave,
            restoredLevel ?? (power != null ? power.Level : 1),
            inventory.CaptureSaveData(),
            player.CaptureSaveData(),
            power.CaptureSaveData(),
            weapons.CaptureSaveData());
    }
}
