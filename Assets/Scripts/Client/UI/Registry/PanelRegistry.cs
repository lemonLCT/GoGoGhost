using System.Collections.Generic;

public static partial class PanelRegistry
{
    // 未生成过面板时，编译器会移除这次调用。生成器只维护独立的分部类文件。
    static partial void RegisterGeneratedPanels(Dictionary<string, string> paths);

    public static Dictionary<string, string> CreatePanelPaths()
    {
        var paths = new Dictionary<string, string>()
        {
            { UIConst.InventoryPanel, "Inventory/InventoryPanel" },
            { UIConst.PlayerPanel, "Player/PlayerPanel" },
            { UIConst.PausePanel, "Pause/PausePanel" },
            { UIConst.PowerUpgradePanel, "PowerUpgrade/PowerUpgradePanel" },
            { UIConst.DefeatPanel, "GameResult/DefeatPanel" },
            { UIConst.VictoryPanel, "GameResult/VictoryPanel" },
            { UIConst.SettingsPanel, "Settings/SettingsPanel" },
            { UIConst.SaveSlotPanel, "SaveSlot/SaveSlotPanel" }
        };
        RegisterGeneratedPanels(paths);
        return paths;
    }
}
