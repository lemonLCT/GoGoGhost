# 模型、性能与试玩证据

## combat-model 同一把武器试算能清波，实战却打不完

检索词　武器 平衡 未清波 超时 命中率 DPS 试算 数值模型 随机种子 开火节奏 弹匣 median p95

`f3af2fd` 增加 direct-hit-v1。先分清要比较的是理论伤害、命中率假设下的清波时间，还是真实碰撞。模型只回答前两类问题。

1. 固定场景或显式目标、命中率、时限、试次和种子。检查刷怪器参数及 excludedSceneEnemies。先 [单套模拟](../../gogoghost-combat-sim/SKILL.md) 核对基础伤害、卡牌、玩家倍率、弹耗与射速，再用 [多套比较](../../gogoghost-balance/SKILL.md) 指定首行为基线。相同种子按试次重播，调换候选顺序会改变相对基线，单套结果应可复算。
2. 首发时刻为零。以单弹全中、无装填为例，100 血目标，伤害 49 和 50 分别需 3 发和 2 发，5 发每秒时耗时为 0.4 和 0.2 秒。末发溢出不转移给下一只。弹量不足下一发就进入装填，冷却、装填与波间等待可重叠。
3. 先看 clearRate、timeouts，再看 medianSeconds、p95Seconds 与 meanCappedSeconds。超时排在末尾，目标分位未完成时为 null。100 次只有 90 次完成，P95 不可达。按成功样本算均值会隐去失败。基线耗时为 0 时没有可解释的提升百分比。
4. 模型忽略瞄准几何、遮挡、走位和动画。未支持的状态、爆炸及卡牌组合应标为未覆盖。候选的 dataRequest 只带可写武器字段，分析不改配置。核实时按相同配置用 [逐弹追踪](../../gogoghost-combat-trace/SKILL.md) 查真实伤害。

入口　`CombatScenario.ReadTarget` `CombatScenario.Build` `CombatSimulation.Evaluate` `BalanceAnalysis.Execute`

验证　`AnalysisToolsTests.SameSeedReplaysAndCandidateOrderDoesNotChangeTrialSamples` `AnalysisToolsTests.NoHitsAreCensoredAndFailRequestedGoals` `AnalysisToolsTests.ReloadStartsWithFinalUsableRoundAndOverlapsWaveDelay` `AnalysisToolsTests.SingleHitAtTimeZeroHasNoPercentDenominator`

关联　`weapon-config` `hit-query` `frame-cost`

## frame-cost 开火掉帧，怎样比较待机和射击

检索词　帧耗时 GC 采样 FPS 掉帧 分配 性能 峰值 内存 Profiler Editor P99

`f3af2fd` 增加 Editor 采样。按 [性能分析](../../gogoghost-performance/SKILL.md) 固定版本、硬件、图形 API、分辨率、质量、视角、敌人、武器、预热和样本长度。分开测 idle 和 fire。死亡、切波、暂停、换枪、丢帧或中断时保留原始样本并标明不可直接比较。

- 先确认 fire 实际扣弹，记录射击次数和场景差异。不要把截图、额外输入、逐弹追踪或测试插入采样窗口。比较同条件的多轮结果。
- 帧时间看未缩放毫秒、P50/P95/P99、峰值与相邻帧。Distribution 对副本排序，按向上取整的秩选分位，原始顺序留作定位。主线程纳秒换毫秒除以一百万，内存与 GC 看字节。计数器不可用不能记成零。
- 要复查的候选有池通知分配数组、飞行怪瞄准点的组件查找与取弹失败路径。先在 Profiler 对齐分配栈、实例和帧，再判断因果。Editor 数据不能直接推断移动端发布包。

入口　`PerformanceProbe.HandleCommand` `PerformanceProbe.Distribution` `PooledObject.NotifyRent` `PooledObject.NotifyReturn` `FlyingRangedEnemy.GetTargetAimPoint` `FlyingRangedEnemy.TryFireProjectile`

验证　`AnalysisToolsTests.PerformancePercentilesUseNearestRankAndKeepFrameOrder` 检查统计实现。真实预算需独立采样，设备结论要在目标机复测。

关联　`pool-cycle` `enemy-animation` `combat-model`

## skill-tools 区分 Skill 能被找到、命令可用和玩法已验证

