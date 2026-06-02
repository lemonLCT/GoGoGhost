# GoGoGhost

GoGoGhost 是一个基于 Unity 的 roguelike-style 射击游戏 Demo。

## 项目入口

- Unity 版本：6000.4.3f1
- 解决方案：`GoGoGhost.slnx`
- 运行时代码工程：`Assembly-CSharp.csproj`
- 编辑器代码工程：`Assembly-CSharp-Editor.csproj`
- 输入配置：`Assets/InputSystem_Actions.inputactions`

## 根目录导航

- `Assets/`：Unity 项目资产与游戏脚本，详见 `Assets/README.md`。
- `Packages/`：Unity Package Manager 依赖清单与锁文件。
- `ProjectSettings/`：Unity 项目设置。改动会影响整个项目，修改前需要确认范围。
- `.codex/`：Codex 本地工作流配置与技能说明。
- `.claude/`：Claude 本地工作流配置。
- `.vscode/`：VS Code 工作区配置。
- `AGENTS.md`：本仓库给 AI 代理的开发约束。
- `CLAUDE.md`：Claude 相关开发约束。

## 编辑规则

- 不要手写编辑 `.unity`、`.prefab`、`.asset` 文件。
- 不要手动创建、编辑或删除 `.meta` 文件。
- 不要改动 `Library/`、`Temp/`、`Logs/`、`UserSettings/`。
- 新增脚本后，回到 Unity Editor 聚焦窗口，让 Unity 自动导入并生成 `.meta`。
