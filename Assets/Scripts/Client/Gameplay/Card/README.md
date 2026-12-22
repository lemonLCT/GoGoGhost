# 武器卡牌脚本

## 运行时

- `WeaponCard.cs` 定义卡牌稳定 ID、类型与武器效果的基类。
- `WeaponCardInventory.cs` 管理未装备卡牌并按存档恢复。
- `WeaponCardShotContext.cs` 记录本次开火的子弹 Prefab、基础方向和各弹丸的散射方向。
- `WeaponCardSlots.cs` 武器卡槽组件，管理卡牌装备及效果，并按槽位索引采集和恢复稳定卡牌 ID。

## 卡牌效果

- `Cards/BurningCard.cs` 燃烧效果卡。
- `Cards/FreezingCard.cs` 冰冻效果卡。
- `Cards/PowerCard.cs` 伤害增强卡。
- `Cards/SplitCard.cs` 分裂射击卡。
- `Cards/UrgencyCard.cs` 攻速增强卡。

## 关联入口

- [WeaponCardPickup.cs](../Pickup/WeaponCardPickup.cs) 处理地面卡牌拾取。
- [WeaponCardDatabase.cs](../../Data/Config/Cards/WeaponCardDatabase.cs) 按稳定 ID 查询卡牌资产。
- [WeaponCardType.cs](../../../Shared/Common/WeaponCardType.cs) 定义卡牌类型。
- [WeaponSaveData.cs](../../Data/Local/Save/Weapon/WeaponSaveData.cs) 记录已装备卡槽和未装备卡牌的 ID。
