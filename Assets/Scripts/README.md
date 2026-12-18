# Scripts 目录导航

本文档用于快速定位脚本职责。若本文与实际代码不一致，以 `.cs` 文件为准，并优先更新本文档。

## 目录总览

- `Audio/`：全局音频播放入口。
- `Bootstrap/`：构建首场景的启动流程和加载界面。
- `Combat/`：战斗通用接口。
- `Enemies/`：敌人基础逻辑、近战敌人、飞行远程敌人、生成器、状态效果与动画驱动。
- `GameData/`：静态游戏数据 ScriptableObject、物品数据库与物品效果定义。
- `Inventory/`：运行时背包槽位与背包管理。
- `Managers/`：全局 manager、数据入口、存档入口和游戏状态入口。
- `Player/`：玩家移动、生命、相机、武器持有与输入。
- `Pooling/`：对象池接口、配置和管理器。
- `Power/`：经验、升级选项、升级面板和属性加成。
- `Save/`：存档 DTO 数据结构。
- `UI/`：UI 核心加载设施、主菜单、玩家 HUD、背包、暂停和胜负结算界面。
- `Weapons/`：武器基类、枪械、近战、法杖、投射物和武器卡牌。

## Audio

- `AudioManager.cs` 在战斗场景中播放背景音乐并监听常驻 `SettingsManager` 的音量设置。

## Bootstrap

- `Bootstrap.cs` 在 `Bootstrap.unity` 检查场景和管理器，校验静态数据并预加载选档与设置面板，完成后保留 `GameRootManager` 并异步进入 `MainMenuScene`。

## Combat

- `DamageInfo.cs`：一次伤害的数值与来源数据，用于最后一击归属。
- `IDamageable.cs`：可受伤对象接口，供玩家、敌人、投射物和道具效果统一造成伤害。

## Managers

- `GameRoot.cs` 依次初始化游戏状态、静态数据、背包、存档、设置和 UI 管理器，启动检查通过后公开常驻实例。
- `GameManager.cs`：游戏整体状态管理，维护游玩、暂停、背包、升级选择与结算状态。
- `DataManager.cs` 在启动时校验物品和武器卡牌数据库的索引，按 ID 提供静态数据查询。
- `SaveManager.cs` 管理本地设置、三槽存档和备份。玩家选档后由 `RunManager` 读取单局检查点。
- `SettingsManager.cs`：维护当前全局设置，应用设置后写盘并广播设置变化事件。
- `RunManager.cs`：单局流程协调器，按背包、强化、玩家、武器顺序恢复检查点，显式推进波次并在结算时清档。
- `Assets/Editor/Tests/GameManagerStateTest.cs`：验证 GameManager 进入加载、游玩、暂停和恢复时的状态及时间缩放。

## GameData

### GameData/Runtime

- 当前没有 `.cs` 文件，目录作为运行时数据扩展预留。

### GameData/Static/Bullets

- 当前没有 `.cs` 文件，目录作为子弹静态数据扩展预留。

### GameData/Static/Enemies

- 当前没有 `.cs` 文件，目录作为敌人静态数据扩展预留。

### GameData/Static/Items

- `ItemsBase.cs`：物品静态数据基类，提供 `itemID`、名称、类型、图标、描述、堆叠和使用配置。
- `ItemType.cs`：物品类型枚举。
- `ItemDatabase.cs`：物品数据库 ScriptableObject，维护 `ItemsBase` 列表并构建 `itemID -> ItemsBase` 查询字典。

### GameData/Static/Items/ItemDetails

- `WeaponInfo.cs`：武器静态数据资产，记录武器 ID、数值、卡槽、HUD Prefab 和存档恢复使用的运行时 Prefab。
- `SkillInfo.cs`：技能静态数据资产，记录技能类型、伤害、冷却、持续时间、范围、消耗和最大等级。
- `UsableItemInfo.cs`：可使用物品静态数据，组合多个 `ItemEffect` 并控制使用后是否消耗。
- `PackageTableStorage.cs`：物品数据表资产，集中保存 `ItemsBase` 静态数据引用列表。

### GameData/Static/Effects

