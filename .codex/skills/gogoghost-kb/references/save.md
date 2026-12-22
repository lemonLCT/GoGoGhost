# 槽位、物品与武器恢复

## slot-recovery 主档损坏如何恢复，为什么不能覆盖坏档

检索词　存档主文件损坏 读档 备份 损坏槽位 三槽 删档 空档 设置保存 settings.json .bak .tmp

`20609de` 建立背包持久化，`139f238` 将本局、槽位和设置分开。先确认是选中的 slot_N.json 还是跨槽共享的 settings.json。只在隔离副本测试损坏和恢复，不要为复现删除用户存档。

- 三个槽分别看主文件、备份。可反序列化且版本匹配、槽号正确、创建与更新时间非空才接纳。任一文件存在但都不可用时显示损坏，拒绝覆盖。两者都缺失才是空槽。通过这层检查仍可能有无法映射的物品 ID。
- SaveManager 通过 ISaveStore 读写。默认 Init 使用 LocalSaveStore，受管试玩切到会话内的 saves 目录，测试可用 InitWithStore 注入单独的存储实例。
- LocalSaveStore 先写临时文件，将旧主文件复制为 .bak，再以临时内容覆盖主文件并删临时文件。这里有多次文件操作，不能假设原子替换。读到备份后再保存会先回写可用数据，再写新数据，使最终备份也可用。
- ClearActiveRun 写回没有活动局的槽位，保留创建信息和摘要。DeleteSlot 删除该槽的主、备、临时文件。设置加载失败经备份回落到默认值，Apply 则更新设置、保存、再发一次 SettingsChanged。换槽不应丢失音量、反转 Y 或灵敏度。

入口　`SaveManager.InitWithStore` `SaveManager.ReadSlot` `SaveManager.TryDeserializeSlot` `SaveManager.WriteSelectedSlot` `LocalSaveStore.Write` `SaveManager.ClearActiveRun` `SaveManager.DeleteSlot` `SaveManager.LoadSettings` `SettingsManager.Apply`

验证　`SettingsSaveTests.SaveManager_UsesInjectedStoreForSettings` `SaveSlotTests.SaveManager_WithBrokenPrimaryAndBackup_MarksSlotCorrupted` `SaveSlotTests.SaveManager_SaveAfterBackupRecovery_KeepsRecoveredSaveAsBackup` `SaveSlotTests.SaveManager_ClearActiveRun_KeepsSlotSummary` `SettingsSaveTests.SettingsManager_Apply_PersistsValuesAndRaisesOneEvent`

关联　`start-flow` `wave-checkpoint` `modal-input` `settings-flow`

## inventory 背包堆叠、实例和缺失物品

检索词　背包容量 道具堆叠 实例ID 药水 物品消耗 剩余数量 槽位下标 丢物品 InstanceID

`748e2f2` 的物品效果、`20609de` 的存档与 `3d1e36d` 的主菜单容量调整需要联查。新局的初始容量和旧档恢复的容量可以不同。

1. ItemPickup 在 Awake 绑定当前背包，只允许玩家及其子节点触发。AddItem 先补已有堆叠再找空槽。有运行时数据的物品按单件占空槽，普通物品受堆叠上限约束。返回值是**没放进去的数量**。例如请求 5 件只放进 3 件，返回 2，拾取现场要确认剩余件数。TryUseItem 先尝试效果，成功且 ConsumeOnUse 才扣数量。
2. 快照保存容量和非空格的下标、ItemID、数量、InstanceID。恢复按存档容量重建空格，再通过 DataManager 按物品索引查当前定义。空 ID、越界、非正数量、缺定义只跳过该条，不应让后续格前移。最终由 InventoryChanged 驱动刷新。
3. 调配置时同时验证新局初始内容、老档有空洞的恢复、缺单个定义、满血使用治疗物品和满包部分拾取。后两项应另做真实交互验证。物品 ID 标识定义，实例 ID 标识个体，显示名不能替代二者。

