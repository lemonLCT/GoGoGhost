# Editor 导航

这些脚本仅在 Unity Editor 中运行。MCP 的脚本职责见 [Unity MCP 导航](../Scripts/README.md)，命令与环境见[本地插件](../../Packages/com.coplaydev.unity-mcp/README.md)。

- `Diagnostics/` 在受管试玩中固定敌人与装备、追踪弹道和伤害、检查 Animator 绑定。
- `Analysis/` 从已登记的武器、卡牌和刷怪器模拟清波，对比数值方案，并在独立试玩中测帧耗时、内存和渲染计数。
- [Content/](Content/README.md) 提供面板生成与换肤、游戏配置管理和资源检查工具。
- `Playtest/` 管理独立试玩、读取状态、模拟输入并保存截图。
- [Tests/](Tests/README.md) 收录 EditMode 测试。
- `BakeNavMeshByLayer.cs` 通过 `Tools/NavMesh/Bake Map And Obstacle Layers` 打开 `SampleScene`，按 Map 与 Obstacle 层烘焙并保存 NavMesh 数据。
- `GMCmds.cs` 提供打开和关闭玩家 HUD 的 GM 菜单命令。
- `InventoryCmds.cs` 是背包编辑器命令占位组件。