- `ItemUseContext.cs`：物品使用上下文，携带使用者、目标与背包引用。
- `ItemEffect.cs`：物品效果 ScriptableObject 基类，供药品和道具效果继承。
- `HealItemEffect.cs`：治疗效果，按数值恢复玩家生命。
- `PlayerStatItemEffect.cs`：玩家属性效果，支持生命上限、防御、抗性、伤害、攻速、移速等加成类型。
- `DamageTargetItemEffect.cs`：目标伤害效果，对目标 `IDamageable` 造成伤害。

## Inventory

- `InventoryManager.cs`：运行时背包管理组件，维护容量和槽位，捕获默认背包，并提供带容错的存档采集、恢复与新局重置。
- `InventorySlot.cs`：背包槽位数据，保存静态物品引用、数量和实例 ID。
- `InventorySlotView.cs`：单个背包槽位视图，刷新图标、数量、选中状态和鼠标交互动画，并把点击的槽位索引回传给背包面板。
- `Slot.cs`：通用槽位数据结构，当前作为轻量 slot 模型保留。
- `ItemPickup.cs`：通用地面物品拾取组件，玩家进入触发范围后将物品加入背包，并保留未能装入的剩余数量。

## Save

- `SaveData.cs`：单个槽位的版本、槽位编号、创建更新时间和活动局数据。
- `RunSaveData.cs`：当前局检查点数据，聚合下一波、背包、玩家、强化、武器弹药和卡牌快照。
- `Player/PlayerSaveData.cs`：玩家存档 DTO，保存检查点生命值和本局击杀数，旧存档缺失时从 0 计算。
- `Player/PowerSaveData.cs`：强化存档 DTO，保存等级、经验以及稳定强化 ID 和层数。
- `Weapon/WeaponSaveData.cs`：武器存档 DTO，保存武器 ID、弹药、已装备卡槽索引和未装备卡牌 ID。
- `SaveSlotSummary.cs`：主菜单使用的槽位状态与摘要数据。
- `Inventory/InventorySave.cs`：背包存档 DTO，包含容量、槽位索引、静态物品 ID、数量和实例 ID。

- `LocalSaveStore.cs`：本地 JSON 文件存储器，负责主文件、临时文件、备份读取和删除。
- `SettingsSaveData.cs`：全局设置存档 DTO，保存音乐音量、鼠标灵敏度和反转 Y。

## Enemies

- `EnemyBase.cs`：敌人基类，处理生命、受击、死亡、玩家最后一击归属和对象池生命周期。
- `BasicMeleeEnemy.cs`：旧版近战敌人实现，整文件位于 `DISABLED_OLD_BASIC_MELEE_ENEMY` 条件编译下，默认不参与编译。
- `EnemySpawner.cs`：由 `RunManager` 显式启动单波，使用对象池生成敌人并广播单波与全局完成事件。
- `EnemyAttackSlotManager.cs`：敌人围绕目标的攻击站位或攻击槽位协调。
- `EnemyStatusController.cs`：敌人状态效果控制。
- `EnemyStatusType.cs`：敌人状态效果类型枚举。

### Enemies/BaseMelee

- `BasicMeleeEnemy.cs`：当前近战敌人实现，基于 NavMeshAgent 追踪目标、处理攻击、游走、局部绕行、受击反应和死亡状态。
- `EnemyMeleeAnimatorDriver.cs`：近战敌人动画参数驱动组件。

### Enemies/FlyingRanged

- `FlyingRangedEnemy.cs`：飞行远程敌人实现，处理追踪、射击、游走、受击反应和死亡状态。
- `FlyingRangedAnimatorDriver.cs`：飞行远程敌人动画参数驱动组件。
- `EnemyRangedProjectile.cs`：敌方远程投射物，支持对象池生命周期与碰撞伤害。

## Player

- `PlayerController.cs`：玩家移动与生命核心，提供局内属性重置、击杀计数与变更事件、生命和击杀数采集与恢复接口。
- `PlayerWeaponController.cs`：玩家武器持有、拾取、丢弃与开火，并负责从运行时 Prefab 恢复武器、弹药和卡牌。
- `PlayerCameraFollow.cs`：玩家相机跟随，并响应已应用的鼠标灵敏度与反转 Y 设置。
- `PlayerCameraProximityFader.cs`：相机接近遮挡物时的淡出处理。
- `GameplayInputController.cs`：监听游戏状态，统一管理玩家移动、武器、相机与鼠标输入。

