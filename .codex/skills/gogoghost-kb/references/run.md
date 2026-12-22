# 开局、状态与波次

## start-flow 从 Bootstrap 启动到主菜单选档、战斗和重开

检索词　菜单 选档 加载 进不去 重开 黑屏 初始化 启动失败 构建顺序 GameRoot Bootstrap MainMenuScene Scene_Demo TestScene SceneNames SceneFlow 场景切换 重复选档 失败重开 胜利返回 胜利重开 失败返回

`9eb35fc` 引入主菜单，`139f238` 接入槽位，`4a62497` 将结算重开目标从 TestScene 改为 Scene_Demo。`0151930` 将常驻管理器移到 Bootstrap。构建场景顺序为 Bootstrap → MainMenuScene → Scene_Demo → TestScene。主菜单开始和结算重开要分别回归。

1. Bootstrap.Start 检查主菜单与战斗场景能否加载。没有常驻实例时，GameRoot.InitManagers 检查管理器绑定，依次初始化 Game → Data → Inventory → Save → Settings → UI。初始化 UI 时将客户端 PanelRegistry 创建的路径表传给框架层的 UIManager。选档和设置面板预加载成功后，GameRoot.MakePersistent 才保留根节点并公开实例。启动失败时查看启动界面和异常日志，旧提交 `ddc72b1` 的 UI 兜底已移除。
2. 启动检查通过后由 SceneFlow.LoadMainMenuAsync 异步进入 MainMenuScene。菜单场景自身不放 GameRoot。直接运行主菜单且没有常驻实例时，MainMenuController.OnEnable 禁用按钮，经 SceneFlow.LoadBootstrapAsync 补走启动检查。已有实例时进入主菜单状态并绑定按钮。
3. 开始按钮打开 SaveSlotPanel，菜单通过 BindSlotSelected 传入 MainMenuController.BeginGameFromSlot。菜单只接受首次选择并禁用按钮。SceneFlow.BeginGameFromSlot 依次选定槽号、关闭选档面板、进入 Loading。黑屏时先查当帧的 SelectedSlot 和游戏状态，再查菜单用 unscaledDeltaTime 淡出后是否调用 LoadGameplayAsync，最后查 RunManager.Start 能否读取本局。
4. 暂停和结算按钮先关闭各自面板。返回时 SceneFlow.ReturnToMainMenu 先调用 EnterMainMenu，再同步加载 MainMenuScene，复用常驻实例。结算重开时 SceneFlow.RestartGame 先调用 BeginLoading，再同步加载 Scene_Demo。胜利、失败都要分别测重开和返回，核对时间恢复到 1。

`c0a0b56` 统一场景加载和选档回调。`07ee785` 将场景名集中到 `Assets/Scripts/Client/Flow/SceneNames.cs`。同目录的 SceneFlow 集中调用场景加载接口，不保存当前槽号、游戏状态或面板引用。追查波初快照和结算清档时查 RunManager。若只从编辑器单开战斗场景，先核对持久 GameRoot 及其序列化引用是否齐全。

入口　`Bootstrap.Start` `GameRoot.InitManagers` `GameRoot.MakePersistent` `SceneFlow.LoadMainMenuAsync` `MainMenuController.OnEnable` `SceneFlow.LoadBootstrapAsync` `MainMenuController.HandleStartButtonClicked` `SaveSlotPanel.BindSlotSelected` `MainMenuController.BeginGameFromSlot` `SceneFlow.BeginGameFromSlot` `MainMenuController.FadeAndLoadScene` `SceneFlow.LoadGameplayAsync` `RunManager.Start` `SaveManager.TryLoadActiveRun` `PausePanel.OnSaveAndReturnButtonClicked` `GameResultPanel.OnRestartButtonClicked` `SceneFlow.RestartGame` `GameResultPanel.OnMainMenuButtonClicked` `SceneFlow.ReturnToMainMenu`

验证　`MainMenuSceneContractTests.Bootstrap_OwnsTheConfiguredGameRootAndStartupView` `MainMenuSceneContractTests.MainMenuScene_HasCanvasEventSystemAndBindingsWithoutGameRoot` `MainMenuSceneContractTests.BuildSettings_StartsAtBootstrapThenMenuDemoAndTestScene` `MainMenuSceneContractTests.RuntimeSceneLoads_OnlyUseSceneFlow` `SaveLifecyclePlayModeTests.MainMenu_WithoutRoot_RunsBootstrapBeforeEnablingStart` `SaveLifecyclePlayModeTests.Bootstrap_StartFromSlotAndReturn_KeepsOneRootAndRebindsMenuPanels` `SaveLifecyclePlayModeTests.MainMenu_RepeatedSelectionKeepsFirstSlot` `SaveLifecyclePlayModeTests.SceneFlow_RestartAndReturnRestoreTimeBeforeSceneChange` `SaveLifecyclePlayModeTests.GameResult_DefeatRestartsAndVictoryReturnsToMenu` `SaveLifecyclePlayModeTests.GameResult_VictoryRestartsAndDefeatReturnsToMenu` `SaveSlotUiContractTests.UiRouting_DeclaresSaveSlotPanelAndMainMenuSlotEntry`

