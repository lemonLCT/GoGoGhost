---
name: gogoghost-balance
description: "对比 GoGoGhost 武器和卡牌构筑，检查数值平衡、伤害阈值、击杀时间、装填损失、清波率和 P95。用于调参前的只读试算、候选筛选、回归验收与生成游戏配置变更预览请求。"
---

# GoGoGhost 数值平衡

先看[战斗模拟](../gogoghost-combat-sim/SKILL.md)的输入与边界，确认本工程 Unity 正处于空闲 Edit Mode。从 GoGoGhost 根目录运行，或对项目本地 MCP 调用 `gogoghost_balance(pid, payload)`。

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/analysis.py'
$file = '.codex/skills/gogoghost-balance/examples/rifles.json'
uv run --no-project --script $tool balance --file $file
```

## 建立对照

1. 复制[步枪示例](examples/rifles.json)作为输入。它故意包含会超出示例区间的候选，示例目标仅用于演示。没有策划目标时省略 `goals`，报告变化量和风险，不判定达标。
2. 固定 `target`、`trials`、`seed`、`hitChance` 与 `limitSeconds`。`builds` 放 2 到 16 套构筑，第一套使用现行配置作为基准。为每套给出不重名的 `label`。用 `weapon`、`cards`、`damageMultiplier`、`fireRateMultiplier` 描述配置和角色倍率。每次只改一个因素便于归因。
3. 仅候选可带非空 `set`。允许 `damage`、`shotsPerSecond`、`projectileCount`、`ammoCapacity`、`ammoCost`，在卡牌与角色倍率之前计算。不向资产写入临时值。多弹丸依赖实际散射参数，不能同时指定分裂卡和弹丸数。
4. 按任务给出的上下界设置 `goals`。`minClearRate` 是 0 到 1 的比例，`minMedianSeconds`、`maxMedianSeconds`、`maxP95Seconds` 均为秒，边界相等算通过。时限过短时先检查 `timeouts` 和缺失的分位数。
5. 用不同目标血量、命中率和种子复跑接近阈值的方案，区分稳定差异和样本波动。清波总时间含固定波间等待。若要看单体击杀或装填，改用单波靶场并保留原场景结果。

## 判断候选

| 观察 | 操作 |
| --- | --- |
| `rows[].delta` | 候选减去首组。`medianPercent` 表示相对时间变化，`clearRatePoints` 是百分点。基准时间为零或分位数缺失时不计算百分比。 |
| `lowClearRate`、`medianNotReached`、`p95NotReached` | 先查漏弹、时限与装填。缺失分位数不按零秒处理。 |
| `tooFast`、`tooSlow`、`longTail` | 对照目标区间，检查换弹次数、平均有效伤害、溢出和慢样本。 |
| 伤害提高但清波没变 | 复算每个目标需要的命中数。例如 100 生命的目标面对 99 和 100 伤害时需要的命中数分别是 2 和 1。 |

默认返回所有候选并将请求与结果写入 `.ai-cache/analysis/balance-*.json`。需要按目标验收时同时给出非空 `goals` 和 `--strict`，任一行含标记就返回 1，基准也在内。返回 0 表示比较完成且未触发所选检查，2 表示输入或执行未获验证。需要锁定 Unity 实例时加 `--pid <PID>`。

## 从比较走到配置预览

`rows[].dataRequest` 只携带所选候选的武器字段，卡牌选择与玩家倍率不会写回。用[游戏配置](../gogoghost-game-data/SKILL.md)的 `gogoghost_data(pid, action="plan", payload=dataRequest)` 核对差异。没有配置修改任务时止于预览。明确要改时按该 Skill 的摘要流程执行，回读资产，以相同场景、种子和试次复算，再做[实战验证](../gogoghost-performance/SKILL.md)。
