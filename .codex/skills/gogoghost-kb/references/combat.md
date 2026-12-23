# 瞄准、伤害、归属与实测证据

## hit-query 飞行恶魔对准却漏命中

检索词　飞行怪 飞行恶魔 准星 打不中 打不准 未命中 瞄不准 碰撞体 漏命中 感应器 穿透 弹道 触发器 射线 遮挡 墙 第三人称 相机

`44592d0` 调整第三人称瞄准和相机避障，`f3af2fd` 统一相机与弹丸的命中筛选。按同一目标、同一发射序号比较以下四层。池化对象 ID 会复用。

| 观察 | 解释与下一步 |
| --- | --- |
| aimOnTarget 为真，selectedTarget 为假 | 几何上对准，实际最近点可能是掩体。核对层、开火者根、子感应区和本体。飞行本体是触发器，不能一律忽略 Trigger |
| 选中目标，枪口方向偏离 | 视口中心射线无命中时沿中心方向，有命中时从枪口指向命中点。贴墙时分别验证相机位置、瞄准线和枪口前方的遮挡 |
| pathCrossedTarget 为真但没有 impact | 预测线段只检查目标，仍可能先撞墙。用实际 Update 位移和 stepAtCrossing 对齐 sweep、trigger、collision 三个入口，检查穿透集合 |
| 有 impact 但未扣血 | 按 damageFrame、剩余生命、是否已死亡及同一发是否已伤过该对象核实。出现伤害后转查最后一击 |

WeaponHitQuery 接纳实体遮挡物。触发器要求**同节点**有存活的 IDamageable，子感应器即使父级可受伤也应被过滤。Nearest 排除自身、已穿透目标，再选最近。NonAlloc 缓冲刚好装满时扩容重查，因为此时不能保证已有最近点。回归须同时保留能打中本体、不能隔墙打、同发不重复伤害、再次租用可命中四项。

入口　`PlayerCameraFollow.GetCollisionAdjustedDistance` `WeaponBase.GetCameraAimDirection` `WeaponHitQuery.IsBodyOrObstacle` `WeaponHitQuery.Nearest` `Projectile.TryGetContinuousHit` `Projectile.HandleColliderEntry` `Projectile.TryDamage`

验证　`ThirdPersonAimCameraTests.CameraAndSweep_SelectFlyingHitboxThroughSensorsAndRespectSolidCover` `ThirdPersonAimCameraTests.CameraAimDirection_WithoutHit_ReturnsExactCenterRayDirection` `DamageAttributionTests.PiercingShot_IgnoresSensorsAndRepeatedContactsUntilRentedAgain` `DamageAttributionTests.HomingExplosionAndMelee_UseFlyingBodyWithoutCountingChildSensors`

关联　`kill-credit` `trace-evidence` `pool-cycle`

## kill-credit 出现伤害，击杀没算，HUD 不变

检索词　最后一击 击杀归属 击杀统计 烧死 不算我的击杀 没加击杀 漏计 击杀没算 HUD 不变 击杀数 死亡 灼烧 经验不涨 lastDamageByPlayer credited hudKillText

`80639c1` 引入伤害来源和经验链，`f3af2fd` 补齐玩家计数、显示和存档。确定是同一敌人的同一条命，再查以下分界。

1. **伤害**　EnemyBase 只在实际减血大于零时更新 LastDamageInstigator。float 兼容重载传空来源，若它造成最后一次有效伤害，之前玩家打过也可能不归玩家。持续伤害要沿效果来源追到最后一跳。
2. **死亡和归属**　确认 HP 到 0、死亡一次、lastDamageByPlayer 与 credited。Die 先设死亡标记，再从最后来源父级寻找 PlayerController 并 RecordKill，随后通知 Died，避免回池清掉来源。credited 只是一条诊断线索，仍要核对玩家数字实增。
3. **显示**　检查同一玩家的 player.killCount。若已加一而 hudKillText 未变，沿 KillCountChanged → PlayerPresenter.Bind → Panel.UpdateKillCount 查订阅、当前实例和 TMP 引用。Bind 先解绑再订阅并推一次当前值，关开时不必等下一次死亡。显示正常后再测重开清零和读档。
4. **经验和波次**　PowerExperienceReward 另找来源的 Power。场景预置敌人可以计玩家击杀，经验还取决于奖励组件，清波取决于当前刷怪器跟踪列表。不要把四种计数硬对齐。

