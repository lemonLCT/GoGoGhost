---
name: gogoghost-combat-sim
description: "在 GoGoGhost 里模拟战斗，按实际武器、卡牌、目标血量与刷怪波次估算 DPS、击杀弹数、首杀时间、装填、溢出伤害和清波概率。用于可复算的战斗推演或排查模拟与玩家实测的差异。"
---

# GoGoGhost 战斗模拟

从工程根目录运行。先看 `Assets/README.md` 和 `Assets/Scripts/README.md`，用 `gogoghost_status` 确认本工程、Embedded 来源和空闲的 Edit Mode。配置有未保存的改动时先说明会影响结果。C# 改动后先走[编译修复](../unity-mcp-csharp-compile-fix/SKILL.md)。

## 复现一组战斗

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/analysis.py'
uv run --no-project --script $tool combat --file .codex/skills/gogoghost-combat-sim/examples/scene.json
```

也可调用 `gogoghost_combat(pid, payload)`，`payload` 对应[示例 JSON](examples/scene.json)。需要特定实例时给命令加 `--pid <PID>`。脚本把输入、引擎版本、编译记录和结果写入 `.ai-cache/analysis/combat-*.json`。退出码 0 表示模拟完成，即使部分试次超时也会返回报告。退出码 2 表示没有可信结果，先查错误。

1. 用[游戏配置](../gogoghost-game-data/SKILL.md)的 `data query` 确认已登记的 `WeaponInfo.ItemID` 和 `WeaponCard.Id`。例如 `Gun_AK47`、`power`。`build.weapon` 必填，`cards` 按实际装入顺序给出。可指定 `damageMultiplier` 与 `fireRateMultiplier` 作为角色总倍率，默认都为 1。
2. `target` 二选一。`{"scene":"Scene_Demo"}` 或 `{"scene":"TestScene"}` 从预览场景读取一个已启用的 `EnemySpawner`、目标 Prefab 的最大生命、波数和波间等待。`excludedSceneEnemies` 列出不参与刷怪器清波判断的预放敌人。自定靶场可用 `{"health":100,"enemiesPerWave":10,"waves":2,"gapSeconds":10}`，仅 `health` 必填，默认每波一名、一波、零等待。
3. 先以 `hitChance=1`、`trials=1` 排查机制，再按用户给定或明确说明的假设估计分布。每枚弹丸独立抽样，`hitChance` 范围 0 到 1。`trials` 范围 1 到 512，`seed` 默认为 1，`limitSeconds` 默认为 60，范围 0.01 到 600。超出计算上限时减少试次、战斗时限或候选数，保留种子与输入。
4. 复核 `build.path`、`runtimePrefab` 与 `binding`。`explicit` 表示直接绑定，`runtimeFallback` 表示组件需运行时解析，`configOnly` 仅能说明配置值。后两者在确认实际装备前不能宣称玩家能获得该武器。
5. 先看 `firstTrialShots` 的前 16 次发射，再看 `summary`。报告试次数、清波率、首杀中位时间、清波中位数与 P95、平均射击数、命中数、装填数、有效伤害和溢出伤害。注明路径和假设。

## 解释结果

- `direct-hit-v1` 按满弹匣起步，首发记为 0 秒。半自动按理想节奏重新触发。同一次发射只瞄准一名敌人，额外伤害计入 `meanOverkill`。弹药不足下一发后，武器冷却、自动装填与等下一波可以重叠。`meanReloads` 只计后续发射实际用到的装填。
- `burstDps` 为全中且忽略装填的理论输出，`sustainedDps` 包含弹匣循环。`medianSeconds` 和 `p95Seconds` 将超时排在最后，若目标分位仍未清完则为 `null`。`meanCappedSeconds` 把超时按时限计入，不要只平均成功样本。
- 直接伤害使用项目卡牌的修正方法。支持 `power`、`urgency`、`split` 对应的类型及合法槽位，分裂替换原弹道。近战不支持分裂。拒绝未登记 ID、重复类型、灼烧、冰冻与火箭等模型未覆盖的请求。
- 目标是刷怪器的清波时间。模型忽略弹道飞行、走位、地形遮挡、穿透额外目标、敌人反击、帧取整与升级暂停。清波率不能当作玩家胜率。对比多套方案用[数值平衡](../gogoghost-balance/SKILL.md)，验证开火节奏、掉血或击杀归属用[性能分析](../gogoghost-performance/SKILL.md)的定向开火。
