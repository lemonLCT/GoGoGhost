# GoGoGhost — Unity 项目约束

## 引擎与技术栈
- Unity 6000.4.3f1
- URP (Universal Render Pipeline)，渲染配置在 `Assets/Settings/`（Mobile 与 PC 两套）
- 新输入系统 (Input System Package)，配置在 `Assets/InputSystem_Actions.inputactions`
- TextMesh Pro 用于 UI 文本
- NavMesh 用于敌人寻路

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
- 用 `[Header("...")]` 给字段分组
- 数值字段用 `[Min(...)]` 等 Attribute 做边界保护
- 在 `Awake()` 里 `GetComponent` 缓存到私有字段，**不要在 Update 里调**

## 性能约束（移动端目标）

- 不在 `Update` / `FixedUpdate` / `LateUpdate` 里调用：`GetComponent`、`Find`、`FindObjectOfType`、`new`（除值类型外）
- 高频生成对象（子弹、敌人、特效）必须用对象池，**不要直接 `Instantiate`/`Destroy`**
- 协程优于 `Invoke` / `InvokeRepeating`
- 避免在热路径用 LINQ 与字符串拼接
- 字符串比较用 `==`，不要用 `string.Equals` 加 `StringComparison` 之外的形式

## 我不希望 Claude 主动做的事

- 不要重构现有代码，除非我明确要求
- 不要创建设计文档 / 总结文件 / 实现笔记（`Assets/README.md` 与 `Assets/Scripts/README.md` 是例外，专供 AI 导航）
- 不要给已有代码加注释，除非逻辑确实非显然
- 不要给字段、方法补 XML doc 注释
- 不要"顺手"加错误处理、参数校验、防御性 null 检查 —— 内部代码相信调用方
- 不要引入新的第三方包 / Asset Store 资产，先问我
- 不要碰 git（commit / push / branch），等我明确说

## 我希望 Claude 做的事

- 改动 `.cs` 文件后，提醒我"记得回 Unity Editor 让它重新编译并生成 .meta"
- 修改/新增涉及 Inspector 字段的 MonoBehaviour 时，提醒我哪些 Prefab/Scene 上的实例可能需要重新拖引用
- 看到我代码里有性能反模式（Update 里 GetComponent 等）时直接指出，不要等我问

## 检索代码的导航规则

项目中存在两个**专供 Claude 阅读的 README**（已 gitignore，不会进仓库）：

- `Assets/README.md` —— 顶层目录说明
- `Assets/Scripts/README.md` —— 每个脚本的功能说明

**检索/探索代码前必须先读这两个 README**，再决定要打开哪些具体文件。这能避免无谓的 Glob/Grep 全局扫描。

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
