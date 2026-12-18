---
name: gogoghost-ui-debug
description: "排查 GoGoGhost 按钮点不到、遮挡、布局错位、字体缺字、文字不显示、弹窗开关异常、预制体丢引用或需要自动截图验收时使用。"
---

# GoGoGhost UI 排错与预览

先只读复现。记下期望画面、入口、场景和实际分辨率。工程根目录运行以下命令，或将键通过 `gogoghost_ui(pid, action="inspect", payload={"key":"PausePanel"})` 传入。脚本会核对项目和 Embedded 来源。编辑模式查看资产，运行时通过[状态读取](../gogoghost-game-state/SKILL.md)观察实例。

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/content.py'
uv run --no-project --script $tool ui inspect --key PausePanel --report
```

| 现象 | 先查什么 | 怎样确认 |
| --- | --- | --- |
| 面板打不开 | 注册键、实际资源路径、根节点 BasePanel 和 `issues` | 核对控制器触发条件，运行时看 `panels` 与错误 |
| 按钮无效 | `details.bindings`、`buttons`、`images`、`raycastTarget`、父级遮罩 | 查活动、交互、可见性和中心射线命中。运行时监听不会计入 `persistentListeners` |
| 遮挡或错位 | 同一 Canvas 下逐层比较父容器与 `layout.sibling`、锚点、pivot、尺寸和位置 | 同级后绘制的元素通常盖在前面。另查嵌套 Canvas 排序、布局组件、Mask 与安全区。拉伸锚点下 `size` 是 sizeDelta |
| 文字消失 | `details.texts` 的文本、颜色透明度、字体、字号、自动缩放、`missingGlyphs` | 复核动态赋值、回退字体和父容器裁剪。静态缺字列表不涵盖运行时新文案 |

## 自动验收

仅对[生成并编译](../gogoghost-ui-create/SKILL.md)的弹窗运行以下命令。示例键需换成已注册的实际键。从空闲、无脏场景的 Edit Mode 启动。

```powershell
$play = '.codex/skills/gogoghost-ai-playtest/scripts/playtest.py'
uv run --no-project --script $play preview SupplyPreviewPanel
```

- 先校验预制体，再在独立试玩的主菜单打开。检查底层开始按钮不可点击，先点击保留窗口的选项，再逐个测试关闭选项，必要时重新打开。确认回到主菜单并退出本次 Play。
- 打开返回的 `report` 和同目录下的 PNG。检查 `steps`、选项键、`cleanExit`、截图实际尺寸、换行和文字裁切。命令退出码 0 只覆盖这次交互断言。它不能证明事件订阅者已实际发奖，也不能代表全部分辨率。
- 既有界面按[单步输入](../gogoghost-input/SKILL.md)走正常入口。用[自主试玩](../gogoghost-ai-playtest/SKILL.md)复测完整路线。`UIManager` 采用 1920×1080 参考分辨率，宽高匹配 0.5，跨分辨率问题分别在目标尺寸复现。只报告实际测过的尺寸。
- 记录键、节点路径、预期、实际、证据帧、最小修复和复测结果。修复时沿用[面板生命周期](../gogoghost-ui-coding/SKILL.md)，不要通过绕过按钮命中测试掩盖遮挡。