入口　`GameRoot.InitPickup` `ItemPickup.Init` `ItemPickup.OnTriggerEnter` `InventoryManager.AddItem` `InventoryManager.TryUseItem` `InventoryManager.CaptureSaveData` `InventoryManager.RestoreSaveData` `DataManager.TryGetItem` `InventoryManager.ResetToDefaultInventory`

验证　`SaveLifecyclePlayModeTests.ItemPickup_OnlyPlayerTakesWhatFitsAndHidesWhenEmpty` `InventorySaveTests.InventoryManager_CaptureAndRestore_PreservesCapacityIndexAndInstanceId` `InventorySaveTests.InventoryManager_RestoreWithMissingItem_SkipsOnlyMissingRecord` `InventorySaveTests.InventoryManager_ResetToDefaultInventory_RestoresInitialContents`

关联　`weapon-restore` `data-change`

## weapon-restore 换枪后读档会重复给卡牌效果吗

检索词　换武器 换枪读档 重复给卡牌效果 叠加 两次恢复 弹匣 弹药 装备槽 卡槽 存档 武器重建 丢卡 RuntimePrefab

`bf9e8ca` 的场景拾取、`b33f472` 的武器卡槽和 `139f238` 的读档走不同入口。确认换枪后是否已经写入新的检查点。中途捡到枪就退回菜单，读回旧枪符合波初语义。

| 层 | 存入检查点 | 重新建立或计算 |
| --- | --- | --- |
| 玩家 | 当前生命、击杀、等级、经验、强化 ID 与等级 | RunCheckpointService 先还原背包，Power 重置并重放强化，随后还原生命和击杀，最后恢复武器 |
| 当前武器 | WeaponInfo.ItemID、CurrentAmmoCount | 通过 IWeaponCatalog 查物品并读取 WeaponInfo.RuntimePrefab，实例化并从子层级找 WeaponBase，移走旧武器后装备新实例 |
| 卡牌 | 已装的槽下标与稳定 Card.Id，另存库存卡 ID 顺序 | 按 IWeaponCardLookup 查询卡牌索引，先清空并重建库存卡。装备后清空卡槽，按下标查卡并放置。越界或未知卡跳过，未允许重复时排除其他槽中同 CardType |
| 射击 | 仅存当前弹量 | 恢复槽位后刷新属性，再 RestoreAmmo。终止开火，清除换弹和完成计时，有限弹量按新上限夹取，无限弹量取上限。未保存飞行中的弹体、扳机或装填进度 |

**重复读取**　正常恢复替换容器内容，ModifyDamage 每次从传入的基础伤害依次算。按现有代码推断，同一合法快照重复恢复不会靠追加槽位翻倍。仍须单测新增卡牌的事件副作用和旧武器订阅。Power 的两次重放测试只证明强化路径。建议同一快照读两次，逐次比较卡 ID 顺序、占槽、弹数、一次实发的伤害和 HUD 通知次数。

**失败分支**　空 WeaponId 清掉武器。未知 ID、类型错误、没有 RuntimePrefab 或实例缺 WeaponBase 时保留当前武器，但库存卡已恢复。实例缺槽组件时跳过装卡。遇到部分恢复要逐层检查，不能把能加载场景当成全部成功。

入口　`RunManager.Start` `RunCheckpointService.Restore` `PlayerWeaponController.CaptureSaveData` `PlayerWeaponController.RestoreSaveData` `WeaponCardInventory.RestoreSaveData` `PlayerWeaponController.EquipWeapon` `WeaponCardSlots.RestoreSaveData` `WeaponCardSlots.CanPlaceCardAt` `WeaponCardSlots.ModifyDamage` `WeaponBase.RefreshRuntimeStats` `WeaponBase.RestoreAmmo`

