# 面板生命周期、输入与显示

## modal-input 按 Esc 关闭设置，暂停界面也跟着消失

检索词　Esc 关闭设置穿透暂停 关闭帧 恢复游戏 底层按钮 点击穿透 鼠标 键盘 SettingsPanel

`139f238` 接入设置，`504c979` 修复模态窗口输入穿透。一个物理按键可能被同一帧中两个 Update 读到。只判断面板此刻是否打开会受脚本执行顺序影响。

1. 若暂停控制器先读 Esc，IsPanelOpen 为真，停止切换。若设置面板先关，UIManager.ClosePanel 已记录 Time.frameCount，WasPanelClosedThisFrame 仍为真。下一帧新的 Esc 才允许暂停控制器处理。
2. 鼠标另有一条路径。PausePanel 打开设置前禁用继续、设置、保存返回按钮，订阅 Closed。取消、Esc、应用都经过 CloseSettingsPanel，先关窗再通知，底层解绑并恢复交互。仅应用会持久化更改。其他路径若绕开关闭事件，需检查底层按钮能否恢复。
3. 主菜单和暂停菜单都可以打开设置。暂停中依次测试 Esc、取消、应用和再次打开，核对仍为 Paused、timeScale 为 0、光标可用、一次按键只关闭一层。再按 Esc 应正常返回 Playing。主菜单侧不应引入战斗状态。分别核对 Keyboard.current 与玩家使用的 UnityEngine.Input。

入口　`SettingsPanel.Update` `SettingsPanel.CloseSettingsPanel` `UIManager.ClosePanel` `UIManager.WasPanelClosedThisFrame` `PauseMenuController.IsSettingsInputCaptured` `PausePanel.SetInteractionEnabled` `PausePanel.HandleSettingsPanelClosed`

验证　`SettingsUiContractTests.ModalInputBoundary_TracksCloseFrameAndBlocksPauseToggle` `SettingsUiContractTests.PausePanel_CanDisableAndRestoreUnderlyingActions` `GameManagerStateTest.PauseMenuController_TogglesPlayingAndPaused`

关联　`game-state` `panel-binding` `slot-recovery` `settings-flow`

## panel-binding 打不开、看不见、TMP 缺字或按钮被遮挡

检索词　UIManager UIConst PanelRegistry 面板注册表 界面 面板黑屏 打不开 预制体 绑定 TMP 缺字 遮挡 文字不显示 点击无效 换肤 分辨率 Raycast

`187f551` 处理面板开关，`71ded94` 调整玩家面板，`ef4b370` 让强化选择接入 UI 框架，`2a1c417` 补心形字形。先分开判断资源、实例、渲染、交互和业务变化，避免看到一张正常截图就结束。

| 症状 | 定位顺序 |
| --- | --- |
| 找不到窗口 | UIConst 键 → PanelRegistry.CreatePanelPaths 固定项与生成项 → GameRoot.InitManagers 注入的路径表 → Resources/Prefabs/Panel/ 下相对路径 → 根节点 BasePanel → 当前 Canvas 和 UIRoot。PlayerPanel 键对应的 HUD 实现查 Panel 与 PlayerPresenter |
| 首次正常，重开不刷新 | OpenPanel 优先复用有效实例。BasePanel 默认禁用并销毁，子类可覆盖，ClosePanel 按 IsRemove 决定是否移出字典。关开前后比较实例、订阅和最新数据 |
| 个别字符方框或全段空白 | 先读取实际 TMP 文本。个别缺字检查字形与 fallback，动态 SetContent 不保证静态补字库已覆盖。整段空白查父级激活、透明度、裁剪、材质、排序和文字区域 |
| 看见却点不到 | 在实际分辨率核对 Canvas 缩放、遮罩、上层装饰的 Raycast Target、CanvasGroup、按钮 interactable 与 EventSystem。用真实点击验证，直接调用回调会绕过命中 |
| 预览可点但业务无变化 | 追踪按钮键、实际订阅者、修改数据的系统、事件与刷新。检查次数和状态，不用按钮文案判断业务分支 |

