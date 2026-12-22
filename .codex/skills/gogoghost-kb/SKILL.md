---
name: gogoghost-kb
description: "Use when working on GoGoGhost and looking up project history or change impact. 适用于查询项目知识库、历史提交、踩坑与修复依据，追溯跨模块调用链、评估变更影响或确定回归范围。"
---

# GoGoGhost 项目知识库

先用「实体 + 现象」定位条目，再读正文、关联项和原始依据。纯查询可离线完成，不需要打开 Unity。实际操作按 [项目导航](../../../AGENTS.md) 使用相应 Skill。

## 从问题到证据

1. 先看 [Assets 导航](../../../Assets/README.md) 和目标目录的 README，再定位代码。常用入口为 [运行时](../../../Assets/Scripts/README.md)、[编辑器](../../../Assets/Editor/README.md)、[EditMode](../../../Assets/Editor/Tests/README.md)、[PlayMode](../../../Assets/Tests/README.md)。
2. 在项目根目录运行 [检索脚本](scripts/kb.py)，或直接打开下表的 Markdown。脚本使用 Python 3.10+ 标准库。可把 `python $kb` 换为 `uv run --offline --no-project --script $kb`。
3. 读命中条目和「关联」中的上下游。`read` 会按文件名和方法声明列出当前行号，包含重载。回到代码确认生效分支、调用方和数据来源。方法存在只能证明找到声明。
4. 回答时给出结论、适用条件、文件与方法、历史依据、建议回归和未验证项。分清现行代码、历史观测、推断与本轮实测。若不一致，以现行代码和可复现行为为准，指出过期条目。无命中时回查 README、源码与测试，不编造原因。

```powershell
$kb = '.codex/skills/gogoghost-kb/scripts/kb.py'
python $kb list
python $kb search '换枪 读档 重复给卡牌效果'
python $kb read weapon-restore
python $kb search RunCheckpointService.Capture
python $kb read wave-checkpoint
python $kb search '击杀没算 HUD' --domain combat --limit 3
python $kb search PlayerWeaponController.RestoreSaveData
python $kb search Assets/Scripts/Client/Modules/Save/SaveManager.cs
python $kb search f3af2fd
python $kb history '法杖'
python $kb check
```

| 主题 | 先看哪一段 |
| --- | --- |
| [run](references/run.md) | SceneFlow 场景切换、选档进场、暂停返回、波初快照、升级队列和结算 |
| [save](references/save.md) | 主备损坏、背包实例、换枪读档、全局音量和相机设置 |
| [combat](references/combat.md) | 飞行怪命中、击杀归属与 HUD、三组修复前后样本 |
| [weapons](references/weapons.md) | 武器参数来源、法杖与持续伤害、捡枪换绑 |
| [enemies](references/enemies.md) | 对象池、NavMesh 与攻击槽、动画状态 |
| [ui](references/ui.md) | Esc 穿透、列表复用、血条、宽屏布局、中心射线和动态缺字 |
| [content](references/content.md) | 配置到运行时、资源依赖和老档兼容 |
| [verification](references/verification.md) | 战斗试算边界、性能对照、Skill 与 MCP 验收 |

`search` 支持条目 ID、文件、方法、至少 7 位提交号、完整会话 ID 或关键词。关键词按标题、检索词和全文重合排序，中文单字请补限定词。`history` 查 [提交索引](references/history.tsv) 的摘要、条目 ID 或哈希，`-` 表示未单列知识。合并提交保留父提交线索。搜索未命中、条目定位失效或检查待处理时返回 1，参数错误返回 2。

## 可复用的排查方法

借鉴修仙 demo 的 `nshslgkb` 客户端检索方式、本地架构手册第 05 至 08 与 11 节、UI 排错与隔离试玩流程。项目结论取自 GoGoGhost，外部知识库的远端正文未参与建库。

- 配置从源数据查到产物，再查实际消费者。这里依次核对定义、注册、运行时实例和旧档稳定 ID。
- 多段技能分开验证载体、效果、最后一击和结算。对照相机选中、弹体接触、有效扣血、死亡归属、玩家数值与显示。
- 动态 UI 在复用后回读实际实例、绑定和点击结果。多比例对照时从 Canvas 找到第一个偏离预期的子节点，再分查图形、字形和射线。静态资源检查与真实交互各留一份依据。
- 故障按同条件保留失败和成功证据。明确输入、版本、可复现范围与尚未覆盖的场景。不要将编辑器观测外推到真机。

## 维护

- [历史索引](references/history.tsv) 首行数据记录建库基线。范围列 `base` 表示该提交及其全部祖先，`other` 记录当时本地其他引用独有的提交。提交标题与变更路径用来定位，关键结论还需核对差异、当前实现或实测。基线外记录只用于追溯，不证明当前分支采用了其中的实现。
- 只有用户已授权只读 Git 时才运行 `python $kb review`。它核对基线祖先集合，分别列出当前 HEAD 和其他本地引用的新增提交。同时报告基线以来工作区内资源、项目设置、内置插件、Skill 和导航的变更，跳过本库和 Python 缓存。按已记录的 C# 文件提示关联条目。输出只供筛查，不会改写索引。缺少历史时先核实分支和克隆范围。
- 更新时按主题合并重复问题。沿用 `## 条目ID 标题`、检索词、现象与条件、证据和局限、入口、验证、关联。字段名后用全角空格。方法写成反引号包裹的 `文件名.方法名`，重名时加上级目录。核对范围内的提交后按新到旧补全 TSV，保留完整哈希和范围列。原有旁支提交进入基线时应更新范围。
- 同步 [检索样例](evals/cases.json)，运行 `check` 和 [项目 Skill 评测](../gogoghost-skill-eval/SKILL.md)。静态检查不执行游戏或测试。历史会话原件若已失效，说明只能引用摘录。
