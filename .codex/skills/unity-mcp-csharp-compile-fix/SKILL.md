---
name: unity-mcp-csharp-compile-fix
description: "Use when GoGoGhost C# scripts changed or Unity reports CSxxxx, 编译失败、Console 红字、域重载断连，或需要确认 Unity 真实编译结果。"
---

# GoGoGhost C# 编译与修复

以这次 Unity 编译的编号和错误数为准。静态分析、请求回执、旧的空 Console 都不能证明编译通过。

## 在项目根目录运行

使用项目指定版本的 Unity 打开当前工作副本，等待导入完成。检查本机 `uv --version`。项目级 `.codex/config.toml` 通过 stdio 启动 `gogoghost`，首次需要解析固定版本的服务端。无需另开 HTTP 服务或改全局配置。

```powershell
$verify = 'Packages/com.coplaydev.unity-mcp/Server~/verify.py'
uv run --no-project --script $verify status
uv run --no-project --script $verify compile
```

1. 检查 `projectRoot` 与当前根目录一致、`pluginSource=Embedded`，记下 `processId`。同名项目按路径区分。忙碌、正在游玩或测试时先等它结束。
2. `compile` 刷新磁盘改动，向 Unity 请求编译，跨域重载等待新编号，默认上限 300 秒。仅在同一进程、编号已变、导入与编译均结束、`compilationFailed=false`、`errorCount=0` 时通过。需要证明确实发生重编时用 `compile --require-rebuild`，未重编将返回 2。普通模式若 `assemblyCount=0`，注明本轮没有程序集需要重编。刚修改了代码却没有重编时，要核实文件已导入、编译缓存或此前的自动编译记录。无法解释就报告未验证。
3. 共享枚举位于 `GoGoGhost.Shared`，不可引用 Unity。`GoGoGhost.Framework` 引用 `UnityEngine.UI`，不可反向引用客户端。`Assets/Scripts/GoGoGhost.Client.asmdef` 覆盖 Bootstrap、Client 和 Playtest，显式引用前两层、UnityEngine.UI、Unity.TextMeshPro 和 Unity.InputSystem。找不到面板键或启动类时核对实际程序集和自动引用。试玩接口及调用点需保留 `UNITY_EDITOR` 条件，另验 Player 编译。详见 [脚本导航](../../../Assets/Scripts/README.md)。
4. 失败时按程序集和首条根因分组，依据 `errors` 中的文件、行列和错误码检查代码。最多保留 20 条错误，`errorsTruncated=true` 时用 `read_console(action="get",types=["error"],filter_text="error CS",format="detailed")` 补证。保留用户日志。只修与任务有关的问题，再运行 `compile` 并核对新编号。
5. 报告结果编号、程序集数量、错误与警告数、所修文件，仍失败时列首个阻塞点。编译通过后按需要使用 `unity-mcp-automated-tests`。

## 直接使用 MCP 时

| 情况 | 操作 |
| --- | --- |
| 定位 | 查看 `mcpforunity://instances`，只在路径匹配时用 `set_active_instance(instance="名称@哈希")`。再用 `gogoghost_status` 核对根目录、进程和 `lastCompilation.id`。 |
| 开始 | 调用一次 `refresh_unity(mode="force",scope="all",compile="request",wait_for_ready=false)`。 |
| 重载中断 | 每次重连都重新核对绝对路径、Embedded 和进程。进程变化立即终止本轮。旧编号继续轮询 `gogoghost_status` 直到新编号或超时。只重试读取。 |
| 超时、进程已变、无新编号 | 标记未验证，报告阻塞。若首次打开就因编译错误无法加载插件，先从本工程 Editor 日志排查，再重连实测。 |

退出码 `0` 表示本次检查通过，`1` 表示本次编译失败，`2` 表示未验证。`status` 的退出码仅说明连接检查结果。
