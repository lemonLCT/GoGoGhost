---
name: gogoghost-ui-create
description: "在 GoGoGhost 新建 uGUI 弹窗、确认框、选项面板，批量生成 Prefab、自动绑定 TMP 和 Button、注册 UIConst 与 PanelRegistry，或预览 UI 生成计划时使用。"
---

# GoGoGhost 批量创建 UI

在项目根目录执行。先读 `Assets/README.md` 和 `Assets/Scripts/README.md`，核对相近的面板、控制器和用户要完成的操作。现有界面换色或替图用[换肤](../gogoghost-ui-reskin/SKILL.md)。列表、背包格子、战斗 HUD 或复杂布局用[面板逻辑接入](../gogoghost-ui-coding/SKILL.md)定制布局。

## 描述面板

1. 用 `gogoghost_status` 确认当前路径、进程、Embedded 来源和空闲编辑模式。用 `gogoghost_ui(pid, action="inspect")` 查看注册表。已有键不能重复生成。多实例时给相应命令加 `--pid`。
2. 按[两个中文弹窗示例](examples/dialogs.json)准备 UTF-8 JSON。临时请求放进 `.ai-cache/content/`，保留示例。一次可创建 1 到 10 张居中弹窗。`key` 满足 `^[A-Z][A-Za-z0-9]+Panel$`，最长 48 字符。标题限 24 字单行，正文限 156 字、最多 5 行。用 `\n` 控制换行，按实际画面复核自动换行。
3. 每张配置 1 到 3 个按钮。键以英文字母开头，后接字母或数字，最多 32 字符。避开 `Title`、`Body`、`Accent`、`Left`、`Right` 和重名。标签单行最多 10 字，首项高亮。至少一项 `close=true`。仅展示和回传选项键，不自动发放道具或改变玩法。
4. 需要左右对比时按[双栏示例](examples/comparison.json)加 `columns`。恰好两栏，每栏 `heading` 限 20 字单行，`body` 最多 4 行，每行 24 字以内。此时面板正文作为单行副标题，限 40 字。示例展示的是配置快照。生成前用[游戏配置](../gogoghost-game-data/SKILL.md)查询最新值，动态变化交给控制器刷新。
5. 执行只读预览。示例路径换成本次请求，检查所有目标、补字和注册表变化。

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/content.py'
$file = '.codex/skills/gogoghost-ui-create/examples/dialogs.json'
uv run --no-project --script $tool ui inspect
$out = @(uv run --no-project --script $tool ui plan --file $file --report)
if ($LASTEXITCODE) { throw ($out -join ' ') }
$p = $out[0] | ConvertFrom-Json
$p.data.plan | ConvertTo-Json -Depth 10
```

## 写入与验证

只有用户要求实际创建且计划符合范围时执行。MCP 用同一 `payload`、`pid` 和 `digest` 调用 `gogoghost_ui` 的 `apply`。保留脏场景和 Prefab Stage，避免在有未保存改动时执行。收到过期摘要或域重载断连后检查已有文件与注册结果，再决定是否重做计划。不要重发写请求。

```powershell
uv run --no-project --script $tool ui apply --file $file --pid $p.processId --digest $p.data.digest
if ($LASTEXITCODE) { throw '先核对文件与 Unity 状态' }
uv run --no-project --script Packages/com.coplaydev.unity-mcp/Server~/verify.py compile
```

- 检查 `Assets/Resources/Prefabs/Panel/Generated/` 的新 Prefab。生成器在 `Assets/Scripts/Client/UI/Registry/GeneratedPanelRegistry.cs` 中扩展 `UIConst` 和 `PanelRegistry` 两个静态分部类，通过 `RegisterGeneratedPanels` 补充路径。首次生成前可以没有该文件。生成文件和两个分部类定义必须同属 `GoGoGhost.Client`，检查 Registry 下是否有额外的程序集定义。只有原字库缺字时才在 `Assets/Fonts/DialogGlyphs/` 复用或生成静态补字字库。不要手改 Unity 序列化文件或 `.meta`。
- 按[编译修复](../unity-mcp-csharp-compile-fix/SKILL.md)确认新注册生效。逐张运行 `ui inspect --key <面板键>`，核对绑定、按钮和字形。按[UI 排错](../gogoghost-ui-debug/SKILL.md)执行 `preview <面板键>` 并看截图。
- 交付生成路径、每个按钮的关闭规则、编译及实测结果。需要业务效果时继续接入控制器并验证真实入口。新增脚本按项目约定更新导航并提醒生成 `.meta`。
