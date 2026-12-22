# GoGoGhost — Unity 项目约束

## 引擎与技术栈
- Unity 6000.4.3f1
- URP (Universal Render Pipeline)，渲染配置在 `Assets/Settings/`（Mobile 与 PC 两套）
- 菜单使用 Input System Package（配置在 `Assets/InputSystem_Actions.inputactions`），玩家移动、相机和武器仍使用 UnityEngine.Input。
- TextMesh Pro 用于 UI 文本
- NavMesh 用于敌人寻路

## 项目 Skill 与 Unity MCP

- 项目 Skill 统一在 `.codex/skills/<skill-name>/SKILL.md` 中存放、发现和维护。新增或迁移前先检查该目录，优先更新已有 Skill。配套脚本和参考资料放在对应 Skill 子目录，跨 Skill 的 Unity 工具留在本地插件中。
- 本地插件位于 `Packages/com.coplaydev.unity-mcp/`。在已信任的 GoGoGhost 工程打开 Codex，由 `.codex/config.toml` 使用 `uv` 启动项目级 `gogoghost` 服务。先用 `gogoghost_status` 核对当前工程根目录、Unity 进程和 `Embedded` 来源。
- 修改 C#、排查编译错误或确认重编结果时，使用 [unity-mcp-csharp-compile-fix](.codex/skills/unity-mcp-csharp-compile-fix/SKILL.md)。
- 运行指定用例、EditMode 或 PlayMode 回归时，使用 [unity-mcp-automated-tests](.codex/skills/unity-mcp-automated-tests/SKILL.md)。
- 查看当前场景、玩家、武器、敌人、升级选项和 UI 时，使用 [gogoghost-game-state](.codex/skills/gogoghost-game-state/SKILL.md)。
- 在独立存档中模拟按键、移动、开火、点击和单步复现时，使用 [gogoghost-input](.codex/skills/gogoghost-input/SKILL.md)。
- 让 AI 自主试玩、查找异常并留存证据时，使用 [gogoghost-ai-playtest](.codex/skills/gogoghost-ai-playtest/SKILL.md)。只操作本次创建的会话。
- 批量生成对话框、双栏对比面板、注册表和按钮引用时，使用 [gogoghost-ui-create](.codex/skills/gogoghost-ui-create/SKILL.md)。
- 接入面板生命周期、数据刷新、选择事件及现有游戏逻辑时，使用 [gogoghost-ui-coding](.codex/skills/gogoghost-ui-coding/SKILL.md)。
- 排查 UI 引用、文字缺字、层级、遮挡和点击失败时，使用 [gogoghost-ui-debug](.codex/skills/gogoghost-ui-debug/SKILL.md)。
- 按节点更换面板的图片和配色并验证交互时，使用 [gogoghost-ui-reskin](.codex/skills/gogoghost-ui-reskin/SKILL.md)。
- 查询、校验、批量修改或派生物品、武器与卡牌配置时，使用 [gogoghost-game-data](.codex/skills/gogoghost-game-data/SKILL.md)。
- 检查场景、Prefab、资源引用和导入设置时，使用 [gogoghost-resource-check](.codex/skills/gogoghost-resource-check/SKILL.md)。
- 模拟武器与卡牌的伤害、击杀弹数、装填和清波用时，使用 [gogoghost-combat-sim](.codex/skills/gogoghost-combat-sim/SKILL.md)。
- 对比多套武器、卡牌和临时数值方案，检查清波率、时间区间和伤害阈值，使用 [gogoghost-balance](.codex/skills/gogoghost-balance/SKILL.md)。分析不写入配置。
- 在独立试玩中测待机与开火的帧耗时、GC、内存、渲染和射击节奏，使用 [gogoghost-performance](.codex/skills/gogoghost-performance/SKILL.md)。
- 固定本局真实敌人、距离、偏移和枪械卡牌，使用 [gogoghost-scenario](.codex/skills/gogoghost-scenario/SKILL.md)。
- 排查准星选中、弹道交点、伤害、击杀归属和 HUD 击杀数，使用 [gogoghost-combat-trace](.codex/skills/gogoghost-combat-trace/SKILL.md)。自然追击、升级和读档回归见自主试玩。
- 只读检查敌人 Animator 状态、驱动动作名和运行时绑定，使用 [gogoghost-animator](.codex/skills/gogoghost-animator/SKILL.md)。
- 查询项目知识库、历史踩坑、跨模块调用链、改动影响和回归范围时，使用 [gogoghost-kb](.codex/skills/gogoghost-kb/SKILL.md)。按主题回查现行代码与测试，具体操作沿用对应 Skill。
- 新增、改动或验收本地 Skill 时，使用 [gogoghost-skill-eval](.codex/skills/gogoghost-skill-eval/SKILL.md) 核对导航、路由用例、工具可用性和实测证据。
- 生成面板、换肤和修改配置时先运行 `plan`，核对目标与差异，用同一进程和原请求的摘要执行 `apply`。按请求范围写入，完成后回读并验证。

