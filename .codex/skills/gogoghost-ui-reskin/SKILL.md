---
name: gogoghost-ui-reskin
description: "对 GoGoGhost 现有 uGUI 面板批量换色、替换 Sprite、调整 TMP 颜色、对照设计稿检查视觉状态且保留交互和 Inspector 引用时使用。"
---

# GoGoGhost 面板换肤

先读取项目导航并按[UI 排错](../gogoghost-ui-debug/SKILL.md)记录原图、节点和交互。根据设计稿列出明确指定的颜色、图片和适用状态。优先复用项目已有的 Sprite，保留数据绑定、动效、选中状态和布局。如素材尚未导入，先确认原图、切片边界和使用范围。工具不解析 PSD，不自动导入或更改共享资源。

## 对照节点

在 GoGoGhost 根目录运行。以下[暖色示例](examples/warm.json)针对[创建弹窗示例](../gogoghost-ui-create/examples/dialogs.json)的第一张。已有其他面板时换成实际键和本次请求，避免创建无关资产。

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/content.py'
$key = 'SupplyPreviewPanel'
$file = '.codex/skills/gogoghost-ui-reskin/examples/warm.json'
uv run --no-project --script $tool ui inspect --key $key --report
$out = @(uv run --no-project --script $tool ui plan --file $file --report)
if ($LASTEXITCODE) { throw ($out -join ' ') }
$p = $out[0] | ConvertFrom-Json
$p.data.plan | ConvertTo-Json -Depth 12
```

- 将 `skin.key` 指向已注册的普通 Prefab。`skin.changes` 最多 64 项。从 `details.images` 或 `details.texts` 精确复制 `path`，根节点写 `.`。不处理重名、嵌套实例或存在丢失引用的面板。
- `color` 用 `#RRGGBB` 保留原透明度，或用 `#RRGGBBAA` 明确修改透明度。只改 Image 和 TMP 文字。核对前景与底色是否易读。
- 替换 Image 时可加 `"sprite":{"path":"Assets/Resources/UI/PausePanel/Pause Background Mask.png","name":"Pause Background Mask"}`。路径限定到已导入的项目图片，同图多切片需指定唯一名称。检查原图尺寸、宽高比和九宫格边距。不要改动共享图集或手写 Prefab。

## 应用并复核

仅在用户要求落地且 `before`、`after` 与指定节点一致时，使用同一计划。项目 MCP 等价调用为 `gogoghost_ui(pid, action="apply", payload=原请求, digest=预览摘要)`。保留已有脏场景和 Prefab 编辑现场。应用前后同一面板有变化时重新预览。

```powershell
uv run --no-project --script $tool ui apply --file $file --pid $p.processId --digest $p.data.digest
if ($LASTEXITCODE) { throw '停止写入，先读取当前面板状态' }
uv run --no-project --script $tool ui inspect --key $key --report
```

逐项对比颜色和资源路径，确认绑定、层级、布局、按钮和文字内容未变。比较同一尺寸下的截图，复测正常、悬停、按下、禁用与关闭重开。说明实际验证过的状态。断连后优先回读。还原时根据原值单独制订反向计划，工具不支持将 Sprite 置空。
