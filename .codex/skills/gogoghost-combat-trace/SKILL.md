---
name: gogoghost-combat-trace
description: "在 GoGoGhost 排查准星对准却未命中、子弹穿透触发器、扣血、击杀归属、HUD 击杀数或比较修复前后逐弹记录时使用。"
---

# 逐弹追踪

在项目根目录用 `gogoghost_status` 确认工程、Embedded 来源与进程号，设为 `$editorPid`。代码有改动先[重编](../unity-mcp-csharp-compile-fix/SKILL.md)。相同枪械和距离分别测触发器和实体碰撞体，最后用自然试玩复核。

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/diagnostics.py'
uv run --no-project --script $tool trace --pid $editorPid --enemy flying --distance 12
uv run --no-project --script $tool trace --pid $editorPid --enemy flying --distance 12 --offset -0.42
uv run --no-project --script $tool trace --pid $editorPid --enemy melee --distance 12
uv run --no-project --script $tool hunt --pid $editorPid --enemy flying
```

每条命令独占一次隔离试玩。`trace` 使用[固定靶位](../gogoghost-scenario/SKILL.md)，`hunt` 只通过转向和开火输入追踪自然出现的目标。默认最多扣动扳机 12 次，可用 `--shots` 设为 1–48。默认 AK47 用于单弹直击回归。自选枪、散射、持续伤害和爆炸需单独解释，无法归到对应弹丸时保留未验证结论。

## 从 diagnostics.json 定位

1. 核对 `session`、`pid`、`compilation`、`options`、目标 ID、截图和 `cleanExit`。每次发射都有独立 `index`，对象池实例号不能区分弹次。先看 `trace.shots[].aimOnTarget` 与 `selectedTarget`，前者只判断准星与目标几何相交，后者记录武器实际选中的最近碰撞体。两者不一致时查遮挡、层、触发器和开火者。
2. 结合枪口 `origin`、`direction` 和实际 Update 位移 `stepAtCrossing`。预测线段 `pathCrossedTarget` 只检验目标自身，不排除先撞墙。实际 `source` 区分连续射线 sweep、触发回调 trigger 和实体回调 collision。核对 `impact` 和 `damageFrame`，有交点却无伤害需逐帧排除遮挡和穿透去重。不要用固定物理步长代替实际移动。
3. 对比初始与剩余 HP、实际伤害合计、死亡次数、最后伤害来源、`player.killCount` 与 `hudKillText`。独立新局从 0 开始，归属玩家的一次死亡应显示 1。输出最小复现步骤、帧号和本地证据。保留失败和成功两份记录，不覆盖。结果 0 通过、1 发现问题、2 证据不足。动画缺项单列，交给[动画诊断](../gogoghost-animator/SKILL.md)。
4. 单步时以当前 `nextSequence` 和目标 ID 调用 `gogoghost_combat_trace(pid, session, sequence, action="start", target=id)`。用新的输入序号正常开火。用启动时的序号 `read` 或 `stop`，不重放写操作。最多 96 发，超过则不验收。不与性能采样并行。退出本次试玩会解除订阅。
