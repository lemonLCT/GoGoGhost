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
- `SettingsUiContractTests.cs`：验证设置面板、入口按钮、Prefab 引用与运行时设置消费接口。

测试程序集由 `GoGoGhost.EditorTests.asmdef` 定义，仅在 Unity Editor 中编译和运行。
