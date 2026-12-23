# 客户端 UI 脚本

路径相对于 `Assets/Scripts/Client/UI/`。各界面负责显示和输入转发，数据由对应的玩法或业务模块持有。面板加载和基类见 [UI 框架](../../Framework/UI/README.md)。

## 面板注册

- `Registry/UIConst.cs` 声明八个内置面板键。
- `Registry/PanelRegistry.cs` 汇总内置与生成的相对路径，`GameRoot.InitManagers` 将路径表传给 `UIManager`。
- `Registry/GeneratedPanelRegistry.cs` 由 [PanelTools.cs](../../../Editor/Content/PanelTools.cs) 首次生成面板时写入，扩展 `UIConst` 和 `PanelRegistry` 两个静态分部类。三个文件需同属 `GoGoGhost.Client`。

## 主菜单与选档

- `MainMenu/MainMenuController.cs` 显示应用版本，打开选档和设置面板，防止重复选档并控制淡出。启动、选档、暂停和结算统一通过 [SceneFlow](../Flow/SceneFlow.cs) 切换场景。单开菜单且没有常驻实例时先回到 `Bootstrap`。
- `MainMenu/MainMenuButtonFocus.cs` 让共用箭头跟随鼠标悬停或导航选中的按钮。

- `SaveSlot/SaveSlotEntry.cs` 单个存档槽位视图，显示状态、更新时间、下一波和玩家等级。
- `SaveSlot/SaveSlotPanel.cs` 刷新三槽摘要，处理删除确认和关闭。菜单每次打开面板后调用 `BindSlotSelected` 传入选档回调，面板禁用时清理。

## 设置与暂停

- `Settings/SettingsPanel.cs` 全局设置面板，展示当前值，并在应用按钮点击后统一保存和广播设置。

- `Pause/PauseMenuController.cs` 监听 Esc 和游戏状态，在游玩与暂停之间切换并打开或关闭暂停面板。
- `Pause/PausePanel.cs` 处理继续、打开设置和返回主菜单。返回时先关面板，保留最近的波初检查点。

## 战斗 HUD

- `HUD/EnemyHealthBar.cs` 敌人头顶血条视图，根据敌人生命状态刷新显示。
- `HUD/Panel.cs` `Scene_Demo` 与 `TestScene` 的战斗 HUD，显示玩家生命、击杀、武器与弹药。
- `HUD/PlayerHealthHudController.cs` 独立玩家血条控制器，根据玩家生命事件刷新血条和数值文本。
- `HUD/PlayerPanel.cs` 旧版玩家 HUD 入口，供已有 Prefab 或场景引用。
- `HUD/PlayerPresenter.cs` 汇总玩家生命、击杀计数和武器状态，通过 ViewModel 事件驱动 `Panel` 刷新。
- `HUD/ExpPanel/PowerProgressHud.cs` 独立经验 HUD，订阅 `Power` 的等级与经验事件，刷新 `Lv.N` 和归一化经验条。

## 升级

- `Upgrade/PowerUpgradeMenuController.cs` 监听 `ChoosingUpgrade` 状态，并请求 `UIManager` 打开或关闭三选一面板。
- `Upgrade/PowerUpgradePanel.cs` 可缓存的 `BasePanel` 三选一视图，订阅候选项、刷新三个按钮并把选择提交给 `Power`。

经验条属于独立的 `ExperiencePanel`，由 `PowerProgressHud` 监听等级和经验变化。三选一面板仍通过 `UIConst.PowerUpgradePanel` 加载 [PowerUpgradePanel.prefab](../../../Resources/Prefabs/Panel/PowerUpgrade/PowerUpgradePanel.prefab)。

## 背包

- `Inventory/InventoryMenuController.cs` 监听 Tab、Esc 和游戏状态，控制背包状态及背包面板的打开和关闭。
- `Inventory/InventoryPanel.cs` 创建背包槽位视图、响应选择与物品变化、显示详情并提交使用物品请求。
- `Inventory/InventorySlotView.cs` 单个背包槽位视图，刷新图标、数量、选中状态和鼠标交互动画，并把点击的槽位索引回传给背包面板。

## 结算

- `Settlement/GameResultPanel.cs` 胜负面板在关闭后调用 `SceneFlow.RestartGame` 或 `SceneFlow.ReturnToMainMenu`。结算清档由 `RunManager` 负责。
- `Settlement/GameResultUIController.cs` 监听全局结算事件，并根据胜利或失败打开对应结果面板。

## 通用对话框

- `Common/Generated/GeneratedDialogPanel.cs` 显示标题、正文、选项和可选双栏，通过 `Selected` 回传选项键，可调用 `SetContent` 与 `SetColumn` 刷新。

生成工具见 [UI 生成 Skill](../../../../.codex/skills/gogoghost-ui-create/SKILL.md)。`Windows/` 为预留目录。
