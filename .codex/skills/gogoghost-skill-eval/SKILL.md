---
name: gogoghost-skill-eval
description: "在 GoGoGhost 新增或维护本地 Skill 时，检查元数据、路由用例、Unity MCP 工具契约和实测证据，验收修复前后对照。"
---

# 本地 Skill 评测

从项目根目录执行。项目 Skill 指 `.codex/skills` 下的 `gogoghost-*` 和 `unity-mcp-*`。保留其他通用 Skill。

```powershell
$evalTool = '.codex/skills/gogoghost-skill-eval/scripts/evaluate.py'
uv run --no-project --script $evalTool --report
uv run --no-project --script $evalTool --pid $editorPid --session $sessionId --report
uv run --no-project --script $evalTool --pid $editorPid --pair $beforeId $afterId --report
```

1. 离线检查项目 Skill 目录名、名称与描述、AGENTS 导航、相对链接、脚本和项目 MCP 白名单。沿用现有单行双引号描述。每个 Skill 至少一条[用例](evals/cases.json)。新增 Skill 时补上容易混淆的实际提问和关键工具。
2. `metadataRoutes` 用英文单词与相邻两个汉字的重合度检查描述可区分性，平分视为失败。这项检查不能证明模型会自动选对 Skill。实测路由时只给待测模型看每条 `prompt`，将它的首选 Skill 记为按 `id` 索引的 JSON 对象，用 `--predictions 路径` 评估整组，另看 `suppliedRoutes`。
3. `$editorPid` 来自本项目 `gogoghost_status`。带 PID 核对 Embedded、实际工具列表与诊断参数，要求新样本来自这个进程的最近一次编译。未带 PID 时仅离线复核，不能说明编辑器目前可用。
4. 从[逐弹追踪](../gogoghost-combat-trace/SKILL.md)、[自主试玩](../gogoghost-ai-playtest/SKILL.md)、[靶位](../gogoghost-scenario/SKILL.md)或[动画检查](../gogoghost-animator/SKILL.md)取 `diagnostics.json` 所属会话 ID。可重复传 `--session`，核对归属、退出、截图、输入、实际扣弹、目标、逐弹伤害、击杀和升级读档。对照用 `--pair`，先传失败样本，再传修复后相同条件、不同编译的成功样本。单独传有问题的旧样本应报失败。配对仅对比首个固定目标。
5. 退出码 0 表示本次选中的项目通过，1 表示存在可复核的问题，2 表示数据缺失、来源冲突或验证不完整。加 `--report` 保存到 `.ai-cache/skill-eval/`。核对每个 `session` 的 `animationWarnings`，逐弹验收不覆盖动画缺项。图片校验只检查路径、尺寸与文件结构，应另打开图片复核画面。
