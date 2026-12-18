---
name: gogoghost-performance
description: "在 GoGoGhost 的 Unity Editor 独立试玩中分析性能，采集 Scene_Demo 待机、开火或瞄准击杀的帧耗时、FPS、GC 分配、总内存、绘制次数和批处理数据，核验发射间隔、目标掉血、击杀与性能预算。"
---

# GoGoGhost 性能分析

从 GoGoGhost 根目录运行。先按[自主试玩](../gogoghost-ai-playtest/SKILL.md)检查 `gogoghost_status` 的路径、PID、Embedded 来源和空闲 Edit Mode。保留已有 Play、测试、未保存场景和 Prefab Stage。只管理本次启动的试玩。需要指定实例时加 `--pid <PID>`。

## 选择一次实测

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/analysis.py'
uv run --no-project --script $tool performance --workload both --frames 240 --warmup 30
uv run --no-project --script $tool performance --workload fire --frames 300 --warmup 5 --aim-solid --require-kill --fps 60
```

第一条在默认镜头测待机和持续开火。第二条定向瞄准非触发器目标，缩短预热后直接开火，要求玩家击杀该敌人并检查 60 FPS 对应的 P95 帧预算。两个视角可能有很不同的场景开销。没有指定预算时先测量，避免用示例数字判定项目是否合格。

- `--workload idle|fire|both` 默认为 `both`，在同一局先待机再持续开火。每组预热 5 到 120 帧，默认 30。连续采样 30 到 300 帧，默认 120。进入菜单后通过真实按钮进入独立的 1 号存档，等玩家落地、有敌人且武器可用才开始。
- `--aim-nearest` 在预热前通过[镜头输入](../gogoghost-input/SKILL.md)和[状态快照](../gogoghost-game-state/SKILL.md)校准准星到有碰撞体的近处敌人。`--aim-solid` 在快照中最近的 32 个敌人里选择最近的非触发器碰撞体，两种选项互斥。采样前最多校准 6 次，目标移动时按相邻快照估计角度变化，最终以射线穿过目标碰撞体为准。射线仍可能被其他物体遮挡。采样中仅按住开火键，镜头不会跟踪目标。移动目标优先单测 `fire`，否则待机期间可能已走出准星。`--require-kill` 默认使用 `--aim-nearest`，可配合 `--aim-solid`，要求开火采样期间目标死亡、最后伤害属于玩家且已观测到开火。帧数太少、目标移动或视线受阻都可能导致检查失败。
- `--fps` 检查 P95 帧时间是否不超过 `1000 / fps` 毫秒，另报超预算帧数。`--max-gc-kib` 检查每帧 GC 分配的 P95，`--max-memory-mib` 检查 Unity 已使用总内存峰值，`--max-draw-calls` 检查绘制次数 P95。参数可独立使用。
- 退出码 0 表示完成实测并通过所选检查，1 表示观测到操作或预算未满足，2 表示证据不完整、所需计数器缺失、连接中断或清理未确认。检查 `cleanExit`，失败也要核对 `error`、`cleanupError` 和每个 `checks`，保留原始报告。

## 读报告

`.ai-cache/playtests/<session>/performance.json` 保存参数 `options`、输入、截图位置、采样前后状态和 `windows`。截图只在采样区间外获取。需要复现时保留原始 JSON、环境、视角、参数和编译记录。

1. 核对 `data.environment` 的 Unity 版本、图形 API、显卡、分辨率、质量、垂直同步和目标帧率。检查 `frames`、`completed` 与首尾帧号。发生暂停、死亡、切波、换武器、分辨率变化或漏帧时，不把中断窗口当完整样本。
2. `frameMs` 为未缩放帧时间，`fps` 为 1000 除以平均毫秒。看 P50、P95、P99、峰值和 `worstFrame`，在 `data` 下查对应样本和相邻帧。编辑器的渲染、帧时间和主线程计数边界可能有偏差，不据此认定单帧因果。`fireMinusIdle` 是开火减待机，单位见字段名。场景随时间变化，单次差值不足以判断瓶颈，复测时固定镜头和环境。
3. `Main Thread` 以纳秒返回时除以一百万得到毫秒。GC 和总内存的原始单位为字节。`Draw Calls Count` 取自 `UnityStats.drawCalls`，其他计数器使用 `ProfilerRecorder`。按 `source`、`unit` 和 `collected` 解释。批处理、SetPass、三角形和绘制次数不可相加。`unavailable` 表示采样不足，不用零填补。
4. `combat` 来自武器弹药事件、敌人生命和死亡回调。`shots` 是全窗口耗弹事件次数，`enemyChanges[].shotsAtDeath` 是目标死亡时累计开火次数，均不能直接当命中数。`enemyChanges[].healthSteps` 记录每次观测到血量变化时的帧号、累计开枪数、剩余血量和最近伤害来源。沿 `before → healthSteps → after` 看伤害与回复，同一帧可能合并多次掉血，子弹也可能延迟命中，不能把变化绑定到特定一枪。`secondsFromFirstShot` 含弹道飞行和帧延迟。按敌人 ID、生命变化、`lastDamageByPlayer`、`credited` 确认归属，避免用 HUD 静态文字作证据。若玩家获得击杀而前后两帧快照的击杀文本相同，`summary.observations` 会记录 `hudKillTextUnchanged`。用相应帧号、存档和截图复核，注意 HUD 可能延迟刷新。用[战斗模拟](../gogoghost-combat-sim/SKILL.md)对照配置射速和击杀弹数。
5. 准星对齐却没有掉血时，看 `aim.isTrigger`、`boundsSize`、采样前后位置与角差。用相同参数对照 `--aim-nearest` 和 `--aim-solid`，如实报告不同敌人、视角和结果。枪械有显式弹速时，`nominalTravelPerFixedStep` 为配置弹速乘物理步长。子弹在 Update 移动，镜头与 `Projectile.TryGetContinuousHit` 共用 `WeaponHitQuery`，接受伤害本体触发器，忽略独立感应区。另有 `OnTriggerEnter` 路径。需要确认实际线段交点时，另开[逐弹追踪](../gogoghost-combat-trace/SKILL.md)。该距离仅作排查线索，不能单凭估算推断漏击。保留未击杀的样本。若采样前快照里准星已偏离或没有该目标的碰撞体信息，`observations` 会分别记录 `targetOffCrosshair` 或 `targetNotObserved`。这些提示不改变预算和击杀判定。
6. 结论限于当前 Editor、硬件和场景。编辑器、采样器与其他窗口会影响帧时间、GC、内存和渲染统计。定位热点需用 Profiler 时间线复核，移动端结论需目标设备验证。

## 直接调用 MCP

在自己创建的 `Scene_Demo` 试玩中读取 `nextSequence`，调用 `gogoghost_performance(pid, session, sequence, action="start", workload="fire", frames=120, warmup=30)`。每次只启动一个窗口，`idle` 和 `fire` 分开请求。用原序号和 `action="read"` 查询至 `complete` 或 `interrupted`。若启动回执丢失，仅读取原序号，不重放。采样中不发输入、截图或测试。结束后依照[自主试玩](../gogoghost-ai-playtest/SKILL.md)停止本次会话并确认回到空闲 Edit Mode。
