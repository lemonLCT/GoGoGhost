# 武器配置与卡牌组合

## weapon-config 配置改了，实战射程、射速或后坐力没变

检索词　WeaponInfo AK47 武器配置 打不远 射程 射速 弹速 attackRange 序列化字段 重复序列化 后坐力 recoilImpulse 换弹

`0fc8802` 将武器属性接入 WeaponInfo。处理一项数值先查当前实例挂载的具体武器类和 WeaponInfo，再看它的读取条件、卡牌和角色倍率，最后看一次真实射击的消耗与命中。

- **射程**　`4310544` 将 AK47.asset 的 attackRange 从 10 调为 200。当前 GunWeapon、AutomaticRifle、StaffWeapon 的准星查询上限取有效弹速 × 存活时间。MeleeWeapon 才明确调用 GetConfiguredAttackRange。该提交证明字段变化，不能单凭它推断步枪命中距离变成 200 米。对照不同距离的实际选中、弹体过期和掩体。
- **参数来源**　有 WeaponInfo 时伤害直接取配置，射速需大于 0，弹速取决于 HasConfiguredProjectileSpeed。GunWeapon 先构造射击上下文，卡牌修改弹体或方向，基础伤害经卡槽再乘持有者倍率。重配射速时也查卡牌和玩家。ConfigureFireStats 区分首次设弹、已有弹量夹取、无限弹。只看 Inspector 默认值容易读错。
- **序列化冲突**　`2cf6c45` 修正重复的 recoilImpulse。基类现在用非序列化 currentRecoilImpulse 存运行值，派生类仍可有自己的序列化 recoilImpulse。新字段要查整个继承链。改名还要经 Unity 回读现有 Prefab 和实例覆盖值。
- **验证边界**　先用 [配置工具](../../gogoghost-game-data/SKILL.md) 查注册值，再用 [战斗模拟](../../gogoghost-combat-sim/SKILL.md) 隔离倍率，最后 [固定靶位](../../gogoghost-scenario/SKILL.md) 观察真实弹药、换弹与伤害。模拟不覆盖资源绑定与弹道。

入口　`WeaponBase.ConfigureFireStats` `WeaponBase.ConfigureRecoil` `WeaponBase.GetConfiguredAttackRange` `GunWeapon.FireShot` `AutomaticRifle.FireShot` `MeleeWeapon.FireShot` `WeaponCardSlots.ModifyDamage`

验证　`AnalysisToolsTests.CardPipelineUsesRegisteredEffectsAndOwnerMultipliers` `AnalysisToolsTests.DamageBreakpointChangesShotCountAndOverkillWithoutEditingTheAsset` `WeaponCardSaveTests.SaveAssets_HaveRuntimePrefabDatabaseAndPlayerBindings`

关联　`weapon-restore` `combat-model` `hit-query` `data-change`

## staff-shot 法杖装元素卡后不追踪，或燃烧尾伤不计玩家

检索词　法杖 追踪 追尾 魔法弹 火卡 冰卡 分裂 灼烧 燃烧 尾伤 元素卡 丢失来源 homing

`5c9a104` 新增法杖，`dd2df98` 修复装卡后丢追踪。将一发拆为**发射载体、轨迹、直接命中、附加效果、死亡归属**，分别找对应对象。卡牌更换效果来源时，仍要保留追踪弹的行为。

1. StaffWeapon.FireShot 把原始 projectilePrefab 和经过卡牌修改的 shotContext.BulletPrefab 分别传给 SpawnProjectile。对象池取原始弹体。若是 HomingMagicProjectile，InitializeMagic 使用射手根初始化，另把效果来源转换为 IProjectileImpactEffect。
2. 追踪弹负责找目标和转向。命中时 OnDamageableHit 委托效果来源。归还时清目标和效果引用。普通枪械的弹体替换路径不能直接套到法杖。
3. **待证风险**　BurningBullet.ApplyImpactEffect 使用自身 Instigator，它来自该弹体的 OwnerRoot。若传入的只是效果预制体引用，它可能没经历本次发射初始化。检查直伤和最后一跳各自的来源，不能仅凭出现燃烧特效认定归属正确。现有 BurnReceivesOriginalInstigator 测试只覆盖状态控制器收到来源之后的行为。

