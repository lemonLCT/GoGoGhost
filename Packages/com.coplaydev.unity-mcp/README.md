# GoGoGhost 的 Unity MCP

本项目嵌入 Coplay MCP for Unity 9.6.8，版本来源见 [package.json](package.json)。修改插件直接编辑本目录中的源文件。升级时保留 GoGoGhost 的状态工具、连接管理和测试任务处理逻辑。

1. 用 [工程指定的 Unity 版本](../../ProjectSettings/ProjectVersion.txt) 打开 GoGoGhost，等脚本导入完成。编辑器默认启动本工程的 stdio 桥接。连接信息在当前工作副本的 `.ai-cache/unity-mcp/` 下。
2. 确认 `uv --version` 可用。在已信任的 GoGoGhost 目录新开 Codex 会话，[项目配置](../../.codex/config.toml) 会启动 [gogoghost 服务](Server~/gogoghost.py)。首次解析固定版本的 Python 服务端及依赖需要可用的软件源或本地缓存。无需 Auto-Setup、全局 Codex 配置或 HTTP 服务。
3. 调用 `gogoghost_status`，确认工程路径、Unity 进程及 `pluginSource=Embedded`。如无连接，检查 Unity 的 **Window > MCP for Unity** 中 stdio 桥接是否运行。
4. 后续按项目统一的 [编译修复 Skill](../../.codex/skills/unity-mcp-csharp-compile-fix/SKILL.md) 或 [自动化测试 Skill](../../.codex/skills/unity-mcp-automated-tests/SKILL.md) 执行。
5. 用[状态读取](../../.codex/skills/gogoghost-game-state/SKILL.md)、[输入模拟](../../.codex/skills/gogoghost-input/SKILL.md)和[自主试玩](../../.codex/skills/gogoghost-ai-playtest/SKILL.md)验证实际玩家操作。服务暴露 `gogoghost_game_state`、`gogoghost_play_session`、`gogoghost_input` 和 `gogoghost_screenshot`，游戏相关的 C# 处理器位于 `Assets/Editor/Playtest/`，直接读取本项目的游戏程序集。
6. 编辑模式下用 `gogoghost_ui` [生成](../../.codex/skills/gogoghost-ui-create/SKILL.md)、[检查](../../.codex/skills/gogoghost-ui-debug/SKILL.md)或[换肤](../../.codex/skills/gogoghost-ui-reskin/SKILL.md)，用 `gogoghost_data` 处理[游戏配置](../../.codex/skills/gogoghost-game-data/SKILL.md)，用 `gogoghost_resources` [检查资源](../../.codex/skills/gogoghost-resource-check/SKILL.md)。[content.py](Server~/content.py) 可从工程根目录调用相同的 MCP 工具。修改前核对 `plan` 的差异，再以相同 JSON、进程和返回的摘要运行 `apply`。生成后先编译，再按 [UI 接入](../../.codex/skills/gogoghost-ui-coding/SKILL.md) 和试玩流程回归。
7. [analysis.py](Server~/analysis.py) 调用 `gogoghost_combat` 做[战斗模拟](../../.codex/skills/gogoghost-combat-sim/SKILL.md)，调用 `gogoghost_balance` 做[数值对比](../../.codex/skills/gogoghost-balance/SKILL.md)。这两项只读编辑器的配置。`gogoghost_performance` 在受管试玩中做[性能分析](../../.codex/skills/gogoghost-performance/SKILL.md)。处理器位于 `Assets/Editor/Analysis/`。模型结果存入 `.ai-cache/analysis/`，实测帧与截图存入 `.ai-cache/playtests/<session>/`。

8. [diagnostics.py](Server~/diagnostics.py) 用 `gogoghost_scenario` 设置[指定靶位](../../.codex/skills/gogoghost-scenario/SKILL.md)，用 `gogoghost_combat_trace` 记录[逐弹证据](../../.codex/skills/gogoghost-combat-trace/SKILL.md)，用 `gogoghost_animator` 核对[动画绑定](../../.codex/skills/gogoghost-animator/SKILL.md)。自然追击和受控清波分别走 `hunt` 和 `trace`。角色、存档和截图只属于当前试玩会话。
9. `gogoghost_resources` 可传 `dependents=true` 扩展到引用指定资源的场景与预制体。用[Skill 评测](../../.codex/skills/gogoghost-skill-eval/SKILL.md)核对工具注册和试玩证据。

在工程根目录检查连接、查询面板、运行分析示例或执行工具自身的离线测试。后五条命令无需打开 Unity，依赖须已缓存。