## Pooling

- `IPoolable.cs`：对象池对象生命周期接口。
- `ObjectPoolManager.cs` 按战斗场景的配置预热和管理对象池。
- `PoolConfig.cs`：对象池配置数据。
- `PooledObject.cs`：池化对象辅助组件。

## Power

- `Assets/Editor/Tests/DamageAttributionTests.cs`：验证伤害数据契约、最后伤害来源、对象池生命周期与灼烧归属。
- `Assets/Editor/Tests/PowerLevelingTests.cs`：验证经验曲线、连续升级、无限强化目录和升级选择状态。
- `Assets/Editor/Tests/PowerUiTests.cs`：验证经验 HUD 使用事件驱动，以及三选一面板接入 `BasePanel`、`UIManager` 和状态控制器。
- `Assets/Editor/Tests/PowerTestSceneContractTests.cs`：验证 `TestScene` 的玩家 Power、敌人经验、经验 HUD、升级面板 Prefab 和场景控制器契约。
- `Assets/Tests/PlayMode/PowerUpgradePlayModeTests.cs`：端到端验证 `TestScene` 击杀经验、升级暂停、三选一、属性生效和升级期间延后胜利结算。
- `Power.cs`：局内经验与强化核心，提供强化快照、按稳定 ID 重放和幂等恢复。
- `PowerDamageType.cs`：物理、魔法和真实伤害类型枚举，供玩家受伤减伤逻辑区分伤害类别。
- `PowerExperienceReward.cs`：敌人死亡经验奖励组件，根据最后伤害来源向对应玩家的 `Power` 发放经验。
- `PowerUpgradeDefinition.cs`：一种强化的稳定 ID、效果类型和等级数据集合，并根据当前强化次数生成候选项。
- `PowerUpgradeEffectType.cs`：最大生命、伤害、护甲、魔抗、攻速、移速和主动技能等强化效果类型枚举。
- `PowerUpgradeLevel.cs`：单次强化显示名称、描述和增量数值。
- `PowerUpgradeOption.cs`：某轮三选一中的运行时候选项，关联强化定义、数值和当前显示等级。

## UI

### UI/Core

- `Core/UIConst.cs` 集中声明八个内置面板键。首次生成面板后，`Core/GeneratedPanelRegistry.cs` 补充生成面板的键和路径。
- `Core/UIManager.cs` 通过 `CreatePanelPaths()` 为编辑器和运行时提供同一份注册信息，按键从 `Resources/Prefabs/Panel/` 加载、缓存、打开和关闭面板，维护 Canvas 根节点。

### UI/MainMenu

- `MainMenu/MainMenuController.cs` 处理开始、选档和设置入口，选档后淡出并异步加载战斗场景。直接运行主菜单时先跳转至 `Bootstrap`。
- `Assets/Editor/Tests/MainMenuSceneContractTests.cs` 检查启动场景、管理器和主菜单的绑定以及构建场景顺序。
- `Assets/Tests/PlayMode/SaveLifecyclePlayModeTests.cs` 覆盖启动失败、直接运行菜单、选档、进局、存档恢复和返回主菜单。

### UI/Panels

