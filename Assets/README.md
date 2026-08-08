# Assets 目录导航

本文档用于快速定位 Unity 资源目录。若本文与真实资源树不一致，以真实文件为准，并优先更新本文档。

## 顶层目录与文件

- `_Recovery/`：Unity 自动恢复产生的场景文件，通常不主动修改。
- `Art/`：美术与 UI 图片资源。
- `Audio/`：音频文件与相关资源。
- `Editor/`：仅 Unity Editor 使用的脚本，例如 NavMesh 烘焙辅助、GM 菜单与编辑器测试入口。
- `Fonts/`：字体资源。
- `Importer/`：资源导入预设，当前保存 UI 纹理的 `UITextureImporter.preset`。
- `Materials/`：运行时材质资源，例如子弹、法杖、弹道等材质。
- `Plugins/`：第三方或本地插件内容。
- `Prefab/`：Unity 预制体资源。禁止手写编辑 `.prefab` 文件，必须通过 Unity Editor 修改。
- `PureNature/`：自然场景相关资源包。
- `Resources/`：运行时通过 `Resources.Load` 路径加载的资源。
- `RPGMonsterWave02PBR/`：怪物模型与贴图资源包。
- `Scenes/`：Unity 场景与场景附属资源。禁止手写编辑 `.unity` 文件，必须通过 Unity Editor 修改。
- `Screenshots/`：开发过程截图与 HUD 检查截图。
- `Scripts/`：游戏逻辑脚本，详见 `Assets/Scripts/README.md`。
- `Settings/`：URP、渲染器、Volume、NavMesh 等项目资源配置，改动前需要确认影响范围。
- `TextMesh Pro/`：TextMesh Pro 资源与示例脚本。
- `Tests/`：项目自动化测试，当前包含局内杀敌升级 PlayMode 验收。
- `TutorialInfo/`：Unity 示例 Readme 与教程辅助资源。
- `InputSystem_Actions.inputactions`：新输入系统动作配置。
- `Readme.asset`：Unity 项目内置 Readme 资源。

## Resources 子目录

- `Resources/GameData/`：运行时可加载的静态数据资产，例如物品数据库、武器配置和背包测试表。
- `Resources/Prefabs/`：运行时可加载的 Prefab，例如地面武器和 UI 面板 Prefab。
- `Resources/UI/`：运行时可加载的 UI 图片资源，例如玩家 HUD、武器图标、通用圆角贴图。

当前真实资源树没有 `Assets/GameData/` 目录；静态数据资产位于 `Assets/Resources/GameData/`。如果后续移动资源位置，需要同步更新这里和依赖 `Resources.Load` 的代码。

## Editor 脚本

- `Editor/BakeNavMeshByLayer.cs`：通过 `Tools/NavMesh/Bake Map And Obstacle Layers` 菜单打开 `SampleScene`，按 Map 与 Obstacle 层烘焙并保存 NavMesh 数据。
- `Editor/GMCmds.cs`：提供打开和关闭玩家 HUD 的 GM 菜单命令。
- `Editor/InventoryCmds.cs`：当前为空的背包编辑器命令占位组件，没有实际功能。
- `Editor/Tests/`：EditMode 测试目录，逐个测试文件的职责见 `Assets/Editor/Tests/README.md`。

## 测试脚本

- `Tests/PlayMode/PowerUpgradePlayModeTests.cs`：从真实 `TestScene` 流程验证击杀经验、升级暂停、三选一、强化生效和延后结算；详见 `Assets/Tests/README.md`。

## 资源编辑规则

- 不要手动创建、编辑或删除 `.meta` 文件。
- 不要手写编辑 `.unity`、`.prefab`、`.asset` 文件。
- 不要改动 `Library/`、`Temp/`、`Logs/`、`UserSettings/`。
- 新增资源后，回到 Unity Editor 聚焦窗口，让 Unity 自动导入并生成 `.meta`。