```powershell
uv run --no-project --script Packages/com.coplaydev.unity-mcp/Server~/verify.py status
uv run --no-project --script Packages/com.coplaydev.unity-mcp/Server~/content.py ui inspect --key PausePanel
uv run --no-project --script Packages/com.coplaydev.unity-mcp/Server~/analysis.py combat --file .codex/skills/gogoghost-combat-sim/examples/scene.json
uv run --offline --no-project --script Packages/com.coplaydev.unity-mcp/Server~/test_verify.py
uv run --offline --no-project --script Packages/com.coplaydev.unity-mcp/Server~/test_content.py
uv run --offline --no-project --script Packages/com.coplaydev.unity-mcp/Server~/test_analysis.py
uv run --offline --no-project --script Packages/com.coplaydev.unity-mcp/Server~/test_diagnostics.py
uv run --offline --no-project --script .codex/skills/gogoghost-ai-playtest/scripts/test_playtest.py
```

---

## 上游通用操作参考

以下是上游编辑器窗口的通用说明。GoGoGhost 使用上述项目配置。

## Open the window
- Unity menu: Window > MCP for Unity

The window has four areas: Server Status, Unity Bridge, MCP Client Configuration, and Script Validation.

---

## Quick start
1. Open Window > MCP for Unity.
2. Click “Auto-Setup”.
3. If prompted:
   - Select the packaged server folder (`Server`) if you want to run the bundled implementation.
   - Install Python and/or uv/uvx if missing so the server can be managed locally.
   - For Claude Code, ensure the `claude` CLI is installed.
4. Click “Start Bridge” if the Unity Bridge shows “Stopped”.
5. Use your MCP client (Cursor, VS Code, OpenClaw, Claude Code) to connect.

---

## Server Status
- Status dot and label:
  - Installed / Installed (Embedded) / Not Installed.
- Mode and ports:
  - Mode: Auto or Standard.
  - Ports: Unity (varies; shown in UI), MCP 6500.
- Actions:
  - Auto-Setup: Registers/updates your selected MCP client(s), ensures bridge connectivity. Shows “Connected ✓” after success.
  - Rebuild MCP Server: Rebuilds the Python based MCP server
  - Select server folder…: Choose the local `Server` folder (dev only; usually not needed when using uvx).
  - Verify again: Re-checks server presence.
  - If Python isn’t detected, use “Open Install Instructions”.
- HTTP Server Command foldout:
  - Expands to display the exact `uvx` command Unity will run.
  - Includes a copy button and the “Start Local HTTP Server” action so you can launch or reuse the command elsewhere.

---

## Unity Bridge
- Shows Running or Stopped with a status dot.
- Start/Stop Bridge button toggles the Unity bridge process used by MCP clients to talk to Unity.
- Tip: After Auto-Setup, the bridge may auto-start in Auto mode.

---

## MCP Client Configuration
- Select Client: Choose your target MCP client (e.g., Cursor, VS Code, Windsurf, Claude Code).
- Per-client actions:
  - Cursor / VS Code / Windsurf:
    - Auto Configure: Writes/updates your config to launch the server via `uvx` with the current package version:
      - Command: uvx (or your overridden path)
      - Args: --from <git-url> mcp-for-unity
    - Manual Setup: Opens a window with a pre-filled JSON snippet to copy/paste into your client config.
    - Choose UV Install Location: If uv/uvx isn’t on PATH, select the executable.
    - A compact “Config:” line shows the resolved config file name once uv/server are detected.
  - Claude Code:
    - Register with Claude Code / Unregister MCP for Unity with Claude Code.
    - If the CLI isn’t found, click “Choose Claude Install Location”.
    - The window displays the resolved Claude CLI path when detected.
  - OpenClaw:
    - Uses `~/.openclaw/openclaw.json` and the `openclaw-mcp-bridge` plugin.
    - MCP for Unity writes `plugins.entries.openclaw-mcp-bridge.config.servers.unityMCP`.
    - OpenClaw follows the currently selected MCP for Unity transport (`HTTP` or `stdio`).
    - The bridge exposes a proxy tool such as `unityMCP__call`.

Notes:
- The UI shows a status dot and a short status text (e.g., “Configured”, “uv Not Found”, “Claude Not Found”).
- Use “Auto Configure” for one-click setup; use “Manual Setup” when you prefer to review/copy config.

---

## Script Validation
- Validation Level options:
  - Basic — Only syntax checks
  - Standard — Syntax + Unity practices
  - Comprehensive — All checks + semantic analysis
  - Strict — Full semantic validation (requires Roslyn)
- Pick a level based on your project’s needs. A description is shown under the dropdown.

---

## Troubleshooting
- Python or `uv` not found:
  - Help: [Fix MCP for Unity with Cursor, VS Code & Windsurf](https://github.com/CoplayDev/unity-mcp/wiki/1.-Fix-Unity-MCP-and-Cursor,-VSCode-&-Windsurf)
- Claude CLI not found:
  - Help: [Fix MCP for Unity with Claude Code](https://github.com/CoplayDev/unity-mcp/wiki/2.-Fix-Unity-MCP-and-Claude-Code)

---

## Tips
- Use Cmd+Shift+M (macOS) / Ctrl+Shift+M (Windows, Linux) to toggle the MCP for Unity window.
- Enable “Show Debug Logs” in the header for more details in the Console when diagnosing issues.

---
