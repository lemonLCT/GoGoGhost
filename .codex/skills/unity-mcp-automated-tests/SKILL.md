---
name: unity-mcp-automated-tests
description: "Use when GoGoGhost needs Unity Test Framework 自测、自动化回归、EditMode 或 PlayMode 测试、指定用例复现、测试任务续查或结果判定。"
---

# GoGoGhost 自动化测试

用真实 Unity Test Framework 结果验证行为。启动成功只说明任务已创建。只在当前工程、同一任务、正确模式且有用例全部通过时报告通过。

## 从项目根目录执行

用项目指定版本的 Unity 打开当前副本，确认本机有 `uv`。C# 有变更时先用 `unity-mcp-csharp-compile-fix` 完成编译。核对 `status` 中的根目录、`Embedded`、进程及空闲状态。发现未保存场景时保留现场，不代用户保存或丢弃。

```powershell
$verify = 'Packages/com.coplaydev.unity-mcp/Server~/verify.py'
uv run --no-project --script $verify status
uv run --no-project --script $verify test EditMode --test DamageAttributionTests.DamageInfo_CarriesAmountAndInstigator
uv run --no-project --script $verify test EditMode
uv run --no-project --script $verify test PlayMode
```

按需求选用。指定用例只能证明该用例。全量回归按顺序跑两个项目测试程序集，等待上一轮结束和编辑器空闲。若 EditMode 有断言失败但编辑器可用，继续独立验证 PlayMode 并分别报告。

EditMode 测试可用 [RuntimeTestTypes](../../../Assets/Editor/Tests/RuntimeTestTypes.cs) 定位 `GoGoGhost.Client`、`GoGoGhost.Shared` 和 `GoGoGhost.Framework` 中的类型。分层变动需运行 [RuntimeAssemblyTests](../../../Assets/Editor/Tests/RuntimeAssemblyTests.cs) 并检查真实场景加载。编辑器工具仍在 `Assembly-CSharp-Editor`。

物品与卡牌索引变更时先跑 `WeaponCardSaveTests` 和 `ContentToolsTests`，核对空条目、重复 ID、缺库、索引重建、真实资产注册与旧存档恢复。再用 `InventorySaveTests` 和 `SaveLifecyclePlayModeTests` 核对背包与续局。

修改检查点时先跑 `CheckpointLifecycleTests` 和 `PlayerPowerSaveTests`，核对快照独立性、强化重放和实际生命。运行 `SaveLifecyclePlayModeTests.WaveClear_OnlyLastUpgradeSavesAndStartsNextWave` 与 `SaveLifecyclePlayModeTests.DeferredDefeat_PrecedesNextWaveAndClearsOnlyOnce`，再覆盖续局、暂停返回和末波升级。

修改 `SceneNames`、`SceneFlow` 或菜单跳转时，先跑 `MainMenuSceneContractTests` 和 `SaveSlotUiContractTests`，核对构建顺序、加载入口和回调解绑。再跑 [SaveLifecyclePlayModeTests](../../../Assets/Tests/PlayMode/SaveLifecyclePlayModeTests.cs)，覆盖重复选档、暂停返回后读档、胜负两种重开与返回。重开需核对旧玩家销毁、新场景首波和时间倍率。

| 目的 | MCP 调用或参数 |
| --- | --- |
| 连接 | 项目 `.codex/config.toml` 的 `gogoghost`，用 `gogoghost_status` 确认绝对路径和进程。 |
| 启动 | `run_tests` 的 `mode` 用 `EditMode` 或 `PlayMode`，`assembly_names` 分别为 `["GoGoGhost.EditorTests"]`、`["GoGoGhost.PlayModeTests"]`。单例加 `test_names` 全名数组。 |
| 续查 | 记录 `job_id`，用 `get_test_job(job_id=原值,include_failed_tests=true,wait_timeout=5)`，直到终态。脚本用 `test PlayMode --job <原任务号> --pid <原进程号>`，模式须与原任务匹配。 |
| 丢失启动回执 | 检查 `currentJobId`，核对进程和任务号，确认是本次任务才续查。域重载时重连同一进程，避免重复启动。默认 300 秒超时，超时后先查原任务。 |

## 判定与报告

- 退出码 `0` 要求 `succeeded`、`resultState=Passed`、`total=passed>0` 且无失败、跳过。输出模式、任务号、总数、通过、失败和跳过数。
- 退出码 `1` 表示未全过。读取 `result.results` 中失败用例全名、期望值、实际值与堆栈位置。重载后用 `progress.failures_so_far` 补充。区分已有失败和本次变更，禁止为变绿擅改场景、配置或放宽断言。
- 退出码 `2` 表示未验证。0 条命中、缺汇总、进程或任务不匹配、任务中断都要给出原因。核查用例全名、程序集和模式，再决定下一步。历史 XML 和 Console 无红字都不能替代本轮结果。