按 [UI 排错](../../gogoghost-ui-debug/SKILL.md) 取同尺寸前后图。生成用 [面板创建](../../gogoghost-ui-create/SKILL.md)，接入逻辑用 [UI 编码](../../gogoghost-ui-coding/SKILL.md)，只改样式用 [换肤](../../gogoghost-ui-reskin/SKILL.md)。换肤还要复核绑定、点击与禁用状态没变。

面板键和路径都在 `Assets/Scripts/Client/UI/Registry/`。自定义面板查 `UIConst.cs` 和 `PanelRegistry.cs`。生成弹窗另查同目录的 `GeneratedPanelRegistry.cs`，首次生成前可以没有该文件。三个文件应同属 `GoGoGhost.Client`，分部类不能跨程序集。确认生成器通过 `RegisterGeneratedPanels` 补齐路径，启动时由 GameRoot 调用 `UIManager.Init(PanelRegistry.CreatePanelPaths())`。

入口　`PanelRegistry.CreatePanelPaths` `GameRoot.InitManagers` `UIManager.Init` `UIManager.OpenPanel` `BasePanel.ClosePanel` `Panel.OpenPanel` `PlayerPresenter.Bind` `PanelTools.Inspect` `PanelSkin.Process`

验证　`TestSencePanelReplacementTests.PlayerPanelRoot_UsesNewPanelOnly` `PowerUiTests.UIManager_RegistersPowerUpgradePanelRoute` `ContentToolsTests.SkinPlanPreservesBindingsAndAlpha` `ContentToolsTests.GeneratedPanelRegistrationExtendsClientRegistry` `ContentToolsTests.GeneratedTemplateBindsButtonsAndLabelsInPreview`

关联　`modal-input` `rebind-list` `asset-chain` `kill-credit` `ui-layout` `font-glyph`

## rebind-list 复用列表后点错项，或一次点击执行两次

检索词　动态列表 复用 选项错位 回调 重复订阅 选择强化 删档 槽位回调 选项键 按钮事件

从 `80639c1` 的升级选择与 `139f238` 的存档入口看两个不同的标识。借鉴成熟项目列表复用的排查方法，每次刷新后都从当前可见实例反查业务对象。

- 强化页 Show 按这次选项数量显示或隐藏节点，写标题和描述，为当前选项捕获下标并更新监听。Select 交给 Power。连续升级可立即换一批选项，确认第二次选择取新列表。不要把一次展示的下标当成跨局 ID。
- 槽位页 RefreshEntries 按摘要重新 Configure，SaveSlotEntry 保存真实槽号。删除先记录 pendingDeleteSlot，确认后才操作。用隔离存档检查空槽和损坏槽，删除或取消后再选另一槽，核对槽号和可交互状态。
- 选档面板每次打开由当前菜单通过 BindSlotSelected 绑定回调，OnDisable 清除回调。关开后点选无响应时，先查当前面板实例绑定了谁，再查按钮传出的槽号。返回主菜单重选时，确认只有当前菜单收到一次选择，旧菜单没有响应。
- 通用对话框按稳定选项键分支。若选项配置为关闭，Select 先关闭旧窗口，再发出所选的键，订阅者可在回调里重开同名窗口。控制器退出时解除自己的监听，不要把强化按钮清除运行时监听的做法套到共享按钮上。

入口　`PowerUpgradePanel.Show` `PowerUpgradePanel.Select` `Power.SelectUpgrade` `SaveSlotPanel.RefreshEntries` `SaveSlotEntry.Configure` `SaveSlotEntry.HandleSelectButtonClicked` `SaveSlotPanel.OnDisable` `SaveSlotPanel.HandleConfirmDeleteButtonClicked` `GeneratedDialogPanel.Select`

验证　`SaveSlotUiContractTests.SaveSlotPanelPrefab_HasThreeEntriesAndCompleteBindings` `SaveSlotUiContractTests.SaveSlotPanel_RebindingReplacesPreviousSelectionHandler` `PowerLevelingTests.Power_ContinuousSelectionsKeepGamePausedUntilQueueIsEmpty` `ContentToolsTests.DialogRequiresExitAndUniqueKeys`

