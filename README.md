# GoGoGhost

GoGoGhost 是一款基于 Unity 的 Roguelike 射击游戏 Demo。

## 项目入口

1. 在 Unity Hub 中用 `6000.4.3f1` 打开仓库根目录 `GoGoGhost/`。该目录同时包含 `Assets/`、`Packages/` 和 `ProjectSettings/`。
2. 打开 `Assets/Scenes/Bootstrap.unity` 并运行。启动检查通过后进入 `MainMenuScene`，选择存档后进入 `Scene_Demo`。
3. 从 Unity 打开 C# 工程。`GoGoGhost.Client` 包含启动和客户端业务，引用纯 C# 枚举库 `GoGoGhost.Shared` 和基础组件库 `GoGoGhost.Framework`。试玩接口仅在编辑器内编译，编辑器工具仍使用 `Assembly-CSharp-Editor`。

## 开发导航

- [脚本](Assets/Scripts/README.md) 按启动、通用枚举、基础设施和客户端功能组织。[SceneNames.cs](Assets/Scripts/Client/Flow/SceneNames.cs) 定义场景名，[SceneFlow.cs](Assets/Scripts/Client/Flow/SceneFlow.cs) 统一加载场景。修改名称时同步核对构建列表和场景测试。
- [玩法](Assets/Scripts/Client/Gameplay/README.md) 的输入、相机、拾取与升级由 [GameRoot](Assets/Scripts/Bootstrap/GameRoot.cs) 在组件初始化时提供依赖。武器、卡槽和未装备卡牌按稳定 ID 恢复。
- [单局流程](Assets/Scripts/Client/Flow/Run/RunManager.cs) 决定保存、推进波次和结算的时机。[检查点服务](Assets/Scripts/Client/Flow/Run/RunCheckpointService.cs) 采集和恢复单局状态，`SaveManager` 读写槽位与备份。
- [物品与卡牌配置](Assets/Scripts/Client/Data/Config/) 维护资产定义和注册列表。[运行时索引](Assets/Scripts/Client/Data/Runtime/) 按 ID 查询，背包和武器的持久化字段见 [存档结构](Assets/Scripts/Client/Data/Local/Save/)。
- [资源](Assets/README.md) 按使用方式分开。`Assets/Res/` 存放普通资源，`Assets/Resources/` 保留动态加载路径，场景位于 `Assets/Scenes/`。
- [UI 框架](Assets/Scripts/Framework/UI/README.md) 负责加载和生命周期，面板注册和具体界面见 [客户端 UI](Assets/Scripts/Client/UI/README.md)。输入配置位于 `Assets/InputSystem_Actions.inputactions`。
- [编辑器工具](Assets/Editor/README.md) 通过[内置 Unity MCP](Packages/com.coplaydev.unity-mcp/README.md) 提供资源检查和独立试玩。回归测试分为 [EditMode](Assets/Editor/Tests/README.md) 与 [PlayMode](Assets/Tests/README.md)。

## 根目录职责

- `Assets/` 包含 Unity 资源、场景、脚本和测试。
- `Packages/` 保存依赖清单、锁文件和内置 MCP 插件。
- `ProjectSettings/` 保存渲染、输入、标签、质量和构建场景配置。
- [项目 Skill](.codex/skills/) 与 `.codex/config.toml` 提供开发流程、知识库和工具连接配置。
- [AGENTS.md](AGENTS.md) 和 [CLAUDE.md](CLAUDE.md) 记录项目开发约束。
- `.claude/` 和 `.vscode/` 存放对应工具的本地配置。

## 编辑规则

- 不要手写编辑 `.unity`、`.prefab`、`.asset` 文件，必须通过 Unity Editor 修改。
- 不要手动创建、编辑或删除 `.meta` 文件，让 Unity Editor 自动维护 GUID。
- 不要改动 `Library/`、`Temp/`、`Logs/`、`UserSettings/`。
- 新增脚本或资源后，回到 Unity Editor 聚焦窗口，让 Unity 自动导入并生成对应 `.meta`。
