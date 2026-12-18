# 编辑器内容工具

从 [项目 Skill](../../../.codex/skills/) 或 [本地 Unity MCP](../../../Packages/com.coplaydev.unity-mcp/README.md) 调用。此目录只在 Editor 中编译。

- `ContentTools.cs` 供各工具共用，负责请求校验和写入前复核。
- `PanelTools.cs` 和 `PanelSkin.cs` 对应 `gogoghost_ui`，与运行时 [UI 框架](../../Scripts/UI/) 共用注册信息。
- `GameDataTools.cs` 和 `DataBatch.cs` 对应 `gogoghost_data`，处理 [GameData](../../Resources/GameData/) 的读取与批量修改。
- `ResourceAudit.cs` 对应 `gogoghost_resources`，支持按指定资源反查引用它的场景和 Prefab，也为单面板检查提供引用诊断。

回归用例见 [ContentToolsTests.cs](../Tests/ContentToolsTests.cs)。
