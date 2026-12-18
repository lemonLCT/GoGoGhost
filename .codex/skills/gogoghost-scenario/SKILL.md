---
name: gogoghost-scenario
description: "在 GoGoGhost 需要固定真实敌人、控制相机距离或偏移、切换枪和卡牌、复现指定战斗条件时使用。自然走关改用 gogoghost-ai-playtest。"
---

# 固定靶位

先用[状态读取](../gogoghost-game-state/SKILL.md)确认 GoGoGhost 工程、Embedded 插件和空闲编辑器。命令在工程根目录执行，将 `$editorPid` 设为本次 `gogoghost_status.processId`。不要使用 PowerShell 的内建 `$PID`。

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/diagnostics.py'
uv run --no-project --script $tool scenario --pid $editorPid --enemy flying --distance 12
uv run --no-project --script $tool scenario --pid $editorPid --enemy melee --distance 12 --weapon Gun_AK47 --card power
```

1. 每次进入独立的 MainMenuScene 存档槽 1，经真实按钮进入 Scene_Demo。工具从当前波中选择一个活着的 `FlyingRangedEnemy` 或 `BasicMeleeEnemy`，沿相机朝向放置碰撞体中心。距离按相机计，范围 4–30 米。`--offset` 是向右的米数，允许 -0.45 到 0.45。留意枪口偏移和地形遮挡。
2. 现有敌人眩晕 90 秒游戏时间。固定宝箱怪时临时断开导航位置同步，在眩晕结束、死亡、回池或结束会话时恢复。武器与卡牌用项目的存档恢复接口装备，传登记 ID，卡牌可重复传参但类型须不同。默认沿用本局装备。不会生成假伤害或保存资源。报告 `scenario` 给出实际目标 ID、波次、枪、卡、血量、触发器与过期时间。
3. 只搭场景用 `scenario`，要射击用同一参数的 [trace](../gogoghost-combat-trace/SKILL.md)。每个命令自动退出并检查干净的 Edit Mode。单步调试在自己启动的会话中调用 `gogoghost_scenario(pid, session, sequence, enemy, distance, offset, weapon, cards)`。先读 `nextSequence`，成功后重读快照，断连时不重发。结束后停止自己的会话。
4. 核对 `.ai-cache/playtests/<session>/diagnostics.json`、目标图、动画提示与 `cleanExit`。退出码 0 表示本次要求的检查通过，1 表示复现问题，2 表示证据不完整。固定靶位不能证明移动中命中率。