关联　`slot-recovery` `wave-checkpoint` `panel-binding` `rebind-list` `game-state`

## game-state 时间恢复了，为什么人物、枪或相机还被锁住

检索词　游戏状态 状态机 暂停 背包 卡住 时停 鼠标 光标 输入锁 无法移动 Time.timeScale Inventory Playing

`4a5867d` 和 `80639c1` 先后加入暂停、升级选择。GameManager.ChangeState 先更新 CurrentState，再广播；同状态直接返回。只切面板可见性不会触发这条链。

| 触发 | 进入时 | 正常出口 |
| --- | --- | --- |
| Playing 打开背包、暂停或选强化 | Inventory、Paused 或 ChoosingUpgrade，timeScale 为 0 | 对应的 CloseInventory、Resume、CompleteUpgradeSelection 各自检查来源，回到 Playing，时间恢复到 1 |
| Playing 结算 | GameOver，时间为 0，随后通知 OnGameEnded | BeginLoading 或 EnterMainMenu 恢复时间 |
| 加载完成开局 | StartPlaying 将时间设为 1 | 状态变更时 GameplayInputController 同步玩家、武器、相机 enabled 和光标 |

排查顺序是记录事件前后状态、时间、组件 enabled、鼠标锁定和面板。只在 Playing 打开背包、暂停、选择和结算。OnEnable 订阅状态变化，若订阅晚于事件，要单独验证首帧状态。输入穿透另查本帧谁已消费关闭动作。

常驻根通过组件初始化事件提供场景依赖，并在销毁时统一退订。输入在 Awake 绑定，再由 OnEnable 订阅状态，OnDisable 退订。核对旧根是否已销毁，避免多个根重复响应。

入口　`GameRoot.InitGameplayInput` `GameplayInputController.Init` `GameManager.ChangeState` `GameManager.OpenInventory` `GameManager.BeginUpgradeSelection` `GameManager.EndGame` `GameplayInputController.HandleGameStateChanged` `GameplayInputController.SetGameplayInputEnabled`

验证　`MainMenuSceneContractTests.Gameplay_DoesNotLookUpThePersistentRoot` `SaveLifecyclePlayModeTests.GameplayInput_PauseAndCameraSettingsSurviveSceneReload` `GameManagerStateTest.GameplayInputController_WhenStateChanges_UpdatesGameplayInput` `GameManagerStateTest.OpenAndCloseInventory_ChangesStateAndTimeScale` `GameManagerStateTest.EndGame_FromPlaying_EntersGameOverAndRaisesDefeatOnce`

关联　`modal-input` `wave-checkpoint`

## wave-checkpoint 存档退出回到波初，最后一波选卡后才胜利

检索词　存档退出 返回菜单 暂停返回 续局弹药 回到这一波开头 检查点 快照 新局重置 RunCheckpointService 清波 下一波 最后一波 选卡 延迟结算 胜利 失败 刷怪

从 `e767e7f` 的刷怪入口到 `139f238` 的局内检查点，RunManager 决定写入时机。RunCheckpointService 负责新局重置、采集和恢复，SaveManager 负责写槽与备份。暂停页“保存并返回”关闭面板后调用 SceneFlow.ReturnToMainMenu，不会即时抓取快照。记录检查点弹药，波中耗弹后返回菜单，重选同一槽，核对恢复的是检查点弹药。

| 边界 | 执行顺序 | 应比较的证据 |
| --- | --- | --- |
| 新局、续局 | 新局重置背包与强化，先保存后 StartPlaying。续局恢复后 StartPlaying，再按起始波回写。最后 BeginRun | 槽号、起始波、生命、击杀、等级、经验、背包、武器和卡牌 |
| 非末波完成 | pendingNextWave = 已完成波 + 1。仅在 Playing 写下一波快照，再 BeginNextWave | 选强化中暂缓，选择完成后检查新波、强化和弹药是否同时更新 |
| 末波完成或玩家死亡 | ChoosingUpgrade 中暂存结果。回 Playing 时待结算优先，CompleteRun 清活动局再 EndGame，防重复 | 胜负各测一次，保留槽位摘要，不能续已结束的局 |

