# GoGoGhost

GoGoGhost 是一个基于 Unity 的 roguelike-style 射击游戏 Demo。本文档用于快速定位项目入口和顶层目录职责；如果本文档与真实文件树不一致，以真实文件为准，并优先更新 README。

## 项目入口

- Unity 版本：`6000.4.3f1`
- 解决方案：`GoGoGhost.slnx`
- 运行时代码工程：`Assembly-CSharp.csproj`
- 编辑器代码工程：`Assembly-CSharp-Editor.csproj`
- 输入配置：`Assets/InputSystem_Actions.inputactions`
- 主要资源与脚本导航：`Assets/README.md`
- 脚本职责导航：`Assets/Scripts/README.md`

## 根目录职责

- `Assets/`：Unity 项目资源、场景、Prefab、设置和游戏脚本。
- `Packages/`：Unity Package Manager 依赖清单与锁文件，改动会影响整个项目。
- `ProjectSettings/`：Unity 项目设置，包含渲染、输入、标签、质量等全局配置。
- `Library/`、`Temp/`、`Logs/`、`UserSettings/`：Unity 本地缓存与用户环境文件，不应作为项目内容手动维护。
- `.codex/`：Codex 本地工作流配置与技能说明。
- `.claude/`：Claude 本地工作流配置。
- `.vscode/`：VS Code 工作区配置。
- `AGENTS.md`：本仓库给 AI 代理的开发约束。
- `CLAUDE.md`：Claude 相关开发约束。

## 编辑规则

- 不要手写编辑 `.unity`、`.prefab`、`.asset` 文件，必须通过 Unity Editor 修改。
- 不要手动创建、编辑或删除 `.meta` 文件，让 Unity Editor 自动维护 GUID。
- 不要改动 `Library/`、`Temp/`、`Logs/`、`UserSettings/`。
- 新增脚本或资源后，回到 Unity Editor 聚焦窗口，让 Unity 自动导入并生成对应 `.meta`。
