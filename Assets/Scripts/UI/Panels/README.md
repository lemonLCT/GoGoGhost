# Panels 目录导航

本文档用于定位 `Assets/Scripts/UI/Panels/` 下每个面板脚本的职责。业务数据仍由玩家、背包、武器、Power 和全局管理模块持有，面板只负责显示与输入转发。

## 基础设施

- `BasePanel.cs`：受 `UIManager` 管理的面板基类，保存面板名称，并提供默认的打开、关闭和销毁行为。

## Generated

- `Generated/GeneratedDialogPanel.cs` 显示生成的标题、正文、选项和可选双栏。按钮监听随视图启用和禁用，业务控制器通过 `Selected` 接收选项键，按需调用 `SetContent` 与 `SetColumn`。

## PlayerPanel

- `PlayerPanel/Panel.cs`：`Scene_Demo` 与 `TestScene` 使用的玩家战斗 HUD，显示生命、击杀数、武器图标、武器标识、弹药文本和弹药格。
- `PlayerPanel/PlayerPresenter.cs`：把玩家生命和当前武器状态转换为 ViewModel，转发本局击杀数变更，绑定或重新打开时同步当前值。
- `PlayerPanel/PlayerHealthHudController.cs`：可独立使用的玩家生命 HUD 控制器，根据生命变化刷新 Slider 和文本。
- `PlayerPanel/EnemyHealthBar.cs`：敌人血条视图，根据敌人生命状态更新填充与显示。
- `PlayerPanel/PlayerPanel.cs`：旧版玩家 HUD 面板入口，保留给尚未迁移的 Prefab 或场景。
- `PlayerPanel/ExpPanel/PowerProgressHud.cs`：独立经验面板控制器，订阅 `Power` 的等级与经验事件并刷新等级文本和归一化经验条。

## Pause

- `Pause/PauseMenuController.cs`：监听 Esc 和 `GameManager` 状态，在游玩与暂停之间切换，并请求 `UIManager` 打开或关闭暂停面板。
- `Pause/PausePanel.cs`：暂停面板视图，将继续游戏按钮点击转交给 `GameManager.Resume()`。

## Inventory

- `Inventory/InventoryMenuController.cs`：监听 Tab、Esc 和游戏状态，切换背包状态并打开或关闭背包面板。
- `Inventory/InventoryPanel.cs`：创建槽位视图、刷新背包列表和物品详情，并提交关闭或使用物品请求。
- `Assets/Scripts/Inventory/InventorySlotView.cs`：单个槽位的显示与指针交互组件，由 `InventoryPanel` 创建和刷新。

## PowerUpgrade

- `PowerUpgrade/PowerUpgradeMenuController.cs`：监听 `GameManager` 的状态变化，在进入或离开 `ChoosingUpgrade` 时请求 `UIManager` 打开或关闭三选一面板。
- `PowerUpgrade/PowerUpgradePanel.cs`：继承 `BasePanel` 的三选一视图，订阅 `Power` 候选项事件、刷新按钮，并以隐藏方式关闭以供连续升级复用。
- `Assets/Resources/Prefabs/Panel/PowerUpgrade/PowerUpgradePanel.prefab`：由 `UIManager` 动态加载的全屏升级选择 Prefab，包含遮罩和三个选项绑定。

## GameOverPanel

- `GameOverPanel/GameResultUIController.cs`：监听游戏结束事件，根据结果打开胜利或失败面板。
- `GameOverPanel/GameResultPanel.cs`：结算面板视图，处理重新开始和返回主菜单按钮。
- `GameOverPanel/杀死.cs`：空占位 MonoBehaviour，当前没有运行时职责；删除前需先确认场景与 Prefab 引用。

## 局内升级 UI 的边界

- 经验显示位于 `PlayerPanel/ExpPanel/PowerProgressHud.cs`，但作为独立的 `ExperiencePanel` 使用，不由 `Panel.cs` 管理。
- 三选一面板属于模态 UI，通过 `UIConst.PowerUpgradePanel` 和 `UIManager` 路由管理；`Power` 只维护经验、候选项和强化结果。
