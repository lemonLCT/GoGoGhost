# Scripts 目录导航

以下路径相对于 `Assets/Scripts/`。资源位置见 [Assets 导航](../README.md)。

| 程序集定义 | 目录与依赖 |
| --- | --- |
| [GoGoGhost.Client](GoGoGhost.Client.asmdef) | 覆盖 Bootstrap、Client 和 Playtest。引用 Shared、Framework、UnityEngine.UI、Unity.TextMeshPro 和 Unity.InputSystem。Playtest 中的输入和战斗观测接口仅在 `UNITY_EDITOR` 下编译。 |
| [GoGoGhost.Shared](Shared/GoGoGhost.Shared.asmdef) | Shared 下的纯 C# 枚举，不依赖 Unity 或客户端。 |
| [GoGoGhost.Framework](Framework/GoGoGhost.Framework.asmdef) | Framework 下的基础组件，引用 UnityEngine.UI，不引用客户端。 |

| 要查的功能 | 从这里开始 |
| --- | --- |
| 启动、进菜单、选档进局 | [Bootstrap/](Bootstrap/) → [主菜单](Client/UI/MainMenu/MainMenuController.cs) → [场景切换](Client/Flow/SceneFlow.cs) → [单局流程](Client/Flow/Run/RunManager.cs) |
| 存档读写与恢复 | [存档服务](Client/Modules/Save/SaveManager.cs)、[文件存储](Framework/Storage/LocalSaveStore.cs)、[存档结构](Client/Data/Local/Save/) |
| 注册物品、卡牌和按 ID 查询 | [配置定义](Client/Data/Config/) → [运行时索引](Client/Data/Runtime/) → [数据管理器](Client/Data/Config/DataManager.cs) |
| 敌人、波次、武器、投射物、拾取、经验 | [玩法脚本](Client/Gameplay/README.md) 和 [武器卡牌](Client/Gameplay/Card/README.md) |
| 面板注册、加载、缓存与界面交互 | [UI 框架](Framework/UI/README.md) 和 [客户端 UI](Client/UI/README.md) |
| 内容检查、独立试玩、回归测试 | [编辑器](../Editor/README.md)、[EditMode](../Editor/Tests/README.md)、[PlayMode](../Tests/README.md) |

[EditMode 测试](../Editor/Tests/README.md) 中的 `RuntimeTestTypes.cs` 负责跨程序集定位类型，`RuntimeAssemblyTests.cs` 校验三层的依赖方向。

## Bootstrap 启动

- [BootstrapPlayToolbar.cs](../Editor/Playtest/BootstrapPlayToolbar.cs) 为本项目的 Unity 编辑器提供从 Bootstrap 启动游戏的工具栏按钮。
- `Bootstrap/Bootstrap.cs` 校验场景、管理器与静态数据，预加载选档和设置面板，异步进入 `MainMenuScene`。
- `Bootstrap/GameRoot.cs` 依次初始化游戏状态、静态数据、背包、存档、设置和 UI 管理器，启动检查通过后公开常驻实例。绑定场景音频、输入、相机、拾取和升级组件，销毁时解除订阅。

## Client/UI 主菜单

- [MainMenuController.cs](Client/UI/MainMenu/MainMenuController.cs) 负责显示版本号、打开选档和设置面板、选档后淡出进局。
- [MainMenuButtonFocus.cs](Client/UI/MainMenu/MainMenuButtonFocus.cs) 让共用箭头跟随指针悬停或导航选中的按钮。

## Client/Flow 流程

