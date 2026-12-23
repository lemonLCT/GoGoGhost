# Editor Tests 导航

- `RuntimeTestTypes.cs` 按完整类型名在 GoGoGhost.Client、GoGoGhost.Shared 和 GoGoGhost.Framework 中定位运行时类型。
- `RuntimeAssemblyTests.cs` 校验启动、玩法与编辑器试玩接口归属客户端程序集，客户端引用共享层和框架，框架不反向引用业务，共享层不引入 Unity。

- `GameManagerStateTest.cs`：验证游戏状态、输入切换、单局结算与相关运行时契约。
- `MainMenuSceneContractTests.cs` 验证启动、菜单、战斗场景与构建顺序，检查只有 `SceneFlow` 加载场景以及玩法脚本不直接读取 `GameRoot.Instance`。
- `PausePanelPrefabTests.cs`：验证暂停面板 Prefab 与继续按钮引用。
- `DamageAttributionTests.cs`：验证伤害数据契约、最后伤害来源、对象池生命周期、穿透去重、追踪弹与爆炸及近战过滤感应区、灼烧归属、击杀和旧档兼容。
- `PowerLevelingTests.cs`：验证经验曲线、连续升级、无限强化目录和升级选择状态。
- `PowerUiTests.cs`：验证经验 HUD 的事件刷新、三选一面板继承 `BasePanel`、升级状态控制器无轮询，以及 `UIManager` 路由。
- `PowerTestSceneContractTests.cs`：验证 `TestScene` 的玩家 Power、敌人经验奖励、经验 HUD、升级面板 Prefab 与场景控制器引用契约。
- `TestSencePanelReplacementTests.cs`：验证 `TestScene` 的玩家 HUD 结构与引用。
- `SettingsSaveTests.cs`：验证存储注入、全局设置 JSON 往返、备份恢复、默认值、持久化和数值边界。
- `SaveSlotTests.cs`：验证三槽位 JSON、隔离、备份、损坏、清档、删除，以及连续 20 次读写的字段、耗时和文件大小目标。
- `SaveSlotUiContractTests.cs` 验证三槽条目、删除确认、路由和 Prefab 引用，检查重复绑定替换旧回调及禁用时清理。
- `CheckpointLifecycleTests.cs`：验证显式波次启动、单波边界、检查点服务与流程、槽位存储的依赖边界和暂停返回按钮。
- `InventorySaveTests.cs`：验证背包 JSON、容量、槽位索引、实例 ID、缺失物品容错和默认背包重置。
- `PlayerPowerSaveTests.cs`：验证生命、等级经验、强化稳定 ID、未知强化容错、快照独立性及新局重置后重复恢复生命的顺序。
- `WeaponCardSaveTests.cs`：验证武器与卡牌 JSON、只读查询接口、稳定 ID 查找、索引重建、启动校验、卡槽顺序、弹药和运行时 Prefab 重建恢复。
- `SettingsUiContractTests.cs`：验证设置面板、入口按钮、Prefab 引用、运行时设置消费接口及音量、镜头重绑退订。
- `ThirdPersonAimCameraTests.cs`：验证本体触发器、遮挡与连续命中、相机中心瞄准方向、第三人称构图与安全碰撞，以及 Layer、Prefab 和 Scene_Demo 配置契约。
- `AnalysisToolsTests.cs` 验证场景与资产只读、击杀弹数、装填与波次重叠、卡牌和倍率、固定种子复算、超时分位数、候选限制和连续帧统计。
- `ContentToolsTests.cs` 验证面板查询、注册表生成路径和分部类模板、双栏与按钮绑定、换肤限制和配置计划摘要。资源用例检查默认扫描目录、普通资源读取、飞行敌人脚本到 Prefab 的反向引用，以及只读操作是否保留已打开场景。

测试程序集由 `GoGoGhost.EditorTests.asmdef` 定义，仅在 Unity Editor 中编译和运行。
