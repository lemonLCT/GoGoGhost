---
name: gogoghost-game-state
description: "Use when reading GoGoGhost Unity 游戏状态、玩家位置、击杀数与生命、弹药、敌人波次、升级选项、HUD、活动面板或可点击按钮，或核验试玩操作的效果。"
---

# GoGoGhost 游戏状态

从工程根目录运行以下只读命令，或依次调用 `gogoghost_status` 和 `gogoghost_game_state`。脚本使用当前工程的 MCP 配置和嵌入式插件。

```powershell
$play = '.codex/skills/gogoghost-ai-playtest/scripts/playtest.py'
uv run --no-project --script $play state
```

- 先确认 `projectRoot` 为本工作副本，`pluginSource=Embedded`，`processId` 与快照的 `pid` 相同。脚本会执行这些校验。已有 PID 时加 `--pid <PID>`。
- `phase=idle` 表示编辑状态，`external` 表示他人启动的 Play。两者都只读。只在自己启动且标识吻合的 `active` 会话使用[输入模拟](../gogoghost-input/SKILL.md)。启动或退出中等同一进程稳定，不能接管其他会话。
- 对比前后两帧的 `scene`、`state`、`frame`、`timeScale` 和 `errors`。游戏暂停或背包时 `timeScale=0` 但帧号仍应增长。`editorPaused` 为真是编辑器暂停，停止操作。
- 重进战斗先核对 `camera` 的灵敏度和反转 Y，再比较暂停前后的实际输入响应。相机由 `GameRoot.InitPlayerCamera` 在 `Start` 绑定设置，输入控制器在 `Awake` 绑定游戏状态。
- `player` 提供位置、朝向、生命、存活和着地状态。`camera` 提供偏航、俯仰、灵敏度与反转 Y 设置。`weapon` 包含名称、弹药、无限弹药、装填与开火条件。`wave`、`enemyCount` 和 `enemies` 表示波次、存活敌人总数和距离最近的 32 个敌人，含脚本类型 `type` 和导航位置同步标记 `navUpdatePosition`（无 NavMeshAgent 时为空）。对照 `player.killCount` 与 `hudKillText` 区分逻辑和显示。按 `enemies[].id` 跟踪同场敌人。`aim` 记录碰撞体类型、触发器标记、世界包围盒尺寸、镜头到中心的角差与准星是否穿过碰撞体，未判断前方遮挡。`fixedDeltaTime` 是物理步长，`weapon.configuredProjectileSpeed` 是枪械显式配置的弹速，缺失时留空。只有实际掉血或死亡才能证明攻击效果。`power.options` 给出候选，`power.ranks` 按 ID 给出已选强化层数。字段为空时先核对场景和加载进度。
- `hudKillText` 是界面文本，不能代替实际击杀数。`panels` 为激活的面板。`buttonCount` 为活动对象下的按钮总数，`buttons` 最多列 64 个。按路径和 `clickable` 唯一定位，不沿用旧帧的按钮 ID。
- `errors` 只记录受管试玩期间至多 10 条错误、异常或断言。外部 Play 查 `read_console`。返回事实、证据帧和不确定项，勿把空列表当成测试通过。