入口　`EnemyBase.TakeDamage` `EnemyBase.Die` `EnemyBase.OnPoolRent` `PlayerController.RecordKill` `PlayerController.SetKillCount` `PlayerPresenter.Bind` `Panel.UpdateKillCount` `PowerExperienceReward.HandleEnemyDied`

验证　`DamageAttributionTests.KillCount_CreditsOnlyPlayerFinalBlowOncePerLifeAndRestoresCheckpoint` `DamageAttributionTests.EnemyBase_RecordsOnlyEffectiveDamageAndClearsInstigatorOnPoolRent` `DamageAttributionTests.PowerExperienceReward_OnlyRewardsPlayerLastHitAndDoesNotRewardTwice` `SaveLifecyclePlayModeTests.PlayerHud_RefreshesOnKillReopenAndReset`

关联　`hit-query` `trace-evidence` `level-queue` `staff-shot`

## trace-evidence 击杀计数与飞行怪命中的修复前后实测

检索词　历史会话 实测 证据 对照 击杀计数 修复前后 偏移 固定靶 12米 诊断 diagnostics

`f3af2fd` 对应的本机历史证据。下表只代表当时的首个固定目标。相同 Editor 进程 44000，编译 ID 前缀从 `2e608762` 切到 `6c6d1589`，距离 12 米、默认枪、无卡、最多 12 发。每行后样本均为两次命中、死亡一次、玩家和 HUD 从 0 到 1。

| 固定条件 | 修复前观测 | 前会话 → 后会话 |
| --- | --- | --- |
| 飞行，偏移 0 | 12 次几何对准，实际选中 0、命中 0 | `783656a708c243b58070320770043d7d` → `c510acfae43d4f22977a898d0e6ae074` |
| 飞行，偏移 -0.42 | 5 次预测穿过，命中 1，4 次未命中 | `81df668a14fc41639622f551e216239c` → `b5b93c0a2a4744fd9a0b69d5d9219bb1` |
| 近战，偏移 0 | 命中 2、死亡 1、credited 为真，玩家计数字段为空，HUD 停在 37 | `8065ffd65c084846af95d2580e34a961` → `6a92f64918334a0082f16605a9a18210` |

本机可选原件为 `.ai-cache/skill-eval/b9c1e9eaadfc4d90b3bc34da7b6dc100.json` 的 pairs、baselines、sessions 和 `.ai-cache/playtests/<会话>/diagnostics.json`。缓存可能缺失，缺失时只引用此处摘录并说明未复查原件。编译 ID 不能当作 Git 哈希。

重测用 [固定靶位](../../gogoghost-scenario/SKILL.md) 和 [逐弹追踪](../../gogoghost-combat-trace/SKILL.md) 复建三组。先核对 PID、编译、参数、目标、输入、退出状态，再由 [评测](../../gogoghost-skill-eval/SKILL.md) 配对。不要将旧缓存认作当前回归。动画警告、自然追击、多弹头、爆炸、持续伤害和真机帧率均需另证。

入口　`WeaponHitQuery.Nearest` `EnemyBase.Die` `Panel.UpdateKillCount`

验证　`ThirdPersonAimCameraTests.CameraAndSweep_SelectFlyingHitboxThroughSensorsAndRespectSolidCover` `SaveLifecyclePlayModeTests.PlayerHud_RefreshesOnKillReopenAndReset`

关联　`hit-query` `kill-credit` `enemy-animation` `skill-tools`
