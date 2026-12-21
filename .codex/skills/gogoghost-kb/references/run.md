# 开局、状态与波次

## start-flow 从主菜单选档，到战斗和重开

检索词　菜单 选档 加载 进不去 重开 黑屏 初始化 MainMenuScene Scene_Demo TestScene

`9eb35fc` 引入主菜单，`139f238` 接入槽位，`4a62497` 将结算重开目标从 TestScene 改为 Scene_Demo。看到旧测试名先确认实际加载的场景。主菜单开始和结算重开是两条入口，回归要分别走。

1. 主菜单的 GameRoot 在 Awake 去重并跨场景存活。依次初始化 Data → Inventory → Save → Settings → UI，调用 Save.LoadGame 后才初始化 Game。当前 LoadGame 方法体为空，实际读取本局在 RunManager.Start。旧提交 `ddc72b1` 中的 UI 兜底不能作为现有保障，当前 EnsureUIManager 调用已注释。
2. 开始按钮打开 SaveSlotPanel。点击槽位经 HandleSlotSelected 进入 BeginGameFromSlot，防重入、禁按钮、选档、关窗、切 Loading，用 unscaledDeltaTime 淡出，再加载 Scene_Demo。黑屏先区分未选择、重复点击被挡、过渡未完成和进入战斗场景后初始化失败。
3. 结算重开直接关面板、BeginLoading 和加载 Scene_Demo。返回主菜单走 EnterMainMenu。若只从编辑器单开战斗场景，先核对持久 GameRoot 及其序列化引用是否齐全。

入口　`GameRoot.Awake` `GameRoot.InitManagers` `SaveManager.LoadGame` `MainMenuController.HandleStartButtonClicked` `SaveSlotPanel.HandleSlotSelected` `MainMenuController.BeginGameFromSlot` `MainMenuController.FadeAndLoadScene` `GameResultPanel.OnRestartButtonClicked` `RunManager.Start`

验证　`MainMenuSceneContractTests.MainMenuScene_HasGameRootCanvasEventSystemAndBindings` `MainMenuSceneContractTests.BuildSettings_HasMainMenuThenSceneDemoThenTestScene` `SaveSlotUiContractTests.SaveSlotPanelPrefab_HasThreeEntriesAndCompleteBindings`

关联　`slot-recovery` `wave-checkpoint` `panel-binding`

## game-state 时间恢复了，为什么人物、枪或相机还被锁住

检索词　游戏状态 状态机 暂停 背包 卡住 时停 鼠标 光标 输入锁 无法移动 Time.timeScale Inventory Playing

`4a5867d` 和 `80639c1` 先后加入暂停、升级选择。GameManager.ChangeState 先更新 CurrentState，再广播；同状态直接返回。只切面板可见性不会触发这条链。

| 触发 | 进入时 | 正常出口 |
| --- | --- | --- |
| Playing 打开背包、暂停或选强化 | Inventory、Paused 或 ChoosingUpgrade，timeScale 为 0 | 对应的 CloseInventory、Resume、CompleteUpgradeSelection 各自检查来源，回到 Playing，时间恢复到 1 |
| Playing 结算 | GameOver，时间为 0，随后通知 OnGameEnded | BeginLoading 或 EnterMainMenu 恢复时间 |
| 加载完成开局 | StartPlaying 将时间设为 1 | 状态变更时 GameplayInputController 同步玩家、武器、相机 enabled 和光标 |

排查顺序是记录事件前后状态、时间、组件 enabled、鼠标锁定和面板。只在 Playing 打开背包、暂停、选择和结算。OnEnable 订阅状态变化，若订阅晚于事件，要单独验证首帧状态。输入穿透另查本帧谁已消费关闭动作。

入口　`GameManager.ChangeState` `GameManager.OpenInventory` `GameManager.BeginUpgradeSelection` `GameManager.EndGame` `GameplayInputController.HandleGameStateChanged` `GameplayInputController.SetGameplayInputEnabled`

验证　`GameManagerStateTest.GameplayInputController_WhenStateChanges_UpdatesGameplayInput` `GameManagerStateTest.OpenAndCloseInventory_ChangesStateAndTimeScale` `GameManagerStateTest.EndGame_FromPlaying_EntersGameOverAndRaisesDefeatOnce`

关联　`modal-input` `wave-checkpoint`

## wave-checkpoint 存档退出回到波初，最后一波选卡后才胜利

检索词　存档退出 返回菜单 回到这一波开头 检查点 清波 下一波 最后一波 选卡 延迟结算 胜利 失败 刷怪

