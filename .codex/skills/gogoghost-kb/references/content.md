# 配置生产、资源引用与交付

## data-change 新物品能查到，为什么背包或读档还用不了

检索词　新增武器 加一把新枪 新武器 新增物品 配置派生 批量修改 物品库 卡牌库 找不到ID 数据库注册 运行时索引 物品索引 卡牌索引 索引重建 空条目 空ID 重复ID ItemIndex WeaponCardIndex allItems allCards plan apply digest ScriptableObject

`748e2f2` 整理物品效果，`0fc8802` 将数据接入武器，`139f238` 用 ID 跨局恢复，`f3af2fd` 增加 Editor 配置工具。把生产与消费拆成两条可独立验证的路径。

| 关口 | 验收问题 |
| --- | --- |
| 数据源 | 在 [游戏配置](../../gogoghost-game-data/SKILL.md) 按类型和稳定 ID 查，目标是原资产还是克隆？是否与已有 ID 冲突？展示名相同不足以确认身份 |
| 预览 | plan 中逐项对照模板、前后值、新路径、注册库和关联 Prefab。不要在同一批又修改又克隆同一个源。仅咨询时停在查询或预览 |
| 写入 | 只在已授权范围用同一 PID、原请求和 digest 执行 apply。ContentTools.Preview 摘要包含工具名、工程、进程、请求、计划和基线。进程、配置或依赖变了就重新预览。丢失回执先回读，避免重复创建 |
| 产物 | 新配置入对应 Generated 目录并注册。派生武器还需独立运行时 Prefab 与新配置互相对应，原模板应保持原样。用 Editor 回读实际序列化结果及依赖 |
| 运行 | 启动调用 DataManager.InitForStartup，两个数据库均须已绑定且非空。验证查 ID、获取途径、装备或使用、真实效果、过波后再读档。旧存档引用的 ID 若失效，检查逐条跳过或保留旧武器的分支 |

配置资产中的 allItems 和 allCards 保存注册顺序。ItemDatabase 和 WeaponCardDatabase 在加载或调用 Init 时，根据原列表生成新的 ItemIndex 和 WeaponCardIndex。索引只保存 ID 到资产的映射，不保存背包数量、武器弹药或卡槽。重新注册后用 DataManager 查询，编辑器工具同样要重建索引再回读。

两个索引都跳过空引用，遇到重复 ID 会报错并保留第一条。物品空 ID 会报错，卡牌空 ID 会跳过。两者都要求索引数等于非空源表的条目总数。单独调用 DataManager.Init 可以不提供卡牌库，正式启动必须走完整校验。

迁移经验来自成熟项目配表、派生物与真实消费者的联查。这里采用 Unity 资产、数据库和运行时对象，不引入另一项目的导表命令。定位数值“改了没用”时要追到实际读取方法。

入口　`GameDataTools.Execute` `DataBatch.Process` `ContentTools.Preview` `DataBatch.Apply` `DataBatch.CopyWeapon` `DataManager.InitForStartup` `DataManager.Init` `ItemDatabase.Init` `ItemIndex.GetItemOrDefault` `WeaponCardDatabase.Init` `WeaponCardIndex.GetCardOrDefault` `DataManager.TryGetItem` `DataManager.TryGetWeaponCard`

验证　`ContentToolsTests.DataQueryAndPlanDoNotModifyRegisteredCard` `ContentToolsTests.DataRejectsUnlistedFieldsInvalidNumbersAndDuplicateIds` `WeaponCardSaveTests.SaveAssets_HaveRuntimePrefabDatabaseAndPlayerBindings` `WeaponCardSaveTests.DataManager_RebuildUsesNewEntriesWithoutChangingIds` `WeaponCardSaveTests.ItemDatabase_InvalidEntriesKeepFirstAndBlockStartup` `WeaponCardSaveTests.WeaponCardDatabase_InvalidEntriesKeepFirstAndBlockStartup` `WeaponCardSaveTests.DataManager_StandaloneLookupAllowsMissingCardsButStartupRequiresBothDatabases`

关联　`weapon-config` `inventory` `weapon-restore` `asset-chain`

## asset-chain 资源移动、合入或派生后，怎样找到断掉的引用

检索词　资源丢失 GUID 导入 重命名 冲突 反向依赖 Missing Script Prefab Resources 场景丢引用

`5017d90` 的 UI 图与配套 meta 同时改名，`2a1c417` 修改 TMP fallback，`a4ea956` 让面板进入场景。先查变更实际触及的资源，再沿引用方向查到场景、界面或武器实例。文件挪动、字段丢失、运行时字符串加载失败可能有相同表象。

1. 对照变更前、拟变更、Editor 回读后的路径、GUID、子资源、Inspector 字段和场景覆盖。只能由 Unity 维护 .meta 与序列化资源。合入时若两个改动各自保留了不同绑定，恢复后两条业务路径都要走。
2. [资源检查](../../gogoghost-resource-check/SKILL.md) 用明确根路径和反向依赖。区分缺脚本、嵌套 Prefab 缺失、字段断链和原本可空字段。按节点、组件、字段逐项对照。扫描失败、哈希失败仍有证据缺口。
3. [UI 排错](../../gogoghost-ui-debug/SKILL.md) 补查 Resources 路径、动态换图、字库、点击。静态 GUID 引用正常不代表字符串键能加载。回归同一屏幕尺寸、相同入口和重开状态。
4. 找重复资源要分源文件字节、切片、导入设置与使用者。相同哈希只能证明源内容相同。纹理尺寸、可读性和压缩提示需在目标设备核对，不能用文件大小代替显存。

入口　`ResourceAudit.Execute` `ResourceAudit.IncludeDependents` `ResourceAudit.BrokenReferences` `PanelTools.Inspect` `UIManager.OpenPanel`

验证　`ContentToolsTests.ScanDependentsIncludesFlyingDemonAndKeepsInputCount` `ContentToolsTests.ScanDeduplicatesPathsAndPreservesOpenScenes` `ContentToolsTests.ScanClassifiesHierarchyIssuesAndSummarizesEachMissingField`

关联　`panel-binding` `data-change` `start-flow`
