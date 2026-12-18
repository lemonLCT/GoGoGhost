---
name: gogoghost-animator
description: "在 GoGoGhost 检查飞行恶魔或近战怪 Animator 状态图、动作名、驱动绑定、状态未播放或切换异常时使用。只读诊断。"
---

# 敌人动画检查

在项目根目录，用 `gogoghost_status` 核对工程和 Embedded 来源，把进程号设为 `$editorPid`。等待空闲且无脏场景的编辑器。

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/diagnostics.py'
uv run --no-project --script $tool animator --pid $editorPid --enemy flying
uv run --no-project --script $tool animator --pid $editorPid --enemy melee
```

命令使用[受控靶位](../gogoghost-scenario/SKILL.md)并自动清理试玩。若要保留自然运动，在已拥有的战斗会话直接用 `gogoghost_animator(pid, session, target)`，目标 ID 来自 `gogoghost_game_state.enemies`。读取不消耗输入序号。

- 在 `diagnostics.json` 找 `animator`，核对控制器路径、驱动类型、第 0 层默认状态、运动片段、过渡数、参数、当前状态、归一化时间和速度。驱动会依次尝试 Base Layer 全名与短名。逐项核对 `bindings` 和 `missing`，空动作或同名状态需在 Unity 进一步检查。
- 退出码 1 表示发现缺失绑定，2 表示没有有效观测、会话异常或清理失败，0 表示本次静态绑定与运行时查询通过。其他战斗命令只记录 `animationWarnings`。单帧不能验证整段动画效果，也不能证明动画导致子弹失效。
- 不在诊断过程中写 Prefab 或 Controller。修复时先确认具体动作的设计意图，使用 Unity 编辑器维护资源，并用相同对象与动作重测。