验证　`WeaponCardSaveTests.WeaponRestore_UsesOnlyItemAndCardLookups` `WeaponCardSaveTests.CardContainers_CaptureAndRestore_PreserveSlotsAndStoredOrder` `WeaponCardSaveTests.PlayerWeaponRestore_RebuildsWeaponAndRestoresAmmoAndCards` `WeaponCardSaveTests.SaveAssets_HaveRuntimePrefabDatabaseAndPlayerBindings` `SaveLifecyclePlayModeTests.CheckpointReload_RestoresWaveWeaponAmmoAndCards_ThenVictoryClearsRun`

PlayMode 上述用例进入 TestScene。正式入口 Scene_Demo 的资源和 HUD 仍需经 [独立试玩](../../gogoghost-ai-playtest/SKILL.md) 核对。区分换枪后未过波与换枪后已过波两组。

关联　`wave-checkpoint` `level-queue` `weapon-config` `staff-shot` `swap-weapon`

## settings-flow 音量和相机灵敏度应用后没变，换槽又变了

检索词　设置不生效 音量 BGM 静音 背景音乐 灵敏度 鼠标反转 反转Y 倒转镜头 取消设置 SettingsChanged InvertY

`e767e7f` 加入背景音乐，`139f238` 让音乐和镜头读取全局设置。按控件值、已应用值、磁盘值、运行时消费者四处对照，先确认改变发生在哪一处。

1. SettingsPanel 每次打开都从 GameRoot.Settings 回填。拖动滑条仅改变控件。取消或 Esc 关闭时不写盘。点击应用才创建新设置，音量限制到 0 至 1，灵敏度最低为 0，保存后广播 SettingsChanged 和 MusicVolumeChanged。无有效文件时默认值为音量 1、灵敏度 2、反转关闭。
2. GameRoot 常驻后监听 AudioManager.Starting。每个战斗场景的音源在 Start 播放前由 GameRoot.InitSceneAudio 注入 IMusicSettings。AudioManager.Init 先读取音量，再通过 SetVolume 订阅 MusicVolumeChanged，销毁时退订。比较该实例的 Volume、实际播放的 AudioSource.volume 和曲目播放状态。只看单例是否存在，无法排除场景中还有另一个音源。PlayerCameraFollow 在 Start 通过 GameRoot.InitPlayerCamera 绑定设置，重绑时先退订旧来源。UpdateTargetAngles 将灵敏度乘到 Mouse X 和 Mouse Y 上，反转只改变纵向的符号。灵敏度为 0 或处在输入受限状态时，镜头不动不等于设置未保存。
3. 回归用隔离存档。先取消一次，重开确认原值。再应用一次，从暂停恢复后转动镜头，切场景、换槽并重启复查。若一次应用收到多次通知，查相同实例的 Init 次数、订阅与销毁。事件只发一次和每个消费者只收到一次需分别验证。

入口　`SettingsPanel.OpenPanel` `SettingsPanel.HandleApplyButtonClicked` `SettingsManager.Init` `SettingsManager.Apply` `SaveManager.SaveSettings` `GameRoot.InitSceneAudio` `AudioManager.Start` `AudioManager.Init` `AudioManager.SetVolume` `GameRoot.InitPlayerCamera` `PlayerCameraFollow.Init` `PlayerCameraFollow.HandleSettingsChanged` `PlayerCameraFollow.UpdateTargetAngles`

验证　`SettingsSaveTests.SettingsManager_Apply_ClampsNumericValues` `SettingsSaveTests.SaveManager_LoadSettingsWithBrokenPrimary_LoadsBackup` `SettingsUiContractTests.AudioManager_WhenSettingsApplied_UpdatesSourceVolume` `SettingsUiContractTests.AudioManager_RebindOnlyListensToCurrentSettings` `SaveLifecyclePlayModeTests.MusicVolume_AppliesOnStartAndAfterReenteringCombat` `SettingsUiContractTests.PlayerCameraFollow_WhenSettingsApplied_UpdatesLookSettings` `SettingsUiContractTests.PlayerCameraFollow_RebindOnlyListensToCurrentSettings`

关联　`slot-recovery` `modal-input` `game-state` `start-flow`