EnemySpawner 只跟踪本波生成的敌人。另放一只场景怪死亡可能增加玩家击杀，不能据此认定推进了波次。用 [自主试玩](../../gogoghost-ai-playtest/SKILL.md) 分别在波中、清波后、最后一次选择后读档，比较同一独立会话中的前后值。

入口　`PausePanel.OnSaveAndReturnButtonClicked` `RunManager.Start` `RunCheckpointService.ResetForNewRun` `RunCheckpointService.Capture` `RunCheckpointService.Restore` `SaveManager.SaveCheckpoint` `EnemySpawner.IsCurrentWaveFinished` `RunManager.HandleWaveCompleted` `RunManager.SaveCheckpointAndBeginNextWave` `RunManager.FinishRun` `RunManager.HandleGameStateChanged` `RunManager.CompleteRun`

验证　`CheckpointLifecycleTests.EnemySpawner_UsesExplicitRunAndWaveBoundaries` `SaveLifecyclePlayModeTests.Pause_ReturnKeepsCheckpointAndResumesSavedAmmo` `SaveLifecyclePlayModeTests.CheckpointReload_RestoresWaveWeaponAmmoAndCards_ThenVictoryClearsRun` `SaveLifecyclePlayModeTests.NewRun_PlayerDefeat_ClearsActiveRun` `PlayerPowerSaveTests.Checkpoint_CapturesDetachedSnapshotWithoutWritingASlot` `SaveLifecyclePlayModeTests.WaveClear_OnlyLastUpgradeSavesAndStartsNextWave` `SaveLifecyclePlayModeTests.DeferredDefeat_PrecedesNextWaveAndClearsOnlyOnce`

关联　`level-queue` `weapon-restore` `slot-recovery` `kill-credit` `start-flow`

## level-queue 连续升级时保持暂停，恢复强化时先清旧值

检索词　经验溢出 连续升级 三选一 强化等级 升级队列 加成重复 满血 等级重放 Power

`80639c1` 引入升级选择，`ef4b370` 接入通用面板，`139f238` 增加等级恢复。先看 Power 的待选次数和选项，再看面板。击杀、经验、清波各有独立条件。

- 死亡事件经 PowerExperienceReward 从最后伤害来源的父级找 Power。还要核对敌人是否挂载奖励、刷怪器设置的经验和来源。单次获得大量经验时按每级所需的 20 × 当前等级逐级扣减，保留余量。例，1 级从 0 获得 65，跨过 20 和 40，达到 3 级余 5，正常目录下待选两次。
- SelectUpgrade 应用当前选项并记下等级，仍有次数就再次提供选项。队列清空才恢复游戏。没有可选项时也有结束选择的路径。末波同时升级要验证最终结算只来一次。
- 读档先 ResetRunProgress 清玩家派生属性、选项和等级记录，按已知 UpgradeId 逐级重放，未知项告警跳过。再由 RunCheckpointService 恢复玩家当前血量与击杀，避免重置加成覆盖存档生命。强化重复恢复已有自动用例，不能把它当作武器卡牌的重复恢复测试。

Power 优先使用 Inspector 已指定的 GameManager。没有指定时在 Awake 接收常驻实例，独立运行时仍可在场景查找。升级暂停及延迟结算的时机不变。

入口　`GameRoot.InitPower` `Power.Init` `Power.ResolveReferences` `EnemySpawner.ConfigureExperienceReward` `PowerExperienceReward.HandleEnemyDied` `Power.ProcessExperienceGain` `Power.GetExperienceRequiredForLevel` `Power.OfferUpgradeOptions` `Power.SelectUpgrade` `Power.RestoreSaveData` `PlayerController.RestoreSaveData`

验证　`PowerLevelingTests.Power_UsesTwentyTimesCurrentLevelAndPreservesOverflow` `PowerLevelingTests.Power_ContinuousSelectionsKeepGamePausedUntilQueueIsEmpty` `PlayerPowerSaveTests.PowerRestore_Twice_IsIdempotentAndPlayerHealthRestoresLast` `PlayerPowerSaveTests.Checkpoint_RestoresBonusesBeforeHealthAndResetsNewRun` `PowerUpgradePlayModeTests.TestScene_KillUpgradeChoiceAndDeferredVictoryFlowWorksEndToEnd`

关联　`game-state` `wave-checkpoint` `weapon-restore`