- `Panels/BasePanel.cs`：受 `UIManager` 管理的面板基类，保存面板键并提供打开、关闭和销毁行为。
- `Panels/Generated/GeneratedDialogPanel.cs` 支持运行时刷新标题、正文、对比栏和按钮，通过 `Selected` 返回选项键。
- `Panels/PlayerPanel/PlayerPanel.cs`：旧版玩家 HUD 面板入口，保留供尚未迁移的 Prefab 或场景使用。
- `Panels/PlayerPanel/Panel.cs`：`Scene_Demo` 与 `TestScene` 的战斗 HUD，显示玩家生命、击杀、武器与弹药。
- `Panels/PlayerPanel/PlayerPresenter.cs`：汇总玩家生命、击杀计数和武器状态，通过 ViewModel 事件驱动 `Panel` 刷新。
- `Panels/PlayerPanel/PlayerHealthHudController.cs`：独立玩家血条控制器，根据玩家生命事件刷新血条和数值文本。
- `Panels/PlayerPanel/EnemyHealthBar.cs`：敌人头顶血条视图，根据敌人生命状态刷新显示。
- `Panels/PlayerPanel/ExpPanel/PowerProgressHud.cs`：独立经验 HUD，订阅 `Power` 的等级与经验事件，刷新 `Lv.N` 和归一化经验条。
- `Panels/PowerUpgrade/PowerUpgradeMenuController.cs`：监听 `ChoosingUpgrade` 状态，并请求 `UIManager` 打开或关闭三选一面板。
- `Panels/PowerUpgrade/PowerUpgradePanel.cs`：可缓存的 `BasePanel` 三选一视图，订阅候选项、刷新三个按钮并把选择提交给 `Power`。
- `Panels/Pause/PauseMenuController.cs`：监听 Esc 和游戏状态，在游玩与暂停之间切换并打开或关闭暂停面板。
- `Panels/Pause/PausePanel.cs`：暂停面板视图，处理继续游戏和打开设置面板。
- `Panels/Settings/SettingsPanel.cs`：全局设置面板，展示当前值，并在应用按钮点击后统一保存和广播设置。
- `Panels/SaveSlot/SaveSlotPanel.cs`：主菜单选档面板，刷新三槽摘要并处理选择、删除确认和关闭。
- `Panels/SaveSlot/SaveSlotEntry.cs`：单个存档槽位视图，显示状态、更新时间、下一波和玩家等级。
- `Panels/Inventory/InventoryMenuController.cs`：监听 Tab、Esc 和游戏状态，控制背包状态及背包面板的打开和关闭。
- `Panels/Inventory/InventoryPanel.cs`：创建背包槽位视图、响应选择与物品变化、显示详情并提交使用物品请求。
- `Panels/GameOverPanel/GameResultUIController.cs`：监听全局结算事件，并根据胜利或失败打开对应结果面板。
- `Panels/GameOverPanel/GameResultPanel.cs`：胜负结果面板视图，处理重新开始和返回主菜单按钮。
- `Panels/GameOverPanel/杀死.cs`：当前为空的占位 MonoBehaviour，没有运行时职责；确认无场景或 Prefab 引用后可另行删除。

### UI 相关测试

- `Assets/Editor/Tests/TestSencePanelReplacementTests.cs`：验证 `TestScene` 仅使用当前 `Panel`，且生命与武器 UI 引用完整。
- `Assets/Editor/Tests/PausePanelPrefabTests.cs`：验证暂停面板 Prefab、脚本和继续按钮引用完整。
- `Assets/Editor/Tests/PowerUiTests.cs`：验证经验 HUD 的事件刷新，以及三选一面板的 UI 框架生命周期。
- `Assets/Editor/Tests/PowerTestSceneContractTests.cs`：验证 `TestScene` 中玩家 Power、敌人经验奖励、经验 HUD 和三选一引用契约。

## Weapons

- `IWeapon.cs`：武器接口。
- `WeaponBase.cs`：武器基类，处理充能、弹药、开火节奏、卡槽容量、运行时属性刷新和检查点弹药恢复。
- `FireMode.cs`：武器开火模式枚举。

### Weapons/Gun

- `GunWeapon.cs`：通用枪械武器实现，通过 `WeaponInfo` 区分不同枪械数值。
- `AutoMaticRifle.cs`：自动步枪实现；文件名为 `AutoMaticRifle.cs`，类名为 `AutomaticRifle`。
- `WeaponCardSlots.cs`：武器卡槽组件，管理卡牌装备及效果，并按槽位索引采集和恢复稳定卡牌 ID。
- `WeaponPickup.cs`：武器拾取组件。

### Weapons/Melee

- `MeleeWeapon.cs`：通用近战武器实现，通过 `WeaponInfo` 区分武士刀、能量刀等数值。

### Weapons/Staff

- `StaffWeapon.cs`：法杖武器实现。

### Weapons/Projectiles

