# Scripts 目录导航

本文件供 AI 和开发者快速定位脚本职责。若本文与实际代码不一致，以代码为准，并优先更新本文。

## Audio

- `AudioManager.cs`：全局音频管理入口，负责播放音乐与音效。

## Combat

- `IDamageable.cs`：可受伤对象接口。

## Enemies

- `EnemyBase.cs`：敌人基类，处理生命、受击、死亡等通用逻辑。
- `BasicMeleeEnemy.cs`：基础近战敌人行为。
- `EnemySpawner.cs`：敌人生成逻辑。
- `EnemyAttackSlotManager.cs`：敌人攻击站位或攻击槽位协调。
- `EnemyStatusController.cs`：敌人状态效果控制。
- `EnemyStatusType.cs`：敌人状态效果类型枚举。

## Player

- `PlayerController.cs`：玩家移动、生命、输入与升级相关核心逻辑。
- `PlayerWeaponController.cs`：玩家当前武器、拾取、丢弃、开火输入与武器订阅。
- `PlayerCameraFollow.cs`：玩家相机跟随。
- `PlayerCameraProximityFader.cs`：相机接近遮挡时的淡出处理。

## Pooling

- `IPoolable.cs`：对象池对象生命周期接口。
- `ObjectPoolManager.cs`：对象池管理器。
- `PoolConfig.cs`：对象池配置数据。
- `PooledObject.cs`：池化对象辅助组件。

## Power

- `Power.cs`：玩家经验、等级、升级选项与属性加成管理。
- `PowerDamageType.cs`：伤害类型枚举。
- `PowerExperienceReward.cs`：经验奖励配置。
- `PowerUpgradeDefinition.cs`：升级定义数据。
- `PowerUpgradeEffectType.cs`：升级效果类型枚举。
- `PowerUpgradeLevel.cs`：升级等级数据。
- `PowerUpgradeOption.cs`：升级选项数据。
- `PowerUpgradePanel.cs`：升级选项 UI 面板。

## GameData/Items

- `ItemsBase.cs`：物品静态数据基类，提供名称、类型、图标、描述、堆叠与使用配置。
- `ItemType.cs`：物品类型枚举。
- `WeaponInfo.cs`：本地静态武器信息资产，记录武器种类、伤害、射击模式、卡槽、弹药与 HUD 预制体。
- `SkillInfo.cs`：本地静态技能信息资产，记录技能类型、伤害、冷却、持续时间、范围、消耗与最大等级。

## GameData/Effects

- `ItemUseContext.cs`：物品使用上下文，携带使用者、目标与背包引用。
- `ItemEffect.cs`：物品效果 ScriptableObject 基类，供药品、道具效果继承。
- `UsableItemInfo.cs`：可使用物品静态数据，组合多个 `ItemEffect` 并控制是否使用后消耗。
- `HealItemEffect.cs`：药品治疗效果，按数值恢复玩家生命。
- `PlayerStatItemEffect.cs`：玩家属性道具效果，支持生命上限、防御、抗性、伤害、攻速与移速加成。
- `DamageTargetItemEffect.cs`：目标伤害道具效果，对目标 `IDamageable` 造成伤害。

## GameData/Inventory

- `InventorySlot.cs`：背包槽位数据，保存物品静态数据引用、数量，并提供名称、类型、图标、描述等读取入口。
- `InventoryManager.cs`：通用背包管理组件，管理槽位列表、容量、添加物品与背包变化事件。
- `InventoryRuntimeData.cs`：背包槽位动态数据基类，用于隔离不同物品类型的运行时状态。
- `InventoryRuntimeDataKind.cs`：背包槽位动态数据类型枚举。
- `InventoryRuntimeDataFactory.cs`：根据静态物品数据创建对应槽位动态数据。
- `WeaponEnhancementRuntimeData.cs`：普通武器强化运行时数据，保存强化等级与普通武器词条。
- `SummonWeaponEnhancementRuntimeData.cs`：召唤武器强化运行时数据，保存强化等级与召唤武器词条。
- `PackageTableStorage.cs`：物品数据表资产，集中保存 `ItemsBase` 静态数据列表。

## UI

- `UIConst.cs`：存储所有 UI 面板名称。
- `BasePanel.cs`：所有 UI 子面板的基础类，提供打开与关闭行为，记录面板名称和是否被移除标识位，不可以修改。
- `UIManager.cs`：UI 面板单例管理器，负责加载、打开、关闭与缓存面板，不可修改。
- `PlayerPanel.cs`：玩家 HUD 面板，承接 `TestSence` 中的 `PlayerHUD`，并提供 GM 菜单测试开关入口。
- `playerHub.cs`：旧的 PlayerHub 空入口，当前不作为 GM 菜单测试目标。
- `EnemyHealthBar.cs`：敌人血条 UI。
- `HighFrequencyHudController.cs`：高频 HUD 刷新，当前负责武器充能、弹药显示与玩家生命显示。
- `WeaponHudBinding.cs`：战斗 HUD 中武器图标、弹药文本与弹药格预制体的引用绑定。

## Weapons

- `IWeapon.cs`：武器接口。
- `WeaponBase.cs`：武器基类，处理充能、弹药、开火节奏、卡槽容量与运行时属性刷新。
- `FireMode.cs`：武器开火模式枚举。

### Weapons/Gun

- `GunWeapon.cs`：通用枪械武器实现，通过 `WeaponInfo` 区分手枪、步枪、狙击枪、霰弹枪、激光枪与火箭筒等数值。
- `AutomaticRifle.cs`：自动步枪实现。
- `RocketLauncher.cs`：火箭筒实现，支持武器卡槽改造发射上下文。
- `WeaponCardSlots.cs`：武器卡槽组件，按 `WeaponInfo` 调整容量，并管理卡牌装备、替换、清空与对子弹上下文的修改。
- `WeaponPickup.cs`：武器拾取组件。

### Weapons/Melee

- `MeleeWeapon.cs`：通用近战武器实现，通过 `WeaponInfo` 区分武士刀、能量刀等数值。

### Weapons/Staff

- `StaffWeapon.cs`：法杖武器实现。

### Weapons/Projectiles

- `Projectile.cs`：投射物基础逻辑。
- `Bullet.cs`：基础子弹。
- `MachineGun Bullet.cs`：机枪子弹。
- `RocketProjectile.cs`：火箭弹投射物。
- `BurningBullet.cs`：燃烧子弹。
- `FreezingBullet.cs`：冰冻子弹。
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

### 希望codex做的事
- `[Header("...")]`中分组的命名"..."，使用中文命令
- 对每个脚本中的属性都要注明其作用和名称
