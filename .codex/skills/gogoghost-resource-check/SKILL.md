---
name: gogoghost-resource-check
description: "在 GoGoGhost 做 UI、场景、预制体或资源合入检查，查 Missing Script、丢失引用、材质着色器、Resources 重名、重复文件、纹理或模型导入风险、Git 增量资源及场景与 Prefab 反向依赖时使用。"
---

# GoGoGhost 资源检查

先读 `Assets/README.md`，根据变动范围选择扫描根。项目内置 MCP 为 `gogoghost_resources(pid, roots, dependents=false)`，传入 `Assets/...` 的文件或目录数组。也可在 GoGoGhost 根目录运行下列命令。核对工程路径、PID 和 Embedded 来源，等待编辑器编译和导入结束。场景通过临时预览打开并关闭，扫描不保存场景或写回导入设置。

```powershell
$tool = 'Packages/com.coplaydev.unity-mcp/Server~/content.py'
uv run --no-project --script $tool resources scan --report
uv run --no-project --script $tool resources scan --root Assets/Scenes/MainMenuScene.unity --root Assets/Resources/Prefabs/Panel --report
uv run --no-project --script $tool resources scan --changed --strict --report
uv run --no-project --script $tool resources scan --root Assets/Scripts/Client/Gameplay/Enemy/FlyingRanged/FlyingRangedEnemy.cs --dependents --report
```

## 划定范围

- 默认查 `Assets/Resources`、`Assets/Scenes` 和 `Assets/Res`，覆盖动态加载资源、场景及普通预制体、材质、动画和音频。其他目录要显式设置 `--root`，可重复。根路径上限 256 个，每次最多检查 3000 个文件，必要时按子目录拆分。
- `--changed` 仅在 Git 工作副本用，包含 Assets 下相对 HEAD 的改动和未跟踪且未忽略的文件。meta 映射回资源路径。检查 `missingPaths` 以及删除和移动的资源，增量扫描无法覆盖未改动的引用方。涉及删除、改名或重用资源时，补扫相关场景与预制体。空范围和路径错误都要报告未验证。
- 不直接编辑或删除资产、meta 和导入文件。资源改动按用户范围使用 Unity Editor。导入风险需要结合目标平台、实际用途和运行时数据判断。

## 判读

1. 从返回的 `report` 打开 `.ai-cache/content/` 下的 JSON。先看 `roots`、`files`、`byExtension`、`errorFiles`、`affectedFiles` 和 `byCode`，再按 `issues[].path` 整理对象路径、组件和字段。`errors` 是命中次数，预制体及多个场景实例可能重复命中。`truncated=true` 表示只列最多 250 条详情，缩小范围再查。
   加 `--dependents` 时，按 Unity 静态依赖递归查找引用输入文件的 Assets 下场景和 Prefab，再扫描扩展后的全集。核对 `inputFiles`、`reverse.candidates`、`reverse.added`、`reverse.matches` 和 `reverse.truncated`。每个匹配项给出源数量和最多 16 个源路径。扩展文件中的其他历史缺陷也会被报告，区分引用关系和故障因果。已删除、缺失或按字符串动态加载的依赖需另行核实。
2. 按 `missing-script`、`missing-prefab`、`missing-reference` 区分缺脚本的节点、缺预制体的节点和失效字段。`byField` 按组件或数据类型及字段路径统计。多处 `Image.m_Sprite` 只说明同类字段失效，是否指向同一图片还需核对实际资源。再查材质 Shader 和范围内的 Resources 键冲突。空的可选引用不等于资源丢失。`scan-failed` 和 `hash-failed` 表示该项证据不完整。运行时按字符串加载的路径需另测。
3. 同尺寸文件按 SHA-256 比较。相同源文件可能使用不同切片和导入设置，不能直接合并。`bytes` 与 `largest` 反映源文件大小。超出 2048 的纹理、CPU 可读、未压缩、精灵 mipmap 和可读模型属于检查提示，不能据此断言显存或安装包占用。
4. 退出码 0 表示范围内没有错误或缺失路径，默认仍可能有警告。1 表示发现问题，`--strict` 会将警告也计入。2 表示请求或验证不完整。按相同范围复测，区分存量与新增。面板问题继续用[UI 排错](../gogoghost-ui-debug/SKILL.md)，配置注册用[游戏配置](../gogoghost-game-data/SKILL.md)。
