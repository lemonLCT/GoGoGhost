# Assets 目录导航

## 常用入口

- `Scenes/` 的主流程为 `Bootstrap` → `MainMenuScene` → 选档 → `Scene_Demo`。运行时加载入口见 [SceneFlow](Scripts/Client/Flow/SceneFlow.cs)。`TestScene` 用于回归测试。单局的保存时机和快照处理分别见 [RunManager](Scripts/Client/Flow/Run/RunManager.cs) 和 [RunCheckpointService](Scripts/Client/Flow/Run/RunCheckpointService.cs)。
- [Scripts/](Scripts/README.md) 的 `GoGoGhost.Client` 引用 `GoGoGhost.Shared` 和 `GoGoGhost.Framework`。音频文件、场景和预制体均有独立的资源目录。
- [Editor/](Editor/README.md) 收录编辑器菜单、独立试玩、资源与配置工具、战斗分析和 [EditMode 测试](Editor/Tests/README.md)。
- [Tests/](Tests/README.md) 的 PlayMode 测试覆盖启动、选档、检查点恢复、击杀升级、HUD 和结算。
- `InputSystem_Actions.inputactions` 定义菜单输入动作。
- `Settings/` 保存 URP 管线、渲染器和 Volume 配置。

## 普通资源 Res

使用场景、Prefab 或配置中的对象引用。移动已有资源时通过 Unity Editor 保留 GUID。

- `Res/Audio/BGM/` 保存背景音乐，播放逻辑见 [AudioManager.cs](Scripts/Framework/Audio/AudioManager.cs)。
- `Res/Animation/Enemy/` 保存敌人动画控制器，驱动脚本在 [Gameplay/Enemy/](Scripts/Client/Gameplay/Enemy/)。
- `Res/Materials/` 保存弹药、弹道、法杖等材质。
- `Res/Prefabs/` 按 `Characters/`、`Enemy/`、`Weapon/`、`Projectile/`、`Card/` 和 `MainMenu/` 存放预制体。
- [MainMenu.prefab](Res/Prefabs/MainMenu/MainMenu.prefab) 嵌套按钮组 `MainMenuContent` 和与启动页共用的 `MainMenuBackground`。原始合成图保存在 `Res/UI/`。

## 运行时加载资源 Resources

`Resources.Load` 和 `Resources.LoadAsync` 使用相对于 `Resources/` 的路径。变更路径时需要同步核对代码、注册表与加载测试。

- `Resources/GameData/` 保存物品数据库、武器配置、卡牌和背包测试表。注册列表由配置资产保存，[查询索引](Scripts/Client/Data/Runtime/) 加载时在内存中重建。
- `Resources/Prefabs/` 保存可动态加载的武器和 UI 面板。面板路径见 [客户端注册表](Scripts/Client/UI/Registry/PanelRegistry.cs)。
- `Resources/UI/` 保存玩家 HUD、武器图标和通用 UI 贴图。`MainMenu/` 下的 `TrainingGround.png` 和 `GoGoGhostLogo.png` 分别用作菜单背景和标题。
- `Resources/Animation/` 保存背包槽位的悬停与选中动画。

## 其他目录

- `Fonts/`、`TextMesh Pro/` 提供字体、文本资源与示例脚本。
- `Importer/` 保存 UI 纹理导入预设。
- `Plugins/`、`PureNature/`、`RPGMonsterWave02PBR/` 保留各自的插件与资源包结构。
- `Screenshots/` 保存开发截图，`_Recovery/` 保存 Unity 场景恢复文件。
- `TutorialInfo/` 和 `Readme.asset` 属于 Unity 示例说明。

## 资源编辑规则

- 不要手动创建、编辑或删除 `.meta` 文件。
- 不要手写编辑 `.unity`、`.prefab`、`.asset` 文件。
- 不要改动 `Library/`、`Temp/`、`Logs/`、`UserSettings/`。
- 新增资源后，回到 Unity Editor 聚焦窗口，让 Unity 自动导入并生成 `.meta`。
