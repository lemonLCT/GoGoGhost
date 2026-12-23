# Editor 导航

本目录仅在 Unity Editor 中编译。命令与环境见[内置 Unity MCP](../../Packages/com.coplaydev.unity-mcp/README.md)。插件的 `GoGoGhostStatus.cs` 提供工程路径、编辑器状态和最近一轮编译结果。

## 项目工具

- [Playtest/BootstrapPlayToolbar.cs](Playtest/BootstrapPlayToolbar.cs) 在原生播放键左侧提供“启动游戏”和“停止游戏”切换按钮，从 Bootstrap 启动，保留原生播放键的位置和启动设置。
- [Content/](Content/README.md) 提供面板生成与换肤、游戏配置管理和资源检查。
- [Tests/](Tests/README.md) 收录 EditMode 用例，运行时验收见 [PlayMode](../Tests/README.md)。
- `BakeNavMeshByLayer.cs` 通过 `Tools/NavMesh/Bake Map And Obstacle Layers` 打开 `SampleScene`，按 Map 与 Obstacle 层烘焙并保存 NavMesh 数据。
- `GMCmds.cs` 提供打开和关闭玩家 HUD 的 GM 菜单命令。
- `InventoryCmds.cs` 是背包编辑器命令占位组件。

## 独立试玩

- `Playtest/GoGoGhostPlaySession.cs` 通过 `Bootstrap` 启动独立试玩，管理会话归属、错误采集、超时退出和原启动场景的恢复。
- `Playtest/GoGoGhostGameState.cs` 按需采集战斗、镜头、瞄准角差、波次、升级选择、HUD 和当前 UI 的只读快照。
- `Playtest/GoGoGhostCommands.cs` 处理移动、跳跃、转向、开火、虚拟键盘、按钮命中检查、生成面板预览和 Game View 截图。

运行时的输入与观测接口见 [Scripts/Playtest](../Scripts/README.md#playtest-独立试玩接口)。

## 战斗诊断

- `Diagnostics/GoGoGhostScenario.cs` 在受管试玩中固定现有敌人，应用指定枪械与卡牌。
- `Diagnostics/GoGoGhostCombatTrace.cs` 记录逐发弹道交点、命中来源、掉血与玩家击杀归属。
- `Diagnostics/GoGoGhostAnimator.cs` 只读检查敌人动画图、驱动字段和运行时状态。

## 数值与性能分析

- `Analysis/CombatScenario.cs` 读取刷怪波次和武器配置，解析卡牌修正、弹匣和临时参数。
- `Analysis/CombatSimulation.cs` 用固定种子模拟命中、装填与清波，统计首杀、超时、伤害和浪费。
- `Analysis/BalanceAnalysis.cs` 以首组配置为基准对比候选，检查目标区间并输出配置预览请求。
- `Analysis/PerformanceProbe.cs` 在受管试玩中采集连续帧、射击时间、敌人净掉血与性能计数器。
