# UI 框架与接入规则

此目录管理面板键、加载和生命周期。主菜单、HUD、背包、三选一等视图和控制器按功能放在 [Client/UI/](../../Client/UI/README.md)。业务数据由玩家、武器、敌人、背包等模块持有。

- `UIConst.cs` 声明八个内置面板键。
- `UIManager.cs` 通过 `CreatePanelPaths()` 汇总路径，负责资源预加载、实例缓存、打开、关闭和 Canvas 配置。
- `BasePanel.cs` 保存面板键，定义默认的打开、关闭和销毁行为。
- `GeneratedPanelRegistry.cs` 由 [PanelTools.cs](../../../Editor/Content/PanelTools.cs) 在首次生成面板后写入，用分部类补充面板键和路径。

## 面板加载流程

1. `Bootstrap` 通过 `GameRoot.InitManagers()` 初始化 UI 路径表和缓存，异步预加载选档和设置面板。面板实例挂在各自场景的 Canvas 下。
2. 调用方使用 `UIConst` 中的键请求 `UIManager.OpenPanel()`。
3. `UIManager` 按 `Resources/Prefabs/Panel/` 下的相对路径加载 Prefab，并挂到 `UIRoot`。
4. Prefab 根对象必须挂载 `BasePanel` 或其派生类，否则无法进入面板缓存。

局内升级由 `PowerUpgradeMenuController` 监听 `GameState.ChoosingUpgrade`，通过 `UIManager` 打开或关闭 `PowerUpgrade/PowerUpgradePanel.prefab`。连续升级期间复用同一面板实例并刷新下一组选项。

对话框或双栏对比面板可用 [UI 生成工具](../../../../.codex/skills/gogoghost-ui-create/SKILL.md) 自动绑定和注册。自定义面板按以下步骤接入。

1. 在 `UIConst.cs` 增加唯一面板键。
2. 在 `UIManager.CreatePanelPaths()` 中登记相对路径，路径不包含 `Resources/Prefabs/Panel/` 前缀和 `.prefab` 后缀。
3. 通过 Unity Editor 创建或调整 `Assets/Resources/Prefabs/Panel/` 下的 Prefab，并挂载对应的 `BasePanel` 派生组件。
4. 在 [Client/UI 导航](../../Client/UI/README.md) 中补充新界面的脚本职责。

## 编码约束

- MonoBehaviour 文件名必须与类名一致。私有 Inspector 字段使用 `[SerializeField] private`，不要使用公开字段暴露引用。
- UI 组件引用优先在 Inspector 中绑定。若保留按子节点名称查找的回退逻辑，Prefab 节点名必须与代码约定一致。
- 当前玩家 HUD 的回退名称包括 `WeaponIcon`、`WeaponUidText`、`CurrentShot`、`AllShot`、`HealthSlider`、`HealthText`、`KillNums`（TMP 文本节点），弹药格名称使用 `AmmoPip_` 前缀。
- 在 `Awake()` 中缓存组件引用。禁止在 `Update()`、`LateUpdate()` 等热路径调用 `GetComponent`、`Find`、`FindObjectOfType`，也不要在热路径创建引用类型对象。
- 事件在 `OnEnable()` 中订阅，并在 `OnDisable()` 中对称取消订阅，避免面板重复打开后产生重复回调。
- 高频显示优先由事件驱动。确实需要逐帧刷新时，只更新发生变化的值，避免字符串重复分配和无效 UI 重建。
- 不要在 UI 脚本中直接 `Instantiate` 或 `Destroy` 高频对象。面板实例统一交由 `UIManager` 管理，其他高频对象使用项目对象池。
- 主面板声明需要绑定的 GameObject 并订阅事件，子组件负责各自的显示更新。

## 打开与关闭约束

- `BasePanel.ClosePanel()` 默认将 `IsRemove` 设为 `true` 并销毁实例，`UIManager` 随后从缓存移除该面板。
- 需要保留缓存的面板应重写 `ClosePanel()`，只隐藏 GameObject，不调用基类的销毁实现。
- 面板键必须在 `UIConst`、`panelPathDict` 和面板自身常量之间保持一致，避免同一界面产生多个缓存键。
- `UIManager.OpenPanel()` 依赖 `Init()` 已执行。不要在 `GameRoot` 完成 manager 初始化前调用它。

## Unity 资源约束

- 禁止手动创建、编辑或删除 `.meta` 文件。
- 禁止手写编辑 `.prefab`、`.unity`、`.asset` 文件。引用绑定、组件挂载和 Prefab 节点改名必须通过 Unity Editor 完成。
- 新增 `.cs` 后，需要回到 Unity Editor 聚焦窗口，让 Unity 自动编译并生成对应 `.meta`。
- 新增或修改 `[SerializeField]` 字段后，需要检查相关 Prefab 与 Scene 实例的 Inspector 引用是否完整。
