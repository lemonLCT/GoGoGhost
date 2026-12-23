# 敌人、复用与动画

## pool-cycle 对象池复用后残留上次状态

检索词　对象池 复用状态 回收 再次租用 残留 穿透集合 带火出生 首帧 IPoolable

`7bc43fc` 接入敌人和弹体池化。先固定同一个被复用的实例，再分清两次租用。只观察刚实例化的对象，查不出沿用上次目标或效果的问题。

| 阶段 | 实际顺序 | 应核对 |
| --- | --- | --- |
| 租出 | 取队列有效对象或按策略扩容，重设父级与姿态，SetActive(true) 后 NotifyRent | OnEnable 可能先于 OnPoolRent。不要在激活瞬间假定新一轮数值已写完 |
| 租用期间 | EnemyBase 回满血、清死亡标志、清来源和状态。Projectile 重置计时和初始化状态，发射方随后提供 OwnerRoot 等信息 | 看首次有效更新，尤其是上次穿透、上一发归属和残留状态 |
| 归还 | NotifyReturn 在禁用与改父节点前调用 | 敌人清状态、伤害来源和占位。弹体清 OwnerRoot、穿透集合。魔法弹还要清目标和附加效果 |

回归顺序为 A 打出持续或穿透效果 → 回池 → 以同一实例开始 B → 检查 B 可重新命中、无旧效果、击杀只计一次。PooledObject 两次通知均通过 GetComponentsInChildren 收集数组。密集生成时记录 GC 并用 Profiler 验证分配来源，不能用“已池化”排除分配。

入口　`ObjectPoolManager.Get` `PooledObject.Rent` `PooledObject.ReturnToPool` `PooledObject.NotifyRent` `PooledObject.NotifyReturn` `EnemyBase.OnPoolRent` `Projectile.OnPoolReturn` `HomingMagicProjectile.OnPoolReturn`

验证　`DamageAttributionTests.EnemyBase_RecordsOnlyEffectiveDamageAndClearsInstigatorOnPoolRent` `DamageAttributionTests.PiercingShot_IgnoresSensorsAndRepeatedContactsUntilRentedAgain`

关联　`enemy-navigation` `staff-shot` `frame-cost`

## enemy-navigation 怪刷出来不走，围住玩家却不攻击

检索词　近战 寻路 围攻 占位 卡墙 不移动 出生点 刷怪 NavMesh Agent 攻击槽

`7bc43fc` 增加攻击槽，`4e605b4` 引入当前 BaseMelee 实现。`Assets/Scripts/Client/Gameplay/Enemy/Legacy/BasicMeleeEnemy.cs` 有 DISABLED_OLD_BASIC_MELEE_ENEMY 条件保护，默认查 BaseMelee 子目录及实际挂载脚本。不要凭同名类或历史路径定位。

1. 看刷怪器采样出生位置、NavMeshAgent 是否启用并位于网格上。多次采样失败会告警并回退原始点，随后检查 Warp 和网格覆盖。不要直接把出生点异常当成 AI 不追击。
2. 看目标、移动与行动状态、受击锁，再看攻击槽。RegisterCandidate 目前没有分配逻辑，真正申请在 TryAcquireSlot，已有槽可复用，否则寻找可用的最近槽。无空位时要区别等待、绕行与寻路失败。
3. 回池时 UnregisterCandidate 释放攻击槽，租出重置寻路与攻击计时。分一只怪、超过槽位数、回池后再生三组观察。近战 TryMeleeAttack 在冷却允许时进入动作并调用 TryDamageTarget，动画播放本身不足以证明扣血。

入口　`EnemySpawner.GetNavMeshSpawnPosition` `EnemySpawner.WarpEnemyAgentToSpawnPosition` `BaseMelee/BasicMeleeEnemy.OnPoolRent` `BaseMelee/BasicMeleeEnemy.TryAcquireAttackSlot` `EnemyAttackSlotManager.TryAcquireSlot` `EnemyAttackSlotManager.UnregisterCandidate` `BaseMelee/BasicMeleeEnemy.TryMeleeAttack`

验证　用 [自主试玩](../../gogoghost-ai-playtest/SKILL.md) 记录自然刷怪、位置变化、生命与波次。固定靶位限制自然行为，不能证明群体寻路正常。刷怪边界测试 `CheckpointLifecycleTests.EnemySpawner_UsesExplicitRunAndWaveBoundaries` 只验证波次接口。

关联　`pool-cycle` `enemy-animation` `wave-checkpoint`

## enemy-animation 飞行怪和近战怪动作名缺失

检索词　飞行怪 动画状态名 近战 待机 退避 动画不播 Animator Controller animationWarnings

`4e605b4` 的敌人逻辑向各自的 AnimatorDriver 发动作请求。先看行为状态改变和请求动作，再看目标实例的 Controller、层、状态名、片段、速度和归一化时间。命中判定与动作播放分别验收。

- 飞行驱动按动作名查 Base Layer 全名与短名。近战 PlayIdle 首选失败会试备用名。空名、同名、缺少绑定、没有可播放的片段要逐项区别。
- `f3af2fd` 相关的历史逐弹记录仍有飞行 moveStateName、retreatStateName 与近战 idleStateName、alternateIdleStateName 警告。只能作为复查线索，不能断定当前资源仍有问题，也没有证据把它们归为漏命中原因。
- 检查射击同时看 FlyingRangedEnemy.TickAttack 的距离、朝向、冷却和 TryFireProjectile。目标瞄准点反复查找子碰撞体，停用池或取弹失败还有 Instantiate 路径。密集敌人时另测开销。

入口　`FlyingRangedEnemy.PlayStateAnimation` `FlyingRangedEnemy.TickAttack` `FlyingRangedEnemy.TryFireProjectile` `FlyingRangedEnemy.GetTargetAimPoint` `FlyingRangedAnimatorDriver.TryGetStateHash` `EnemyMeleeAnimatorDriver.PlayIdle` `BaseMelee/BasicMeleeEnemy.PlayStateAnimation`

验证　按 [动画诊断](../../gogoghost-animator/SKILL.md) 核对同一目标的 bindings 与 missing，再观察进入、持续、退出和再次租用。单帧不足以判定整段播放正确。

关联　`trace-evidence` `enemy-navigation` `frame-cost`