关联　`panel-binding` `level-queue` `slot-recovery` `start-flow`

## enemy-health 敌人掉血了，头顶血条没动或方向不对

检索词　敌人血条 头顶血量 进度条 血条朝向 Slider Billboard 扣血不刷新 血条样式

`a61d387` 与 `8538160` 之间血条脚本换过目录。旁支 `747f6b7` 加过颜色、尺寸和 ConfigureAppearance，但当前基线的 EnemyHealthBar 没有该方法。先核对实际挂载脚本和 Slider，避免按旁支字段排错。

- **值没有变化**　把同一实例的 CurrentHealth、MaxHealth 和 Slider.value 对齐。Awake 与 OnEnable 都解析引用并刷新，Awake 还将 Slider 设为 0 到 1 的非整数区间。找不到显式 EnemyBase 时先找父与子级 EnemyBase，仍无结果再找 IDamageable。层级上多个对象实现接口时，应核实最终绑定对象。缺 Slider 或伤害接口时刷新直接返回。
- **值已变，画面没动**　每帧 Update 用当前生命除以上限，非正上限取 0，结果截到 0 至 1。SetValueWithoutNotify 不触发监听。检查 Fill Rect、遮挡与实际可见的实例。朝向另由 LateUpdate 在开启 billboardToMainCamera 时跟随缓存的主相机旋转，切相机后查缓存指向。
- **只在下一只怪出错**　按复用前受伤 → 回池 → 再租 → 首次 Update 观察。OnEnable 可能早于本次回满血，比较刷新前后两帧，再判断是否持续错误。头顶血条、玩家 HUD 击杀数和经验由不同路径更新。

入口　`EnemyHealthBar.Awake` `EnemyHealthBar.OnEnable` `EnemyHealthBar.ResolveReferences` `EnemyHealthBar.ConfigureSlider` `EnemyHealthBar.RefreshHealthBar` `EnemyHealthBar.LateUpdate` `EnemyHealthBar.GetMainCamera` `EnemyBase.OnPoolRent`

验证　`DamageAttributionTests.EnemyBase_RecordsOnlyEffectiveDamageAndClearsInstigatorOnPoolRent` 涵盖伤害来源与复用边界。该用例不检查血条画面。用 [状态读取](../../gogoghost-game-state/SKILL.md) 和 [独立试玩](../../gogoghost-ai-playtest/SKILL.md) 对照同一实例的数值与截图，另查 Slider 绑定和相机切换。

关联　`kill-credit` `pool-cycle` `panel-binding`

## ui-layout 宽屏留白、布局偏移和按钮中心被挡

检索词　分辨率 锚点 适配 超宽屏 黑边 拉伸 背景留白 点击失败 点不到 按钮没反应 置顶 层级 排序 按钮中心 clickable RaycastAll CanvasScaler

`4a5867d` 引入当前 Canvas 配置的早期实现。`f3af2fd` 增加面板检查、可点击状态和输入工具。借鉴修仙 demo 的分辨率适配与绘制顺序排查方法，固定数据和窗口状态，只改变画面比例，找第一个产生差异的层级。

1. **根画布**　UIManager.ConfigureCanvasRoot 将根设为 ScreenSpaceOverlay、ScaleWithScreenSize、参考 1920 × 1080、宽高匹配值 0.5，确保 GraphicRaycaster 存在。参考尺寸不等于当前帧的像素大小。先对照实际 Canvas、缩放模式和父矩形。不要为单个背景直接改全局缩放。
2. **矩形与内容**　从根往下比较父子锚点、偏移、pivot、布局组件和最终宽高。PanelTools.Layout 返回的 size 是 sizeDelta。水平拉伸下，矩形宽度等于父宽乘横向锚点差再加 sizeDelta.x。父宽 1200、锚点 0 和 1、sizeDelta.x 为 0 时宽度为 1200。节点已铺满仍有边，查图片比例、透明边和保留纵横比。例如完整等比显示 16:9 图片到 4:3 容器会有上下余量。
3. **绘制与输入**　先找两节点最近的共同父级，在同一 Canvas 内比较其下的兄弟顺序，再查嵌套 Canvas、排序覆盖、Mask 和 CanvasGroup。图片透明仍可能接收射线。GoGoGhostCommands.CanClick 检查 EventSystem、画布、激活与可交互状态。按钮自身存在 CanvasRenderer 且继承透明度不高于 0.01 时也会被拒绝。
4. **实际命中**　按钮中心需在屏幕内，RaycastAll 首项向上找到的点击处理对象必须等于该按钮。点击子级文字可能仍由父按钮处理。中心被遮、边缘可点时工具会报不可点。快照的 buttons 按名字排序最多列 64 个，先对照 buttonCount，别从截断列表推断对象缺失。