从 `e767e7f` 的刷怪入口到 `139f238` 的局内检查点，波次的持久化由 RunManager 决定。暂停页“保存并返回”没有即时抓取快照。中途退出应恢复上次检查点，不能用离开瞬间的弹药断言存档错误。

| 边界 | 执行顺序 | 应比较的证据 |
| --- | --- | --- |
| 新局、续局 | 新局重置背包与强化，先保存后 StartPlaying。续局恢复后 StartPlaying，再按起始波回写。最后 BeginRun | 槽号、起始波、生命、击杀、等级、经验、背包、武器和卡牌 |
| 非末波完成 | pendingNextWave = 已完成波 + 1。仅在 Playing 写下一波快照，再 BeginNextWave | 选强化中暂缓，选择完成后检查新波、强化和弹药是否同时更新 |
| 末波完成或玩家死亡 | ChoosingUpgrade 中暂存结果。回 Playing 时待结算优先，CompleteRun 清活动局再 EndGame，防重复 | 胜负各测一次，保留槽位摘要，不能续已结束的局 |

EnemySpawner 只跟踪本波生成的敌人。另放一只场景怪死亡可能增加玩家击杀，不能据此认定推进了波次。用 [自主试玩](../../gogoghost-ai-playtest/SKILL.md) 分别在波中、清波后、最后一次选择后读档，比较同一独立会话中的前后值。

入口　`PausePanel.OnSaveAndReturnButtonClicked` `RunManager.Start` `RunManager.CreateCheckpoint` `EnemySpawner.IsCurrentWaveFinished` `RunManager.HandleWaveCompleted` `RunManager.SaveCheckpointAndBeginNextWave` `RunManager.FinishRun` `RunManager.HandleGameStateChanged` `RunManager.CompleteRun`

验证　`CheckpointLifecycleTests.EnemySpawner_UsesExplicitRunAndWaveBoundaries` `SaveLifecyclePlayModeTests.CheckpointReload_RestoresWaveWeaponAmmoAndCards_ThenVictoryClearsRun` `SaveLifecyclePlayModeTests.NewRun_PlayerDefeat_ClearsActiveRun`

关联　`level-queue` `weapon-restore` `slot-recovery` `kill-credit`

## level-queue 连续升级时保持暂停，恢复强化时先清旧值

检索词　经验溢出 连续升级 三选一 强化等级 升级队列 加成重复 满血 等级重放 Power

`80639c1` 引入升级选择，`ef4b370` 接入通用面板，`139f238` 增加等级恢复。先看 Power 的待选次数和选项，再看面板。击杀、经验、清波各有独立条件。

- 死亡事件经 PowerExperienceReward 从最后伤害来源的父级找 Power。还要核对敌人是否挂载奖励、刷怪器设置的经验和来源。单次获得大量经验时按每级所需的 20 × 当前等级逐级扣减，保留余量。例，1 级从 0 获得 65，跨过 20 和 40，达到 3 级余 5，正常目录下待选两次。
- SelectUpgrade 应用当前选项并记下等级，仍有次数就再次提供选项。队列清空才恢复游戏。没有可选项时也有结束选择的路径。末波同时升级要验证最终结算只来一次。
- 读档先 ResetRunProgress 清玩家派生属性、选项和等级记录，按已知 UpgradeId 逐级重放，未知项告警跳过。再由 RunManager 恢复玩家当前血量与击杀，避免重置加成覆盖存档生命。强化重复恢复已有自动用例，不能把它当作武器卡牌的重复恢复测试。

入口　`EnemySpawner.ConfigureExperienceReward` `PowerExperienceReward.HandleEnemyDied` `Power.ProcessExperienceGain` `Power.GetExperienceRequiredForLevel` `Power.OfferUpgradeOptions` `Power.SelectUpgrade` `Power.RestoreSaveData` `PlayerController.RestoreSaveData`

验证　`PowerLevelingTests.Power_UsesTwentyTimesCurrentLevelAndPreservesOverflow` `PowerLevelingTests.Power_ContinuousSelectionsKeepGamePausedUntilQueueIsEmpty` `PlayerPowerSaveTests.PowerRestore_Twice_IsIdempotentAndPlayerHealthRestoresLast` `PowerUpgradePlayModeTests.TestScene_KillUpgradeChoiceAndDeferredVictoryFlowWorksEndToEnd`

关联　`game-state` `wave-checkpoint` `weapon-restore`