## 目录结构
```
Assets/
  Scripts/
    GoGoGhost.Client.asmdef  编译 Bootstrap、Client 和仅在编辑器内生效的 Playtest
    Bootstrap/       启动检查、GameRoot 和常驻管理器初始化
    Shared/Common/   通用枚举，编译到不引用 Unity 的 GoGoGhost.Shared
    Framework/       GoGoGhost.Framework 包含 Audio、Pool、Storage、UI 基础设施
    Client/
      Flow/          SceneNames 与 SceneFlow 管理切场，GameManager 管状态，RunManager 控制单局时机，RunCheckpointService 处理快照
      Data/          Config 静态配置、Runtime 查询接口与只读索引、Local/Save 存档结构
      Modules/       背包、存档、设置服务
      Gameplay/      战斗、波次与角色等玩法。输入、相机、拾取和升级由 GameRoot 绑定依赖，武器恢复只用查询接口
      UI/            Registry 面板注册、主菜单、HUD、背包、升级、暂停、选档、设置和结算
    Playtest/        受管试玩输入与战斗观测
  Res/               普通资源，含 Audio、Animation、Materials、Prefabs
  Resources/         按 Resources.Load 路径加载的配置、预制体、动画与 UI
  Scenes/            启动、菜单、战斗和测试场景
  Settings/          URP 渲染管线配置
  Editor/            编辑器工具与 EditMode 测试
  Tests/PlayMode/    运行时流程回归
```

新增脚本必须放进对应 feature 目录；不确定属于哪个时先问。

## 硬性规则（违反会破坏项目，不是风格偏好）

- **禁止手动创建/编辑/删除 `.meta` 文件**。它们由 Unity Editor 自动维护，乱动会导致 GUID 错乱、资产引用全部失效
- **禁止手写编辑 `.unity` / `.prefab` / `.asset` 文件**。这些是 YAML 但行序敏感，必须通过 Unity Editor 修改
- **禁止改动 `Library/` `Temp/` `Logs/` `UserSettings/`**。这些是本地缓存，会被 Unity 自动重建
- **新增 `.cs` 脚本后必须提醒用户**：回到 Unity Editor 让其聚焦窗口生成对应 `.meta`，否则提交后队友拉取会丢引用
- **改动 `ProjectSettings/` 与 `Packages/` 前先确认**，这些影响整个项目



## 代码风格（沿用现有代码）

- MonoBehaviour 文件名 = 类名
- 私有字段：`camelCase`，无下划线前缀（例：`maxHealth`、`isDead`、`statusController`）
- 公开属性：`PascalCase`，用表达式体（例：`public float MaxHealth => maxHealth;`）
- Inspector 暴露字段用 `[SerializeField] private`，**不要直接 `public` 字段**
- 用 `[Header("...")]` 给字段分组，使用中文为分组命名
- 数值字段用 `[Min(...)]` 等 Attribute 做边界保护
- 在 `Awake()` 里 `GetComponent` 缓存到私有字段，**不要在 Update 里调**

## 性能约束（移动端目标）

- 不在 `Update` / `FixedUpdate` / `LateUpdate` 里调用：`GetComponent`、`Find`、`FindObjectOfType`、`new`（除值类型外）
- 高频生成对象（子弹、敌人、特效）必须用对象池，**不要直接 `Instantiate`/`Destroy`**
- 协程优于 `Invoke` / `InvokeRepeating`
- 避免在热路径用 LINQ 与字符串拼接
- 字符串比较用 `==`，不要用 `string.Equals` 加 `StringComparison` 之外的形式

## 我不希望 Codex 主动做的事

- 不要重构现有代码，除非我明确要求
- 不要创建设计文档 / 总结文件 / 实现笔记（`Assets/README.md` 与 `Assets/Scripts/README.md` 是例外，专供 AI 导航）
- 不要给已有代码加注释，除非逻辑确实非显然
- 不要给字段、方法补 XML doc 注释
- 不要"顺手"加错误处理、参数校验、防御性 null 检查 —— 内部代码相信调用方
- 不要引入新的第三方包 / Asset Store 资产，先问我
- 不要碰 git（commit / push / branch），等我明确说
- 不对 Art 资源文件夹做说明

## 我希望 Codex 做的事
- 回答前先检查问题有没有错误的前提、逻辑跳跃和信息缺失，不要迎合我，要独立判断。
- 区分事实、推断和主观观点；不同意可以直接指出，给出依据、风险和替代解释。

- 改动 `.cs` 文件后，提醒我"记得回 Unity Editor 让它重新编译并生成 .meta"
- 修改/新增涉及 Inspector 字段的 MonoBehaviour 时，提醒我哪些 Prefab/Scene 上的实例可能需要重新拖引用
- 看到我代码里有性能反模式（Update 里 GetComponent 等）时直接指出，不要等我问
- 每次要将代码推送到远程仓库时，都要在远程仓库新建一个分支，再将这个分支通过pull request合并到目标分支。
- 注明变量的含义以及每个函数的功能，如果逻辑太过复杂也要简单注释说明逻辑。
- 每次回复我前，加上 `主人` 的称谓
## 检索代码的导航规则

项目中存在**专供 Codex 阅读的 README**：

- `Assets/README.md` —— 顶层目录说明
- `Assets/*/README.md` —— 每个脚本的功能说明

**检索/探索代码前必须先读 README**，再决定要打开哪些具体文件。这能避免无谓的 Glob/Grep 全局扫描。

如果 README 里写的内容和实际代码不一致，**以代码为准**，并提醒我更新 README。

## 新增脚本时的额外义务

每次新增 `.cs` 脚本（不只是修改），必须：

1. 在 `Assets/Scripts/README.md` 对应小节追加一行说明该脚本的功能
2. 顺手删去无用的注释 —— 包括但不限于：
   - 解释 WHAT 的注释（命名良好的代码已经表达了 WHAT）
   - 引用当前任务/PR/issue 编号的注释（"为 #123 加的"）
   - `// removed xxx` 这类标记已删代码的注释
   - 自动生成的模板注释（Visual Studio / Unity Editor 模板注入的样板注释）
   - 已过期、与代码不符的注释
   保留：解释 WHY 的注释（隐藏约束、不变量、特定 bug 的 workaround、反直觉的行为）
3. 检查当前目录下文件与文件夹数量，超过十个则额外创建一个`README.md`说明目录结构，并移除父路径的README的重复导航
