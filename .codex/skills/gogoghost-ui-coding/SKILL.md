---
name: gogoghost-ui-coding
description: "在 GoGoGhost 用 C# 接入 uGUI、BasePanel、UIManager，编写 Controller 和事件、处理面板开关及数据刷新、为生成弹窗绑定玩法，或开发自定义复杂面板时使用。"
---

# GoGoGhost 面板逻辑接入

先读 `Assets/README.md`、`Assets/Scripts/README.md`、[UI 框架](../../../Assets/Scripts/Framework/UI/README.md) 和[业务界面](../../../Assets/Scripts/Client/UI/README.md)。沿现有入口找到数据所有者、业务动作、进入和退出条件。参考 `PowerUpgradeMenuController` 与 `PowerUpgradePanel` 的分工，再核对目标自身的关闭行为。查配置用[游戏数据](../gogoghost-game-data/SKILL.md)。

## 生成弹窗

用[批量创建 UI](../gogoghost-ui-create/SKILL.md)完成视图和路由。生成的 `GeneratedDialogPanel` 自己维护按钮监听。业务控制器通过 `GameRoot.Instance.UI` 获取实例，填充内容并订阅 `Selected`。以下片段假定已生成示例键，`OnSupplyChoice` 为控制器已有的回调。

```csharp
var dialog = (GeneratedDialogPanel)GameRoot.Instance.UI.OpenPanel(UIConst.SupplyPreviewPanel);
dialog.SetContent(title, message);
dialog.Selected -= OnSupplyChoice;
dialog.Selected += OnSupplyChoice;
```

- 按选项键分支，如 `Claim` 和 `Later`，不要拿翻译后的按钮文本作标识。将购买、发奖、扣费等请求交给实际持有数据的系统。执行前重新确认对象和条件，验证一次点击只提交一次。
- `close=true` 在通知订阅者前关闭旧窗口，回调可开下一个窗口。`close=false` 保持当前窗口，适合详情切换，需自行更新状态。`SetContent` 的动态文案不会自动扩充静态字库。
- 控制器提前退出时解除订阅。控制器在 `OnEnable` 订阅，在 `OnDisable` 对称解绑。若面板按需打开，按实例的实际持有周期配对。`BasePanel.ClosePanel` 默认禁用并销毁对象，部分业务面板会重写为缓存。重新打开时重新取实例。避免每帧查找对象、重新绑定或拼接文本。

双栏模板用 `dialog.SetColumn(0, leftTitle, leftBody)` 与 `dialog.SetColumn(1, rightTitle, rightBody)` 更新左右两栏。标题和内容均从控制器传入。武器示例使用静态配置计算的理论值。若要展示装备卡牌后的实际属性，应读取战斗系统当前值并明确显示口径。

## 自定义面板

1. 在 `Assets/Scripts/Client/UI/<功能>/` 继承 `BasePanel`。视图持有 `[SerializeField] private` 的 Button、Image、TMP_Text 和子控件，按中文 Header 分组。控制器负责业务事件和生命周期，视图暴露显示与交互意图。
2. 在 `Assets/Scripts/Client/UI/Registry/UIConst.cs` 定义唯一键，在同目录 `PanelRegistry.cs` 的 `CreatePanelPaths()` 中登记相对于 `Resources/Prefabs/Panel/` 的无扩展名路径。`GeneratedPanelRegistry.cs` 由生成器维护，与两个分部类同属 `GoGoGhost.Client`。`GameRoot.InitManagers()` 调用 `UIManager.Init(PanelRegistry.CreatePanelPaths())` 注入完整路径表。通过 Unity Editor 的预制体 API 创建或修改，绑定 Inspector 并检查序列化结果。不要手写 Prefab、场景或 meta。
3. 按[编译修复](../unity-mcp-csharp-compile-fix/SKILL.md)和[UI 排错](../gogoghost-ui-debug/SKILL.md)核查键、组件、布局和引用。用[自动化测试](../unity-mcp-automated-tests/SKILL.md)覆盖打开、取消、确认、关闭、重开、重复订阅与状态变化。实际业务路径要通过[受管试玩](../gogoghost-ai-playtest/SKILL.md)或专用 PlayMode 用例验证。报告实际跑过的入口、数据前后值和待绑定项。

## 选档与场景切换

- 通过 [SceneFlow](../../../Assets/Scripts/Client/Flow/SceneFlow.cs) 加载场景，场景名维护在同目录的 `SceneNames.cs`。启动、选档保持异步，暂停返回和结算跳转保持同步。
- 菜单每次打开选档面板后调用 `BindSlotSelected(BeginGameFromSlot)`，替换旧回调。面板在 `OnDisable` 清理回调。防重复选择、禁用按钮和淡出留在菜单控制器。
- 暂停和结算按钮先关各自的面板，再由 `SceneFlow` 切换状态并加载场景。暂停返回沿用最近的波初检查点。
