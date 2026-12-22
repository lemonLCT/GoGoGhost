---
name: gogoghost-ai-playtest
description: "Use when asking AI to play GoGoGhost、自动试玩、自然追击、升级选择、清波和读档、验证主菜单到战斗和返回、发现卡死或 HUD 异常、保存操作证据，或自动复现玩家路径。"
---

# GoGoGhost 自主试玩

在 GoGoGhost 根目录打开项目指定的 Unity，等资源导入完成。C# 有变动时先按[编译修复](../unity-mcp-csharp-compile-fix/SKILL.md)确认真实编译。项目已配置好 stdio MCP，首次运行需本机 uv 能解析或命中固定版本依赖。

```powershell
$play = '.codex/skills/gogoghost-ai-playtest/scripts/playtest.py'
uv run --no-project --script $play state
uv run --no-project --script $play smoke
```

多实例时加 `--pid <PID>`。只从空闲且无脏场景的编辑器启动。已有 Play、测试任务、Prefab 编辑或编译中的工程保留现场。每次使用新的会话和独立存档，不删除、不覆盖玩家存档。不要手动重发断连的操作，也不要用 GM、传送、直接改血量或强制切状态绕过失败。

需要连续帧时间、内存和开火负载时，用[性能分析](../gogoghost-performance/SKILL.md)单独启动试玩。采样期间避免截图和并发输入。

## 自然追击、升级和检查点

在项目根目录将 `$editorPid` 设为本次 `gogoghost_status.processId`。每条命令独立运行，等待上次返回干净的 Edit Mode。

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/diagnostics.py'
uv run --no-project --script $tool hunt --pid $editorPid --enemy flying --resume
uv run --no-project --script $tool trace --pid $editorPid --enemy melee --upgrade 2
uv run --no-project --script $tool trace --pid $editorPid --enemy flying --upgrade 1 --clear-wave --resume
```

- `hunt` 保留自然出生与移动，靠输入转向、跟踪指定种类、开火，核实目标受伤、玩家归属和 HUD，不能保证每发命中。若对齐失败或被遮挡，保留失败记录，改用[逐弹追踪](../gogoghost-combat-trace/SKILL.md)对照。
- `trace` 使用[固定靶位](../gogoghost-scenario/SKILL.md)。默认枪械下 `--upgrade 1/2/3` 表示点击第几个随机选项。连续射击真实宝箱怪获取经验，检查升级暂停、选项键、强化层数增加、恢复战斗和后续击杀。指定 `--clear-wave` 会继续打到下一波，等新一波的宝箱怪出现后确认导航位置同步已恢复。每次最多追加 16 个敌人，每个最多 6 次单发。玩家击杀总数包含场景自带的飞行恶魔，清波和经验按刷怪器敌人计算。
- `--resume` 通过暂停按钮返回菜单再选同一隔离槽。中途返回恢复波初检查点，清波后恢复新一波。核对 `checkpoint`、`resumed` 的波次、子弹、等级、经验、强化、玩家击杀和 HUD。此路线在同一编辑器进程完成。
- 比较首波、清波和续局时保留回写前的主档。`RunManager` 控制保存时机，`RunCheckpointService` 负责快照内容。多次升级只在最后一次选择后推进。结算优先于下一波，胜负都清除活动局。延迟结算和重复通知用[自动化测试](../unity-mcp-automated-tests/SKILL.md)单独覆盖。
- 证据在 `.ai-cache/playtests/<session>/diagnostics.json`。首个敌人的结果在 `summary`，后续查看 `encounters`、`upgrades`、`waveComplete`、`resumed` 和截图。以整条路线的 `outcome` 与 `cleanExit` 判定，不把第一只敌人的击杀当作通过整关。

## 生成弹窗预览

已注册的生成弹窗可运行 `uv run --no-project --script $play preview SupplyPreviewPanel`，将键替换为实际面板。脚本只在空闲编辑器创建独立会话，逐个点击并核对关闭规则，保留两张截图和报告。见[UI 排错](../gogoghost-ui-debug/SKILL.md)。业务界面仍按真实入口试玩。

## 默认路线

1. 从 MainMenuScene 点击开始，等待 SaveSlotPanel 的 1 号槽可点击，选择后进入 Scene_Demo。核对 Playing、玩家落地、相机、可用武器与隔离目录的首次检查点。
2. 观察开局 HUD。转向、移动、跳跃并落地、开火。验证角度、水平位移、离地高度和同一武器的扣弹。
3. Tab 开关背包，Esc 暂停，点击继续，重新暂停后点击保存并返回。核对状态、面板、时间倍率和推进的帧号，最后回到可点击的主菜单。该按钮通过 `SceneFlow.ReturnToMainMenu` 返回，继续游戏应恢复最近的波初检查点。需要比对存档时，在再次选档前检查隔离目录的主档和备份，避免续局写回干扰判断。
4. 自动退出本次 Play，检查编辑器回到干净的 Edit Mode。异常退出时，用启动记录里的 PID 和会话号按[单步输入](../gogoghost-input/SKILL.md)核查并停止自己发起的会话。

## 检查证据并输出结论

- 取命令返回的 `report` 路径。`.ai-cache/playtests/<session>/report.json` 包含输入、回执帧、前后状态、截图索引、可疑项和退出结果。打开关键截图，核查界面与状态是否一致。截图是提交请求后的画面，不能当作同帧的像素断言。
- 退出码 0 表示路线断言通过，仍须逐项说明 `notes`。退出码 1 表示观察到异常或动作未达到预期。退出码 2 表示证据不足、连接中断或清理失败。只对已验证步骤下结论。
- 失败时检查 `pending`、`last`、`errors`、`cleanupError` 和现场截图。先区分输入、连接、游戏逻辑与界面问题。记录最短复现顺序、预期、实际、帧号和本地证据路径，不以重跑覆盖第一次失败。
- 需要探索其他路线时，按[状态读取](../gogoghost-game-state/SKILL.md)观察后选择一个有效输入，再核对结果。无法确认目标、游戏进入意外状态或持续没有进展时保存现场并停止。
- 默认路线没有验证子弹命中、胜负、跨进程读档或全部关卡。功能回归另用[自动化测试](../unity-mcp-automated-tests/SKILL.md)。

离线验证脚本可运行 `uv run --offline --no-project --script .codex/skills/gogoghost-ai-playtest/scripts/test_playtest.py`。