- `Client/Flow/GameManager.cs` 游戏整体状态管理，维护游玩、暂停、背包、升级选择与结算状态。
- `Client/Flow/SceneNames.cs` 维护启动、主菜单和战斗场景名，供启动检查和场景加载使用。
- [Client/Flow/SceneFlow.cs](Client/Flow/SceneFlow.cs) 统一调用 Unity 场景加载接口。启动和选档异步切换，结算重开、暂停或结算返回菜单同步切换。
- [Client/Flow/Run/RunManager.cs](Client/Flow/Run/RunManager.cs) 协调新局与续局、保存时机、升级延后推进和结算时清除活动局。
- [Client/Flow/Run/RunCheckpointService.cs](Client/Flow/Run/RunCheckpointService.cs) 重置新局、采集单局快照，按背包、强化、玩家、武器顺序恢复数据。读写槽位仍由 `SaveManager` 负责。

## Client/Modules 功能模块

- `Client/Modules/Inventory/InventoryManager.cs` 运行时背包管理组件，维护容量和槽位，捕获默认背包，并提供带容错的存档采集、恢复与新局重置。
- `Client/Modules/Inventory/InventorySlot.cs` 背包槽位数据，保存静态物品引用、数量和实例 ID。
- `Client/Modules/Inventory/Slot.cs` 通用槽位数据结构，当前作为轻量 slot 模型保留。
- `Client/Modules/Save/SaveManager.cs` 管理本地设置、三槽存档和备份。玩家选档后由 `RunManager` 读取单局检查点。
- `Client/Modules/Settings/SettingsManager.cs` 维护当前全局设置，应用设置后写盘并广播设置变化事件。

## Client/Data/Config 配置定义与查询

- `Client/Data/Config/DataManager.cs` 在 `InitForStartup()` 中要求两个数据库绑定且索引完整，按 ID 向玩法提供配置。单独调用 `Init()` 可只初始化物品库。
- [Client/Data/Runtime/IWeaponCatalog.cs](Client/Data/Runtime/IWeaponCatalog.cs) 为武器恢复提供只读物品与卡牌查询，卡槽和未装备卡牌只依赖 `IWeaponCardLookup`。
- [Client/Data/Runtime/ItemIndex.cs](Client/Data/Runtime/ItemIndex.cs) 由物品列表生成只读 ID 索引，保留首条注册并报告空 ID、重复 ID。
- [Client/Data/Runtime/WeaponCardIndex.cs](Client/Data/Runtime/WeaponCardIndex.cs) 由卡牌列表生成只读 ID 索引，跳过空条目与空 ID，重复时保留首条并报错。
- `Client/Data/Config/Cards/WeaponCardDatabase.cs` 武器卡牌配置资产，维护 `allCards` 引用列表，加载或调用 `Init()` 时重建索引。
- `Client/Data/Config/Effects/DamageTargetItemEffect.cs` 目标伤害效果，对目标 `IDamageable` 造成伤害。
- `Client/Data/Config/Effects/HealItemEffect.cs` 治疗效果，按数值恢复玩家生命。
- `Client/Data/Config/Effects/ItemEffect.cs` 物品效果 ScriptableObject 基类，供药品和道具效果继承。
- `Client/Data/Config/Effects/ItemUseContext.cs` 物品使用上下文，携带使用者、目标与背包引用。
- `Client/Data/Config/Effects/PlayerStatItemEffect.cs` 玩家属性效果，支持生命上限、防御、抗性、伤害、攻速、移速等加成类型。
- `Client/Data/Config/Items/ItemDatabase.cs` 物品配置资产，维护 `allItems` 引用列表，加载或调用 `Init()` 时重建索引。
- `Client/Data/Config/Items/ItemsBase.cs` 物品静态数据基类，提供 `itemID`、名称、类型、图标、描述、堆叠和使用配置。
- `Client/Data/Config/Items/ItemDetails/PackageTableStorage.cs` 物品数据表资产，集中保存 `ItemsBase` 静态数据引用列表。
- `Client/Data/Config/Items/ItemDetails/SkillInfo.cs` 技能静态数据资产，记录技能类型、伤害、冷却、持续时间、范围、消耗和最大等级。
- `Client/Data/Config/Items/ItemDetails/UsableItemInfo.cs` 可使用物品静态数据，组合多个 `ItemEffect` 并控制使用后是否消耗。
- `Client/Data/Config/Items/ItemDetails/WeaponInfo.cs` 武器静态数据资产，记录武器 ID、数值、卡槽、HUD Prefab 和存档恢复使用的运行时 Prefab。

