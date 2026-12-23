---
name: gogoghost-input
description: "Use when simulating GoGoGhost 玩家移动、转向、跳跃、开火、Tab 背包、Esc 暂停、点击 UI 或逐步复现问题。支持独立存档、受管会话和 Game View 截图。"
---

# GoGoGhost 输入模拟

仅观察时用[状态读取](../gogoghost-game-state/SKILL.md)，完整流程用[自主试玩](../gogoghost-ai-playtest/SKILL.md)。需要单步探索时，使用同一工作副本的项目 MCP 或下列脚本。启动 Play 前确认当前没有用户游玩、测试、编译、资源刷新或未保存的场景，且未进入 Prefab 编辑状态。

## 管理一次试玩

1. 调用 `gogoghost_status` 核对工程、Embedded 来源和 PID，再查 `gogoghost_game_state` 确认 `phase=idle`。
2. 用新生成的 32 位小写 UUID（无连字符）调用 `gogoghost_play_session(action="start", pid=..., session=...)`。脚本 `start` 会生成它。保存本次 PID、会话号。存档位于 `.ai-cache/playtests/<session>/saves/`。仅此次 Play 从 MainMenuScene 进入。
3. 域重载暂时断连时只重读状态。等本次 `phase=active`、`busy=false`、`editorPaused=false`，再取 `nextSequence`。控制命令只发一次，回执丢失先检查序号与实际效果。
4. 调用 `gogoghost_input(pid=..., session=..., sequence=..., action=..., ...)`。等序号加一、帧号增加且 `busy=false`。结合状态变化验收，异常或目标不明确时停止输入。按需用 `gogoghost_screenshot`，确认异步 PNG 已写完。
5. 成功或失败都用原 PID 和会话号调用 `gogoghost_play_session(action="stop", ...)`，核验 `phase=idle`、`isPlaying=false`。180 秒无有效输入会自动请求退出。不要停止从其他上下文发现的会话。

## 操作和结果

暂停或升级后无法恢复操作时，核对 `GameplayInputController` 在 `Awake` 收到游戏状态管理器、启用后订阅了状态事件。切场后对比玩家、武器和相机是否同时恢复输入，再查 `PlayerCameraFollow` 绑定的设置。

| action | 参数 | 验收依据 |
| --- | --- | --- |
| click | `target` 为刚读到的唯一可点击按钮 ID，字符串 | 场景、面板或状态变化。重名时用完整路径或唯一后缀，如 `SlotEntry1/SelectButton` |
| preview | `target` 为生成并注册的面板键，仅限受管主菜单且无其他活动面板 | 用于独立界面预览。核对面板出现和底层按钮遮挡，随后使用 click。见[UI 排错](../gogoghost-ui-debug/SKILL.md) |
| move | `x` 左右、`y` 前后，均为 -1 到 1。`frames` 1 到 60，`sprint` 可选 | XZ 平面位移，排除自然落地 |
| look | 单次鼠标增量 `x/y` 各为 -90 到 90 | 镜头 yaw 或 pitch 变化，注意 0° 与 360° 相邻 |
| jump | 无 | 已着地、离地升高、再落地 |
| fire | `frames` 1 到 60 | 同一有限弹药武器扣弹。不能由此推断命中或击杀 |
| tab | 无 | Playing 与 Inventory 切换，核对 InventoryPanel 和时间倍率 |
| escape | 无 | 从 Playing 进入 Paused，确认 PausePanel，区分游戏暂停与编辑器暂停 |

移动、转向、跳跃、射击走编辑器专用的旧输入适配。Tab 和 Esc 使用 Input System 的虚拟键盘。点击在按钮中心做射线检测后发送指针事件。无需操作系统键鼠或直接调用玩法方法。

## 命令行示例

在工程根目录执行，将尖括号占位符替换为本次返回值。每次操作后读取最新快照。单步命令返回前后快照，需自行判断业务结果。

```powershell
$play = '.codex/skills/gogoghost-ai-playtest/scripts/playtest.py'
uv run --no-project --script $play start
$owner = @('--pid', '<PID>', '--session', '<session>')
uv run --no-project --script $play state
uv run --no-project --script $play input click @owner --sequence <nextSequence> --target=<button-id>
uv run --no-project --script $play capture @owner
uv run --no-project --script $play stop @owner
```
