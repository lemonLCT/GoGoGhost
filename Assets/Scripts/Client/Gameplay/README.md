# 战斗与玩法脚本

路径相对于 `Assets/Scripts/Client/Gameplay/`。[RunManager](../Flow/Run/RunManager.cs) 控制波次与结算，[RunCheckpointService](../Flow/Run/RunCheckpointService.cs) 按背包、强化、玩家、武器顺序恢复。武器卡牌的插槽、背包和具体效果见 [Card/](Card/README.md)。

## 玩家与输入

- `Player/GameplayInputController.cs` 在 `Awake` 接收游戏状态管理器，启用时订阅，禁用时退订。状态切换同步控制移动、武器、相机与鼠标输入。
- `Player/PlayerController.cs` 玩家移动与生命核心，提供局内属性重置、击杀计数与变更事件、生命和击杀数采集与恢复接口。
- `Player/PlayerWeaponController.cs` 玩家武器持有、拾取、丢弃与开火，通过 `IWeaponCatalog` 查找武器和卡牌，装备后刷新属性再恢复弹药。

## 相机

- `Camera/PlayerCameraFollow.cs` 跟随玩家，在 `Start` 绑定设置，重绑时退订旧设置并同步灵敏度与反转 Y。
- `Camera/PlayerCameraProximityFader.cs` 相机接近遮挡物时的淡出处理。

## 伤害与归属

- `Combat/DamageInfo.cs` 一次伤害的数值与来源数据，用于最后一击归属。
- `Combat/IDamageable.cs` 可受伤对象接口，供玩家、敌人、投射物和道具效果统一造成伤害。

## 敌人

- `Enemy/EnemyAttackSlotManager.cs` 敌人围绕目标的攻击站位或攻击槽位协调。
- `Enemy/EnemyBase.cs` 敌人基类，处理生命、受击、死亡、玩家最后一击归属和对象池生命周期。
- `Enemy/BaseMelee/BasicMeleeEnemy.cs` 当前近战敌人，基于 NavMeshAgent 追踪目标，处理攻击、游走、局部绕行、受击和死亡。
- `Enemy/BaseMelee/EnemyMeleeAnimatorDriver.cs` 近战敌人动画参数驱动组件。
- `Enemy/FlyingRanged/FlyingRangedAnimatorDriver.cs` 飞行远程敌人动画参数驱动组件。
- `Enemy/FlyingRanged/FlyingRangedEnemy.cs` 飞行远程敌人实现，处理追踪、射击、游走、受击反应和死亡状态。
- `Enemy/Legacy/BasicMeleeEnemy.cs` 旧近战实现，受 `DISABLED_OLD_BASIC_MELEE_ENEMY` 条件编译保护，默认禁用。

## 波次

- `Wave/EnemySpawner.cs` 由 `RunManager` 显式启动单波，使用对象池生成敌人并广播单波与全局完成事件。

## 状态效果

- `Buff/EnemyStatusController.cs` 敌人状态效果控制。

## 武器

- `Weapon/IWeapon.cs` 武器接口。
- `Weapon/WeaponBase.cs` 武器基类，处理充能、弹药、开火节奏、卡槽容量、运行时属性刷新和检查点弹药恢复。
- `Weapon/Gun/AutomaticRifle.cs` 自动步枪实现，按武器数值与卡牌修正从对象池发射子弹。
- `Weapon/Gun/GunWeapon.cs` 通用枪械武器实现，通过 `WeaponInfo` 区分不同枪械数值。
- `Weapon/Melee/MeleeWeapon.cs` 通用近战武器实现，通过 `WeaponInfo` 区分武士刀、能量刀等数值。
- `Weapon/Staff/StaffWeapon.cs` 法杖武器实现。

## 投射物与命中

- `Projectile/Bullet.cs` 基础子弹与投射物命中效果接口。
- `Projectile/BurningBullet.cs` 燃烧子弹命中效果。
- `Projectile/FreezingBullet.cs` 冰冻子弹命中效果。
- `Projectile/HomingMagicProjectile.cs` 追踪魔法投射物。
- `Projectile/MachineGun Bullet.cs` 机枪子弹兼容实现，文件名包含空格。
- `Projectile/Projectile.cs` 投射物移动、线段碰撞、物理回调及穿透命中去重和对象池生命周期。
- `Projectile/RocketProjectile.cs` 火箭弹投射物。
- `Projectile/WeaponHitQuery.cs` 统一镜头与投射物最近命中查询，识别伤害本体触发器并排除感应区。
- `Projectile/Enemy/EnemyRangedProjectile.cs` 敌方远程投射物，支持对象池生命周期与碰撞伤害。

## 地面拾取

- `Pickup/ItemPickup.cs` 初始化时绑定背包，玩家进入触发范围后将物品加入背包，并保留未能装入的剩余数量。
- `Pickup/WeaponCardPickup.cs` 处理地面卡牌的拾取。
- `Pickup/WeaponPickup.cs` 武器拾取组件。

## 经验与升级

- `Power/Power.cs` 处理局内经验与强化。保留已绑定的 `GameManager`，未指定时从启动层接收，独立场景保留原有查找方式。提供强化快照、按稳定 ID 重放和幂等恢复。
- `Power/PowerExperienceReward.cs` 敌人死亡经验奖励组件，根据最后伤害来源向对应玩家的 `Power` 发放经验。
- `Power/PowerUpgradeDefinition.cs` 一种强化的稳定 ID、效果类型和等级数据集合，并根据当前强化次数生成候选项。
- `Power/PowerUpgradeLevel.cs` 单次强化显示名称、描述和增量数值。
- `Power/PowerUpgradeOption.cs` 某轮三选一中的运行时候选项，关联强化定义、数值和当前显示等级。

经验显示与三选一面板见 [客户端 UI](../UI/README.md)。物品、武器和卡牌的静态定义见 [Config/](../Data/Config/)，共用枚举见 [Shared/Common/](../../Shared/Common/)。
