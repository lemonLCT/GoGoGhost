# Editor Tests 导航

- `GameManagerStateTest.cs`：验证游戏状态、输入切换、单局结算与相关运行时契约。
- `MainMenuSceneContractTests.cs`：验证主菜单、战斗场景与 Build Profile 场景契约。
- `PausePanelPrefabTests.cs`：验证暂停面板 Prefab 与继续按钮引用。
- `DamageAttributionTests.cs`：验证伤害数据契约、最后伤害来源、对象池生命周期与灼烧归属。
- `PowerLevelingTests.cs`：验证经验曲线、连续升级、无限强化目录和升级选择状态。
- `PowerUiTests.cs`：验证经验 HUD 的事件刷新、三选一面板继承 `BasePanel`、升级状态控制器无轮询，以及 `UIManager` 路由。
- `PowerTestSceneContractTests.cs`：验证 `TestScene` 的玩家 Power、敌人经验奖励、经验 HUD、升级面板 Prefab 与场景控制器引用契约。
- `TestSencePanelReplacementTests.cs`：验证 `TestScene` 的玩家 HUD 结构与引用。
- `SettingsSaveTests.cs`：验证全局设置 JSON 往返、备份恢复、默认值、持久化和数值边界。
- `SaveSlotTests.cs`：验证三槽位 JSON、隔离、备份、损坏、清档、删除，以及连续 20 次读写的字段、耗时和文件大小目标。
- `SaveSlotUiContractTests.cs`：验证选档面板脚本、三槽条目、删除确认、UI 路由与 Prefab 引用。
- `CheckpointLifecycleTests.cs`：验证显式波次启动、单波边界、检查点编排依赖和暂停返回按钮。
- `InventorySaveTests.cs`：验证背包 JSON、容量、槽位索引、实例 ID、缺失物品容错和默认背包重置。
- `PlayerPowerSaveTests.cs`：验证生命、等级经验、强化稳定 ID、未知强化容错和重复恢复幂等性。
- `WeaponCardSaveTests.cs`：验证武器与卡牌 JSON、稳定 ID 查询、卡槽顺序、弹药和运行时 Prefab 重建恢复。
- `SettingsUiContractTests.cs`：验证设置面板、入口按钮、Prefab 引用与运行时设置消费接口。
- `ThirdPersonAimCameraTests.cs`：验证相机中心瞄准方向、第三人称构图与安全碰撞，以及 Layer、Prefab 和 Scene_Demo 配置契约。

测试程序集由 `GoGoGhost.EditorTests.asmdef` 定义，仅在 Unity Editor 中编译和运行。