配置资产放在 [Resources/GameData/](../Resources/GameData/)。`Bullets/` 和 `Enemies/` 是配置预留目录。

## Client/Data/Local/Save 本地存档结构

- `Client/Data/Local/Save/RunSaveData.cs` 当前局检查点数据，聚合下一波、背包、玩家、强化、武器弹药和卡牌快照。
- `Client/Data/Local/Save/SaveData.cs` 单个槽位的版本、槽位编号、创建更新时间和活动局数据。
- `Client/Data/Local/Save/SaveSlotSummary.cs` 主菜单使用的槽位状态与摘要数据。
- `Client/Data/Local/Save/SettingsSaveData.cs` 全局设置存档 DTO，保存音乐音量、鼠标灵敏度和反转 Y。
- `Client/Data/Local/Save/Inventory/InventorySave.cs` 背包存档 DTO，包含容量、槽位索引、静态物品 ID、数量和实例 ID。
- `Client/Data/Local/Save/Player/PlayerSaveData.cs` 玩家存档 DTO，保存检查点生命值和本局击杀数，旧存档缺失时从 0 计算。
- `Client/Data/Local/Save/Player/PowerSaveData.cs` 强化存档 DTO，保存等级、经验以及稳定强化 ID 和层数。
- `Client/Data/Local/Save/Weapon/WeaponSaveData.cs` 武器存档 DTO，保存武器 ID、弹药、已装备卡槽索引和未装备卡牌 ID。

## Framework 音频、对象池与文件存储

- `Framework/Audio/IMusicSettings.cs` 定义背景音乐音量和变更通知，由 `SettingsManager` 实现。
- `Framework/Audio/AudioManager.cs` 在战斗场景中播放背景音乐，播放前由 `GameRoot.InitSceneAudio` 注入音量设置。

- `Framework/Pool/IPoolable.cs` 对象池对象生命周期接口。
- `Framework/Pool/ObjectPoolManager.cs` 按战斗场景的配置预热和管理对象池。
- `Framework/Pool/PoolConfig.cs` 对象池配置数据。
- `Framework/Pool/PooledObject.cs` 池化对象辅助组件。

- `Framework/Storage/ISaveStore.cs` 定义主档、备份和删除操作，`SaveManager.InitWithStore` 接受存储实现。
- `Framework/Storage/LocalSaveStore.cs` 负责本地 JSON 主文件、临时文件、备份的读写和删除。

面板加载器与基类见 [Framework/UI/](Framework/UI/README.md)。`Client/UI/Registry/PanelRegistry.cs` 汇总内置与生成的资源路径，面板键见 [客户端 UI](Client/UI/README.md)。

## Shared/Common 通用枚举

- `Shared/Common/EnemyStatusType.cs` 敌人状态效果类型枚举。
- `Shared/Common/FireMode.cs` 武器开火模式枚举。
- `Shared/Common/ItemType.cs` 物品类型枚举。
- `Shared/Common/PowerDamageType.cs` 物理、魔法和真实伤害类型枚举，供玩家受伤减伤逻辑区分伤害类别。
- `Shared/Common/PowerUpgradeEffectType.cs` 最大生命、伤害、护甲、魔抗、攻速、移速和主动技能等强化效果类型枚举。
- `Shared/Common/WeaponCardType.cs` 武器卡牌类型枚举。

## Playtest 独立试玩接口

- `Playtest/CombatTelemetry.cs` 为编辑器试玩暴露可解除的瞄准、发射、运动、碰撞、伤害和死亡观测点。
- `Playtest/GoGoGhostInput.cs` 在编辑器受管试玩中提供按帧的旧输入读数和独立存档目录，正常游玩沿用 Unity 输入。
