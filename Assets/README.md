# Assets 目录导航

本文件供 AI 和开发者快速定位项目资源。若本文与实际代码或资源不一致，以实际文件为准，并优先更新本文。

## 顶层目录

- `Art/`：美术与 UI 图片资源。`Art/UI/` 存放 HUD、准星、血条等界面图片；`weapon-skill-hud-figma-preview.png` 是 Figma 武器技能槽 UI 预览图。
- `Audio/`：音频文件与相关资源。
- `Editor/`：仅 Unity Editor 使用的脚本，例如 NavMesh 烘焙辅助工具与 GM/UI 测试菜单命令。
- `Materials/`：运行时材质资源，例如子弹、法杖、弹道等材质。
- `MobileDependencyResolver/`：移动端依赖解析相关插件内容。
- `Plugins/`：第三方或本地插件内容。
- `Prefab/`：Unity 预制体。禁止手写编辑 `.prefab` 文件，必须通过 Unity Editor 修改。
- `RPGMonsterWave02PBR/`：怪物模型与贴图资源包。
- `Scenes/`：Unity 场景与场景附属资源。禁止手写编辑 `.unity` 文件，必须通过 Unity Editor 修改。
- `Screenshots/`：开发过程截图与 HUD 检查截图。
- `ScriptableObjects/`：ScriptableObject 配置资源。
- `Scripts/`：游戏逻辑脚本，详见 `Assets/Scripts/README.md`。
- `Settings/`：URP、渲染器、Volume、NavMesh 等项目资源配置。改动前需要确认影响范围。
- `TextMesh Pro/`：TextMesh Pro 资源与示例脚本。
- `TutorialInfo/`：Unity 示例 Readme 与教程辅助资源。
- `_Recovery/`：Unity 自动恢复场景文件。通常不应主动修改。

## 资源编辑规则

- 不要手动创建、编辑或删除 `.meta` 文件。
- 不要手写编辑 `.unity`、`.prefab`、`.asset` 文件。
- 不要改动 `Library/`、`Temp/`、`Logs/`、`UserSettings/`。
- 新增资源后，回到 Unity Editor 聚焦窗口，让 Unity 自动导入并生成 `.meta`。