入口　`UIManager.ResolveCanvasRoot` `UIManager.ConfigureCanvasRoot` `PanelTools.Layout` `PanelTools.Inspect` `GoGoGhostGameState.Describe` `GoGoGhostCommands.CanClick`

验证　`ContentToolsTests.InspectPausePanelReadsProjectRegistrationWithoutOpeningScene` 只检查静态预制体和场景未变。用 [UI 排错](../../gogoghost-ui-debug/SKILL.md) 记录同一路径在基准、较宽与较窄画面下的对照，再用 [输入](../../gogoghost-input/SKILL.md) 实际点击并核对业务状态。遮挡和关闭帧穿透要分开验证。

关联　`panel-binding` `modal-input` `rebind-list`

## font-glyph 生成时正常，换成动态文案后出现方框

检索词　动态文案 方框 生僻字 补字 图集 回退字体 心形 字形 缺字符 TMP_FontAsset missingGlyphs fallback SetContent

`2a1c417` 是心形字形的历史改动。`f3af2fd` 接入生成面板用的缺字检测。先取运行时具体文本和字体资产，核实问题字的字符值与对应节点。相同外观的符号或变体可能不是同一组字符。历史上修改过一个 fallback 不代表当前标签使用它。

| 看到的现象 | 查验依据 |
| --- | --- |
| 面板静态检查未报缺字 | Inspect 读取预制体当前文本。Missing 跳过换行、回车和制表符，查回退字体且不尝试动态补字。检查时为空的标签无法说明运行时的文本是否齐全 |
| 生成计划报告缺字 | Execute 汇总初始字符，核实源 TTF 能否提供所缺字符。该流程按 C# char 处理，缺失集合里的代理项会被拒绝，遇到表情等字符先看实际报错 |
| 生成后部分文字正常 | Supplement 只烘焙缺字，放在 Assets/Fonts/DialogGlyphs 下，烘焙后改静态并将原字库设为回退。字体依赖和缺字集合参与派生路径计算。核对生成的面板是否实际绑定了对应字体 |
| 切换选项或数值后才异常 | GeneratedDialogPanel.SetContent 与 SetColumn、PowerUpgradePanel.Show 会再次赋值。分别验证首次、复用、最长文案、数字与符号。若字形存在而整段不见，转查透明度、溢出、遮罩和尺寸 |

入口　`PanelTools.Execute` `PanelTools.Missing` `PanelTools.Supplement` `PanelTools.Inspect` `GeneratedDialogPanel.SetContent` `GeneratedDialogPanel.SetColumn` `PowerUpgradePanel.Show`

验证　`ContentToolsTests.GeneratedPanelRegistrationExtendsClientRegistry` `ContentToolsTests.GeneratedTemplateBindsButtonsAndLabelsInPreview` `ContentToolsTests.DialogPlanIsReadOnlyAndApplyBindsExactRequest` 只覆盖模板绑定与计划约束。用 [面板创建](../../gogoghost-ui-create/SKILL.md) 核对原始字符集合，按 [UI 排错](../../gogoghost-ui-debug/SKILL.md) 验证动态内容和实际截图。字体资产交由 Unity 管理。

关联　`panel-binding` `rebind-list` `ui-layout` `asset-chain`
