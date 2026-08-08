# Scripts 目录导航

本文档用于快速定位脚本职责。若本文与实际代码不一致，以 `.cs` 文件为准，并优先更新本文档。

## 目录总览

- `Audio/`：全局音频播放入口。
- `Combat/`：战斗通用接口。
- `Enemies/`：敌人基础逻辑、近战敌人、飞行远程敌人、生成器、状态效果与动画驱动。
- `GameData/`：静态游戏数据 ScriptableObject、物品数据库与物品效果定义。
- `Inventory/`：运行时背包槽位与背包管理。
- `Managers/`：全局 manager、数据入口、存档入口和游戏状态入口。
- `Player/`：玩家移动、生命、相机、武器持有与输入。
- `Pooling/`：对象池接口、配置和管理器。
- `Power/`：经验、升级选项、升级面板和属性加成。
- `Save/`：存档 DTO 数据结构。
- `UI/`：UI 面板基类、UI 管理器、玩家 HUD 面板和敌人血条。
- `Weapons/`：武器基类、枪械、近战、法杖、投射物和武器卡牌。

## Audio

- `AudioManager.cs`：全局音频管理入口，负责播放背景音乐与音效。

## Combat

- `DamageInfo.cs`：一次伤害的数值与来源数据，用于最后一击归属。
- `IDamageable.cs`：可受伤对象接口，供玩家、敌人、投射物和道具效果统一造成伤害。

## Managers

- `GameRoot.cs`：全局 manager 根入口，统一持有并按顺序初始化 `GameManager`、`DataManager`、`InventoryManager`、`UIManager`、`SaveManager`。
- `GameManager.cs`：游戏整体状态管理，维护游玩、暂停、背包、升级选择与结算状态。
- `DataManager.cs`：静态数据查询入口，当前主要对外提供按 `itemID` 查询 `ItemsBase` 的能力。
- `SaveManager.cs`：存档入口，持有 `DataManager` 与 `InventoryManager` 依赖；当前保存/读取逻辑仍处于注释预留状态。
- `RunManager.cs`：单局流程管理预留入口，计划承载关卡生成、敌人生成、玩家状态等一局内逻辑。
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

- `WeaponInfo.cs`：武器静态数据资产，记录武器种类、投射物类型、伤害、射击模式、弹药、卡槽、HUD Prefab 等配置。
- `SkillInfo.cs`：技能静态数据资产，记录技能类型、伤害、冷却、持续时间、范围、消耗和最大等级。
- `PackageTableStorage.cs`：物品数据表资产，集中保存 `ItemsBase` 静态数据引用列表。

### GameData/Static/Effects

- `ItemUseContext.cs`：物品使用上下文，携带使用者、目标与背包引用。
- `ItemEffect.cs`：物品效果 ScriptableObject 基类，供药品和道具效果继承。
- `UsableItemInfo.cs`：可使用物品静态数据，组合多个 `ItemEffect` 并控制使用后是否消耗。
- `HealItemEffect.cs`：治疗效果，按数值恢复玩家生命。
- `PlayerStatItemEffect.cs`：玩家属性效果，支持生命上限、防御、抗性、伤害、攻速、移速等加成类型。
- `DamageTargetItemEffect.cs`：目标伤害效果，对目标 `IDamageable` 造成伤害。

## Inventory

- `InventoryManager.cs`：运行时背包管理组件，维护容量、槽位列表、背包变化事件，并提供存档数据导入导出入口。
- `InventorySlot.cs`：背包槽位数据，保存静态物品引用、数量和实例 ID。
- `Slot.cs`：通用槽位数据结构，当前作为轻量 slot 模型保留。
- `ItemPickup.cs`：通用地面物品拾取组件，玩家进入触发范围后将物品加入背包，并保留未能装入的剩余数量。

## Save

- `SaveData.cs`：游戏存档总数据结构。
- `Inventory/InventorySave.cs`：背包存档 DTO，包含容量、槽位索引、静态物品 ID、数量和实例 ID。

## Enemies

- `EnemyBase.cs`：敌人基类，处理生命、受击、死亡和对象池生命周期。
- `BasicMeleeEnemy.cs`：旧版近战敌人实现，整文件位于 `DISABLED_OLD_BASIC_MELEE_ENEMY` 条件编译下，默认不参与编译。
- `EnemySpawner.cs`：使用对象池按固定波数生成敌人，并在最后一波全部清空后广播完成事件。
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

- `PlayerController.cs`：玩家移动、生命、受伤、恢复生命、输入和升级相关核心逻辑。
- `PlayerWeaponController.cs`：玩家当前武器、拾取、丢弃、开火输入与武器事件订阅。
- `PlayerCameraFollow.cs`：玩家相机跟随。
- `PlayerCameraProximityFader.cs`：相机接近遮挡物时的淡出处理。
- `GameplayInputController.cs`：监听游戏状态，统一管理玩家移动、武器、相机与鼠标输入。

## Pooling

- `IPoolable.cs`：对象池对象生命周期接口。
- `ObjectPoolManager.cs`：对象池管理器。
- `PoolConfig.cs`：对象池配置数据。
- `PooledObject.cs`：池化对象辅助组件。

## Power

