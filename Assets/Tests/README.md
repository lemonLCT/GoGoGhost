# Tests 目录导航

- `PlayMode/PowerUpgradePlayModeTests.cs`：在真实运行时场景流程中验证击杀经验、升级暂停、`UIManager` 动态三选一、强化生效、恢复战斗和升级期间延后胜利结算。
- `PlayMode/SaveLifecyclePlayModeTests.cs` 在真实场景中验证启动、选档、暂停返回、新局检查点、音乐音量、击杀与 HUD 重新绑定、下一波重载、武器卡牌恢复和胜负清档。`GameResult_DefeatRestartsAndVictoryReturnsToMenu` 通过结算按钮验证失败重开和胜利返回主菜单。