检索词　技能路由 证据验收 MCP 进程 PID 编译会话 重试 测试 试玩 输入序号 断连 回执 程序集 GoGoGhost.Shared GoGoGhost.Framework GoGoGhost.Client RuntimeTestTypes

`5029e35` 和 `cbd8777` 涉及项目 Skill，`f3af2fd` 集成 Embedded 插件及专用工具。出现“命令成功，游戏却没变化”时逐层检查。

| 层 | 最少证据 | 不足时 |
| --- | --- | --- |
| 发现 | [评测](../../gogoghost-skill-eval/SKILL.md) 检查目录、描述、AGENTS、链接和相邻意图的路由样本 | 词项重合只是离线冒烟，模型选择要另做盲测 |
| 连接与编译 | gogoghost_status 的工程根、PID、Embedded、编译与忙闲状态 | [重编检查](../../unity-mcp-csharp-compile-fix/SKILL.md) 区分旧报错与新编译。不要换到其他工程的同名工具 |
| 测试 | [自动化测试](../../unity-mcp-automated-tests/SKILL.md) 的测试模式、匹配用例数、结果及失败名 | 受理请求或零匹配均不能证明用例通过 |
| 操作 | [状态](../../gogoghost-game-state/SKILL.md) 的场景、会话、帧、目标与 nextSequence，操作后看 [输入](../../gogoghost-input/SKILL.md) 回执和新快照 | 只操作自己创建的隔离会话，回执丢失先查询。追踪和性能读结果用启动时的序号，不能重发写操作 |
| 效果 | [试玩](../../gogoghost-ai-playtest/SKILL.md) 的状态差异、真实扣弹、伤害、死亡、升级、读档和退出 | 保留失败和成功样本。参数一致、编译有别、逐项复核后才说原问题已解决。警告另列 |

程序集边界由 `RuntimeAssemblyTests.SharedEnumsHaveNoEngineOrClientDependencies` 和 `RuntimeAssemblyTests.FrameworkCompilesWithoutClientTypes` 验证。共享枚举不依赖 Unity，框架不引用客户端。`RuntimeAssemblyTests.ClientContainsBootstrapGameplayAndPlaytestHooks` 校验 `GoGoGhost.Client` 的类型归属与依赖。根定义 `Assets/Scripts/GoGoGhost.Client.asmdef` 覆盖 Bootstrap、Client 和 Playtest，后者仅在编辑器下生效。编辑器测试通过 `RuntimeTestTypes.Require` 跨程序集定位。查不到类型时先核对所属程序集和完整类型名。

配置索引由 `WeaponCardSaveTests.DataManager_RebuildUsesNewEntriesWithoutChangingIds` 验证重建前后同一稳定 ID 的对象引用，再用真实配置跑启动和续局。游戏存档只记录 ID 和本局进度。

检查点服务属于客户端。`CheckpointLifecycleTests.CheckpointService_IsIndependentOfFlowAndSlotStorage` 核对依赖边界。比较旧档时在隔离目录保留读档前的主档和续局后的备份，逐项核对波次、背包、强化、生命、击杀、武器、弹药和卡牌，时间戳单独核对。

合并记录与行为变更应分开计数。基线内的合并 `3f9d1fa` 和 `f3af2fd` 的文件树相同，基线外的合并 `8d942f2` 和 `0151930` 也同树，不能据此再计一次修复或回归。

关闭域重载的历史变更见 `e282e6a`。连续两次进入 Play 时要复查订阅、静态状态与会话清理，不据此假设所有现象都由域重载引起。知识库的日常检索无须启动 Editor。

入口　`GoGoGhostPlaySession.HandleCommand` `GoGoGhostPlaySession.AcceptInput` `GoGoGhostPlaySession.OnModeChanged` `GoGoGhostGameState.HandleCommand`

验证　按 [本地评测](../../gogoghost-skill-eval/SKILL.md) 分开报告离线路由、在线契约和真实会话。切换场景后还要核对常驻实例和时间倍率，重开同名场景需验证旧玩家已经销毁。跨版本续局使用隔离目录内的旧存档副本，核对波次、击杀、弹药、强化以及回写前的备份。固定靶案例见下方关联。

关联　`trace-evidence` `frame-cost` `data-change`