- `Projectile.cs`：投射物移动、线段碰撞、物理回调及穿透命中去重和对象池生命周期。
- `WeaponHitQuery.cs` 统一镜头与投射物最近命中查询，识别伤害本体触发器并排除感应区。
- `Bullet.cs`：基础子弹与投射物命中效果接口。
- `MachineGun Bullet.cs`：机枪子弹兼容实现，文件名包含空格。
- `RocketProjectile.cs`：火箭弹投射物。
- `BurningBullet.cs`：燃烧子弹命中效果。
- `FreezingBullet.cs`：冰冻子弹命中效果。
- `HomingMagicProjectile.cs`：追踪魔法投射物。

### Weapons/card

- 目录内卡牌基类、数据库、背包、拾取与射击上下文见 `Weapons/card/README.md`。

### Weapons/card/Cards

- `PowerCard.cs`：伤害增强卡。
- `UrgencyCard.cs`：攻速增强卡。
- `SplitCard.cs`：分裂射击卡。
- `BurningCard.cs`：燃烧效果卡。
- `FreezingCard.cs`：冰冻效果卡。

## Unity MCP

- `Packages/com.coplaydev.unity-mcp/Editor/GoGoGhost/GoGoGhostStatus.cs` 提供当前工程、编辑器状态与最近一轮真实编译结果。
- `Playtest/CombatTelemetry.cs` 为编辑器试玩暴露可解除的瞄准、发射、运动、碰撞、伤害和死亡观测点。
- `Playtest/GoGoGhostInput.cs` 在编辑器受管试玩中提供按帧的旧输入读数和独立存档目录，正常游玩沿用 Unity 输入。
- `Assets/Editor/Playtest/GoGoGhostPlaySession.cs` 通过 `Bootstrap` 启动独立试玩，管理会话归属、错误采集、超时退出和原启动场景的恢复。
- `Assets/Editor/Playtest/GoGoGhostGameState.cs` 按需采集战斗、镜头、瞄准角差、波次、升级选择、HUD 和当前 UI 的只读快照。
- `Assets/Editor/Playtest/GoGoGhostCommands.cs` 处理移动、跳跃、转向、开火、虚拟键盘、按钮命中检查、生成面板预览和 Game View 截图。
- `Assets/Editor/Content/ContentTools.cs` 检查工程、编辑器状态和请求摘要，限定写入范围。
- `Assets/Editor/Content/PanelTools.cs` 检查面板注册、字段和布局，生成对话框、双栏对比面板、字体补集和注册代码。
- `Assets/Editor/Content/PanelSkin.cs` 按准确的节点路径更换图片和文字配色并复查绑定。
- `Assets/Editor/Content/GameDataTools.cs` 读取游戏配置与数据库，检查登记、关联和字段值。
- `Assets/Editor/Content/DataBatch.cs` 计划和执行配置修改，创建独立武器 Prefab 并登记新 ID。
- `Assets/Editor/Content/ResourceAudit.cs` 扫描场景、Prefab、序列化引用、重复资源与导入设置，可按静态依赖扩展扫描范围。
- `Assets/Editor/Diagnostics/GoGoGhostScenario.cs` 在受管试玩中固定现有敌人，应用指定枪械与卡牌。
- `Assets/Editor/Diagnostics/GoGoGhostCombatTrace.cs` 记录逐发弹道交点、命中来源、掉血与玩家击杀归属。
- `Assets/Editor/Diagnostics/GoGoGhostAnimator.cs` 只读检查敌人动画图、驱动字段和运行时状态。
- `Assets/Editor/Analysis/CombatScenario.cs` 读取刷怪波次和武器配置，解析卡牌修正、弹匣和临时参数。
- `Assets/Editor/Analysis/CombatSimulation.cs` 用固定种子模拟命中、装填与清波，统计首杀、超时、伤害和浪费。
- `Assets/Editor/Analysis/BalanceAnalysis.cs` 以首组配置为基准对比候选，检查目标区间并输出配置预览请求。
- `Assets/Editor/Analysis/PerformanceProbe.cs` 在受管试玩中采集连续帧、射击时间、敌人净掉血与性能计数器。
- `Assets/Editor/Tests/AnalysisToolsTests.cs` 校验场景读取、战斗模型、数值阈值、性能分位数和资产只读性。
- `Assets/Editor/Tests/ContentToolsTests.cs` 验证面板生成与换肤、配置计划、写入保护和只读扫描。
