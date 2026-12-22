# 编辑器内容工具

从 [项目 Skill](../../../.codex/skills/) 或 [本地 Unity MCP](../../../Packages/com.coplaydev.unity-mcp/README.md) 调用。此目录只在 Editor 中编译。

- `ContentTools.cs` 供各工具共用，负责请求校验和写入前复核。
- `PanelTools.cs` 和 `PanelSkin.cs` 对应 `gogoghost_ui`，读取 [客户端注册表](../../Scripts/Client/UI/Registry/PanelRegistry.cs)。首次生成面板时写入 `Assets/Scripts/Client/UI/Registry/GeneratedPanelRegistry.cs`。
- `GameDataTools.cs` 和 `DataBatch.cs` 对应 `gogoghost_data`，处理 [GameData](../../Resources/GameData/) 的读取与批量修改。
- `ResourceAudit.cs` 对应 `gogoghost_resources`，默认扫描 `Assets/Resources`、`Assets/Scenes` 和 `Assets/Res`。可按资源反查引用它的场景和 Prefab，或检查单个面板的引用。

回归用例见 [ContentToolsTests.cs](../Tests/ContentToolsTests.cs)。
