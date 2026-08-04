# UI 目录约束与导航

本文档用于快速定位 `Assets/Scripts/UI/` 下的脚本职责，并约束 UI 代码的放置方式。若本文与实际代码不一致，以 `.cs` 文件为准，并同步更新本文档。

## 目录职责

- 本目录只负责界面展示、面板生命周期、UI 事件绑定和显示数据转换。
- 玩家、武器、敌人、背包等业务状态由对应模块持有；UI 读取状态或调用公开入口，不在这里复制游戏规则和持久化数据。
- 通用面板基础设施放在本目录根层；某个具体界面的脚本放进以该界面命名的子目录。

## 文件导航

### 根目录

- `UIConst.cs`：集中声明 `UIManager` 使用的面板键。
- `BasePanel.cs`：面板基类，保存面板名称并提供默认的打开、关闭和销毁行为。
- `UIManager.cs`：面板加载、实例缓存、打开与关闭入口，同时负责创建或配置屏幕空间 Canvas。

### PlayerPanel

- `PlayerPanel/PlayerPanel.cs`：旧版玩家 HUD 的直接事件绑定实现，保留供尚未迁移的 Prefab 或场景使用。
- `PlayerPanel/PlayerPresenter.cs`：玩家 HUD 的展示层数据汇总器，将玩家生命和武器状态转换为 ViewModel，并通过事件通知界面刷新。
- `PlayerPanel/Panel.cs`：基于 `PlayerPresenter` 的战斗 HUD 实现，同时显示武器、弹药与玩家生命；`TestScene` 当前使用此组件。
- `PlayerPanel/PlayerHealthHudController.cs`：独立的玩家生命 HUD 控制器，支持血条平滑过渡。
- `PlayerPanel/EnemyHealthBar.cs`：敌人头顶血条，读取 `IDamageable` 生命比例并按需朝向主相机。

当前同时保留 `PlayerPanel` 与 `Panel` 两套玩家 HUD 实现，且都使用 `PlayerPanel` 面板键。`TestScene` 仅挂载 `Panel`；修改其他场景或 Prefab 前，必须先在 Unity Editor 中确认实际挂载的组件，同一个对象不要同时挂载两套实现。

### Pause

- `Pause/PausePanel.cs`：暂停面板视图，负责继续游戏按钮的事件绑定。
- `Pause/PauseMenuController.cs`：协调暂停输入、暂停面板、玩家控制组件和鼠标状态。

### MainMenu

- `MainMenu/MainMenuController.cs`：主菜单开始按钮、鼠标状态、淡出动画和战斗场景加载控制器。
- `Assets/Editor/Tests/MainMenuSceneContractTests.cs`：验证主菜单 UI 引用、全局对象、战斗场景入口和 Build Index 契约。

## 面板加载流程

1. `GameRoot.Awake()` 调用 `UIManager.Init()` 初始化面板路径表和缓存。
2. 调用方使用 `UIConst` 中的键请求 `UIManager.OpenPanel()`。
3. `UIManager` 按 `Resources/Prefabs/Panel/` 下的相对路径加载 Prefab，并挂到 `UIRoot`。
4. Prefab 根对象必须挂载 `BasePanel` 或其派生类，否则无法进入面板缓存。

新增受 `UIManager` 管理的面板时，需要同步完成以下事项：

1. 在 `UIConst.cs` 增加唯一面板键。
2. 在 `UIManager.Init()` 的 `panelPathDict` 中登记相对路径，路径不包含 `Resources/Prefabs/Panel/` 前缀和 `.prefab` 后缀。
3. 通过 Unity Editor 创建或调整 `Assets/Resources/Prefabs/Panel/` 下的 Prefab，并挂载对应的 `BasePanel` 派生组件。
4. 在本 README 的文件导航中补充新脚本职责。

## 编码约束

- MonoBehaviour 文件名必须与类名一致；私有 Inspector 字段使用 `[SerializeField] private`，不要使用公开字段暴露引用。
- UI 组件引用优先在 Inspector 中绑定。若保留按子节点名称查找的回退逻辑，Prefab 节点名必须与代码约定一致。
- 当前玩家 HUD 的回退名称包括 `WeaponIcon`、`WeaponUidText`、`CurrentShot`、`AllShot`、`HealthSlider`、`HealthText`，弹药格名称使用 `AmmoPip_` 前缀。
- 在 `Awake()` 中缓存组件引用；禁止在 `Update()`、`LateUpdate()` 等热路径调用 `GetComponent`、`Find`、`FindObjectOfType`，也不要在热路径创建引用类型对象。
- 事件在 `OnEnable()` 中订阅，并在 `OnDisable()` 中对称取消订阅，避免面板重复打开后产生重复回调。
- 高频显示优先由事件驱动；确实需要逐帧刷新时，只更新发生变化的值，避免字符串重复分配和无效 UI 重建。
- 不要在 UI 脚本中直接 `Instantiate` 或 `Destroy` 高频对象；面板实例统一交由 `UIManager` 管理，其他高频对象使用项目对象池。
- UI 组件主面板中优先声明需要绑定和更改的 GameObject 对象，具体组件更新逻辑在其他脚本中实现，并在当前UI主面板中订阅事件

## 打开与关闭约束

- `BasePanel.ClosePanel()` 默认将 `IsRemove` 设为 `true` 并销毁实例，`UIManager` 随后从缓存移除该面板。
- 需要保留缓存的面板应重写 `ClosePanel()`，只隐藏 GameObject，不调用基类的销毁实现。
- 面板键必须在 `UIConst`、`panelPathDict` 和面板自身常量之间保持一致，避免同一界面产生多个缓存键。
- `UIManager.OpenPanel()` 依赖 `Init()` 已执行；不要在 `GameRoot` 完成 manager 初始化前调用它。

## Unity 资源约束

- 禁止手动创建、编辑或删除 `.meta` 文件。
- 禁止手写编辑 `.prefab`、`.unity`、`.asset` 文件；引用绑定、组件挂载和 Prefab 节点改名必须通过 Unity Editor 完成。
- 新增 `.cs` 后，需要回到 Unity Editor 聚焦窗口，让 Unity 自动编译并生成对应 `.meta`。
- 新增或修改 `[SerializeField]` 字段后，需要检查相关 Prefab 与 Scene 实例的 Inspector 引用是否完整。
