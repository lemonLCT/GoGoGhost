---
name: gogoghost-game-data
description: "使用 GoGoGhost 的 ScriptableObject 查询物品、药水效果、武器与卡牌，比较理论 DPS，检查 ID、数据库注册、运行时索引和预制体，批量调整配置或克隆新变体。"
---

# GoGoGhost 游戏配置管理

先看 `Assets/README.md` 和 `Assets/Scripts/README.md`。配置位于 `Assets/Resources/GameData/`。使用根目录的脚本或 `gogoghost_data(pid, action, payload, digest)`，先核对当前路径、Embedded、Unity PID 与干净的编辑状态。单纯查询、诊断或估算只执行只读操作。

## 查询与检查

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/content.py'
uv run --no-project --script $tool data validate --report
uv run --no-project --script $tool data query --type WeaponInfo --report
uv run --no-project --script $tool data query --id Gun_AK47
uv run --no-project --script $tool data query --name AK
```

- `type` 和 `id` 精确匹配，`name` 匹配显示名或资产名的部分文本。按 `type + id` 确认唯一对象。物品与卡牌分别使用 ItemID 和 Id，治疗效果按资产名定位。区分数据库注册、资源存在和能否通过玩法获得。
- `rows` 包含路径、`registered`、`values`、`details` 和直接依赖。对比伤害、射速、弹丸数、弹药、卡槽和挂接情况。`nominalDps` 取正值伤害 × 每秒发射次数 × 每次弹丸数，任一缺失时不估算。要估算装填、卡牌和命中率对清波的影响，使用[战斗模拟](../gogoghost-combat-sim/SKILL.md)。修改前可做[数值对比](../gogoghost-balance/SKILL.md)。实际命中与运行时默认值需另测。
- [配置资产](../../../Assets/Scripts/Client/Data/Config/) 的 `allItems`、`allCards` 记录注册列表。数据库在 `OnEnable` 和 `Init()` 中重建[运行时索引](../../../Assets/Scripts/Client/Data/Runtime/)。索引仅保留同一 ID 的首项。启动要求两个数据库非空且每个条目均可索引，缺项、空 ID 或重复 ID 都会阻止进入主菜单。
- `validate` 检查条目、重复 ID、未注册、效果引用、武器数值与恢复预制体。先记录基线。检查 `issues` 的路径和原因，区别错误、警告与未验证。`--strict` 会让警告也返回 1，退出 2 需排查连接或请求。不得把警告自动改成猜测的配置。

## 准备批次

按[三类变体示例](examples/variants.json)编写本次 UTF-8 JSON。每批 `changes` 包含 1 到 32 项，`set` 只传需要改的字段。修改现有卡牌例如 `{"changes":[{"type":"PowerCard","id":"power","set":{"damageBonus":0.18}}]}`，其中 0.18 表示加成 18%。优先用 `query` 返回的 `values` 核对字段及数值类型。

| 类型 | 可写字段 |
| --- | --- |
| WeaponInfo、UsableItemInfo | itemName、description、maxStackSize |
| WeaponInfo 另有 | damage、shotsPerSecond、projectileCount、ammoCapacity、ammoCost、cardSlotCount、knockback、explosionRadius |
| PowerCard | displayName、damageBonus |
| UrgencyCard | displayName、fireRateBonus |
| SplitCard | displayName、projectileCount、angleStep |
| HealItemEffect | amount，仅修改原效果。更改共享效果前要查清引用它的物品 |

新增变体时指定同类型 `cloneFrom` 和新 `id`，新 ID 以英文字母或数字开头，后续可含短横线和下划线，最长 48 字符。不得同时修改与复制同一模板。已有 ID、任意资源引用和类型不开放给 `set`。武器模板需要一个包含唯一 WeaponBase 的运行时预制体。消耗品效果、图标和其他未指定引用沿用模板。

```powershell
$file = '.codex/skills/gogoghost-game-data/examples/variants.json'
$out = @(uv run --no-project --script $tool data plan --file $file --report)
if ($LASTEXITCODE) { throw ($out -join ' ') }
$p = $out[0] | ConvertFrom-Json
$p.data.plan | ConvertTo-Json -Depth 12
```

## 写入并回读

`plan` 只读。核对前后值、注册数据库、目标文件和原模板。用户要求实际落地时，用本次已核对的请求文件、进程和摘要执行以下命令。过期计划要重新查询，断连或回滚异常先检查注册表和文件，禁止盲目重发。

```powershell
uv run --no-project --script $tool data apply --file $file --digest $p.data.digest --pid $p.processId
if ($LASTEXITCODE) { throw '先核对写入状态和错误详情' }
uv run --no-project --script $tool data validate --report
foreach ($change in $p.data.plan) {
    uv run --no-project --script $tool data query --type $change.type --id $change.id
}
```

新增配置位于 `Items/Generated` 或 `WeaponCards/Generated`，自动加入对应数据库。新武器还会在 `Assets/Resources/Prefabs/GeneratedWeapons/` 创建独立运行时预制体并回绑新配置。核对原模板未变、新 ID 可查、引用指向正确，再做[资源检查](../gogoghost-resource-check/SKILL.md)与[自动化测试](../unity-mcp-automated-tests/SKILL.md)。游戏内是否可获得、可使用或能跨存档恢复需要对应入口的单独证据。禁止手写资产或 meta。