复现时保持同一目标与距离，依次无卡、装燃烧卡、卸卡复用，再比较追踪、命中、状态、尾伤击杀和经验。若 [固定靶位](../../gogoghost-scenario/SKILL.md) 不支持该武器，用真实装备路径复核，单弹诊断不能替代法杖全链路验收。

入口　`BurningCard.ModifyShotContext` `StaffWeapon.FireShot` `StaffWeapon.SpawnProjectile` `HomingMagicProjectile.InitializeMagic` `HomingMagicProjectile.OnDamageableHit` `HomingMagicProjectile.OnPoolReturn` `BurningBullet.ApplyImpactEffect` `EnemyStatusController.ApplyBurn`

验证　`DamageAttributionTests.HomingExplosionAndMelee_UseFlyingBodyWithoutCountingChildSensors` `DamageAttributionTests.EnemyStatusController_BurnReceivesOriginalInstigator`

关联　`weapon-config` `kill-credit` `pool-cycle` `weapon-restore`

## swap-weapon 捡枪、丢枪和 HUD 换绑

检索词　捡枪 拾取 切枪 丢枪 抛物线 E键 R键 武器图标 子弹数量 弹药条不更新

`bf9e8ca` 加入拾取和丢弃，`e9a3c10` 将固定局部抛速改为按抛距、角度等求速度。`34ab17e` 调整弹量显示，`71ded94` 后按当前 Presenter 和 Panel 联查。

1. 默认 E 拾取、R 丢弃，先看组件是否启用、实例键位、玩家的检测层和半径。FindNearestPickup 用 OverlapSphere 找候选，再由 WeaponPickup.CanBePickedUpBy 按武器自己的半径和装备状态过滤。进入玩家检测球未必已经可捡。
2. 手中有枪时先丢旧枪。StopFire、解除订阅、DropFrom 解除父级并启用物理、写入初速度，接着清空引用并通知空手。AttachTo 挂到持枪点，处理父缩放并关闭物理。不要只根据模型仍在场景判断装备结果。
3. PlayerPresenter 在换枪时取消旧武器 AmmoChanged，订阅新武器并刷新图标、ID 和弹量。切枪可能先收到空手再收到新枪。测试 A 开火 → 换 B → 开火 → 丢下 → 再捡 → 重开 HUD，确认图标和弹数只跟随当前武器。读档使用独立重建路径。

**图标或弹数不一致**　旁支 `ac39b76` 曾在 HighFrequencyHudController 使用 HudIcon 和充能值。当前基线沿 PlayerPresenter.RefreshWeaponViewModel 查 WeaponInfo.Icon 和 ItemID。当前弹数来自武器，文本上限优先取正数 AmmoCapacity，否则回退到 MaxAmmoCount。弹格取 AmmoPercent 乘格数向上取整。图标、文字和格数需要分别对照。不要把一格等同于一发。

入口　`PlayerWeaponController.TryEquipNearestWeapon` `PlayerWeaponController.FindNearestPickup` `WeaponPickup.CanBePickedUpBy` `PlayerWeaponController.DropCurrentWeapon` `WeaponPickup.DropFrom` `WeaponPickup.AttachTo` `PlayerPresenter.OnWeaponChanged` `PlayerPresenter.RefreshWeaponViewModel` `PlayerPresenter.ResolveMaxAmmo` `Panel.UpdateWeaponUI` `Panel.RefreshAmmoPips`

验证　用 [游戏状态](../../gogoghost-game-state/SKILL.md) 对比各步当前武器和弹数，拾取、丢弃及抛物轨迹需在可交互场景单验。`TestSencePanelReplacementTests.NewPanel_HasRequiredHealthAndWeaponBindings` 只检查面板绑定。

关联　`weapon-restore` `panel-binding` `weapon-config`