- `Assets/Editor/Tests/DamageAttributionTests.cs`：验证伤害数据契约、最后伤害来源、对象池生命周期与灼烧归属。
- `Assets/Editor/Tests/PowerLevelingTests.cs`：验证经验曲线、连续升级、无限强化目录和升级选择状态。
- `Assets/Editor/Tests/PowerUiTests.cs`：验证经验 HUD 与三选一面板使用事件驱动，不在 `Update` 中轮询。
- `Assets/Editor/Tests/PowerTestSceneContractTests.cs`：验证 `TestScene` 的玩家 Power、敌人经验、经验 HUD 和三选一引用契约。
- `Assets/Tests/PlayMode/PowerUpgradePlayModeTests.cs`：端到端验证 `TestScene` 击杀经验、升级暂停、三选一、属性生效和升级期间延后胜利结算。
- `Power.cs`：玩家经验、等级、升级选项与属性加成管理。
- `PowerDamageType.cs`：伤害类型枚举。
- `PowerExperienceReward.cs`：经验奖励配置。
- `PowerUpgradeDefinition.cs`：升级定义数据。
- `PowerUpgradeEffectType.cs`：升级效果类型枚举。
- `PowerUpgradeLevel.cs`：升级等级数据。
- `PowerUpgradeOption.cs`：升级选项数据。
- `PowerUpgradePanel.cs`：升级选项 UI 面板。

## UI

- `UIConst.cs`：UI 面板名称常量。
- `BasePanel.cs`：UI 子面板基础类，提供打开与关闭行为。
- `UIManager.cs`：UI 面板单例管理器，负责加载、打开、关闭与缓存面板。
- `PlayerPanel/PlayerPanel.cs`：旧版玩家 HUD 面板入口，保留供尚未迁移的 Prefab 或场景使用。
- `PlayerPanel/Panel.cs`：当前 `TestScene` 使用的战斗 HUD，显示玩家生命、当前武器与弹药状态。
- `PlayerPanel/PlayerPresenter.cs`：汇总玩家生命和武器状态，并通过 ViewModel 事件驱动 `Panel` 刷新。
- `PlayerPanel/PlayerHealthHudController.cs`：玩家血条 HUD 控制器，读取 `PlayerController` 的当前生命与最大生命并刷新血条和文本。
- `PlayerPanel/EnemyHealthBar.cs`：敌人血条 UI。
- `Panels/PowerProgressHud.cs`：事件驱动刷新局内等级文本与归一化经验条。
- `Assets/Editor/Tests/TestSencePanelReplacementTests.cs`：验证 `TestScene` 仅使用新 `Panel`，且生命与武器 UI 引用完整。

当前真实脚本树里没有 HighFrequencyHudController 和 WeaponHudBinding；如果需要恢复武器 HUD 动态刷新，需要先确认这些脚本是否应重新加入。
- `Pause/PausePanel.cs`：暂停面板视图，监听继续游戏按钮并请求 GameManager 恢复游戏。
- `Assets/Editor/Tests/PausePanelPrefabTests.cs`：验证暂停面板 Prefab、脚本和继续按钮引用完整。

- `MainMenu/MainMenuController.cs`：主菜单入口控制器，负责开始游戏、黑幕淡出和加载战斗场景。
- `Assets/Editor/Tests/MainMenuSceneContractTests.cs`：验证主菜单、战斗场景和 Build Index 的结构与引用契约。

## Weapons

- `IWeapon.cs`：武器接口。
- `WeaponBase.cs`：武器基类，处理充能、弹药、开火节奏、卡槽容量、运行时属性刷新和通用武器行为。
- `FireMode.cs`：武器开火模式枚举。

### Weapons/Gun

- `GunWeapon.cs`：通用枪械武器实现，通过 `WeaponInfo` 区分不同枪械数值。
- `AutoMaticRifle.cs`：自动步枪实现；文件名为 `AutoMaticRifle.cs`，类名为 `AutomaticRifle`。
- `WeaponCardSlots.cs`：武器卡槽组件，按 `WeaponInfo` 调整容量，并管理卡牌装备、替换、清空和对子弹上下文的修改。
- `WeaponPickup.cs`：武器拾取组件。

### Weapons/Melee

- `MeleeWeapon.cs`：通用近战武器实现，通过 `WeaponInfo` 区分武士刀、能量刀等数值。

### Weapons/Staff

- `StaffWeapon.cs`：法杖武器实现。

### Weapons/Projectiles

- `Projectile.cs`：投射物基础逻辑，包含对象池生命周期。
- `Bullet.cs`：基础子弹与投射物命中效果接口。
- `MachineGun Bullet.cs`：机枪子弹兼容实现，文件名包含空格。
- `RocketProjectile.cs`：火箭弹投射物。
- `BurningBullet.cs`：燃烧子弹命中效果。
- `FreezingBullet.cs`：冰冻子弹命中效果。
- `HomingMagicProjectile.cs`：追踪魔法投射物。

### Weapons/card

- `WeaponCard.cs`：武器卡牌 ScriptableObject 基类。
- `WeaponCardType.cs`：武器卡牌类型枚举：`None`、`Power`、`Urgency`、`Split`、`Burning`、`Freezing`。
- `WeaponCardShotContext.cs`：卡牌修改射击行为时使用的上下文。
- `WeaponCardPickup.cs`：武器卡牌拾取逻辑。
- `WeaponCardInventory.cs`：武器卡牌背包。

### Weapons/card/Cards

- `PowerCard.cs`：伤害增强卡。
- `UrgencyCard.cs`：攻速增强卡。
- `SplitCard.cs`：分裂射击卡。
- `BurningCard.cs`：燃烧效果卡。
- `FreezingCard.cs`：冰冻效果卡。
