using UnityEngine;

public enum WeaponKind
{
    Gun = 0,
    Rifle = Gun,
    Staff = 1,
    Charge = 2,
    Cannon = 3,
    Melee = 4,
    Summon = 5
}

public enum WeaponProjectileKind
{
    None,
    Bullet,
    Rocket,
    Magic
}

[CreateAssetMenu(fileName = "WeaponInfo", menuName = "GameData/WeaponInfo")]
public class WeaponInfo : ItemsBase
{
    [Header("种类")]
    [SerializeField] private WeaponKind weaponKind = WeaponKind.Gun;                // 武器大类，决定应该挂载的通用武器脚本。
    [SerializeField] private WeaponProjectileKind projectileKind = WeaponProjectileKind.Bullet; // 投射物类型，用于区分普通子弹、火箭弹和魔法弹。
    [SerializeField] private GameObject hudPrefab;                                  // 当前武器显示在 HUD 中的预制体。
    [SerializeField] private GameObject runtimePrefab;                              // 从存档恢复时实例化的完整武器预制体。

    [Header("攻击")]
    [SerializeField, Min(0f)] private float damage;                                 // 单次命中基础伤害。
    [SerializeField] private FireMode fireMode;                                     // 鼠标按下后的开火模式。
    [SerializeField, Min(0f)] private float shotsPerSecond;                         // 每秒可触发攻击次数。
    [SerializeField, Min(1)] private int projectileCount;                           // 单次攻击发射或检测的数量。
    [SerializeField] private float projectileSpeed;                                 // 投射物速度，负数表示沿用脚本默认值。
    [SerializeField] private float attackRange;                                     // 攻击或瞄准范围，负数表示沿用脚本默认值。
    [SerializeField, Min(1)] private int piercingCount;                             // 可命中的目标数量。
    [SerializeField] private bool hasInfinitePiercing;                              // 是否不限制穿透目标数量。

    [Header("手感")]
    [SerializeField, Min(0f)] private float knockback = 0f;                          // 击退强度，当前仅作为静态配置保留。
    [SerializeField] private float recoilImpulse = -1f;                             // 后坐力冲量，负数表示沿用脚本默认值。

    [Header("弹药/充能")]
    [SerializeField] private bool hasInfiniteAmmo;                                  // 是否不消耗弹药或充能。
    [SerializeField, Min(0)] private int ammoCapacity = 30;                         // 弹夹容量或可用充能上限。
    [SerializeField, Min(0)] private int ammoCost = 1;                              // 每次攻击消耗的弹药或充能。
    [SerializeField] private float reloadDuration = -1f;                            // 换弹或充能时间，负数表示沿用脚本默认值。
    [SerializeField] private bool canShootWhileReloading;                           // 弹药类型

    [Header("技能槽")]
    [SerializeField, Min(0)] private int cardSlotCount = 1;                         // 当前武器可装备的技能槽数量。

    [Header("范围效果")]
    [SerializeField, Min(0f)] private float explosionRadius = 0f;                   // 火箭弹等范围伤害半径。

    [Header("召唤")]
    // [SerializeField, Min(0f)] private float servantSlotCost = 1f;                   // 单次召唤占用的仆从数量。
    // [SerializeField] private bool usesAllServantSlots;                              // 是否一次占用全部剩余仆从槽。
    // [SerializeField, Min(0f)] private float manaCost = 0f;                          // 单次召唤蓝耗。
    // [SerializeField, Min(0f)] private float servantSizeMultiplier = 1f;             // 召唤物体型倍率。
    // [SerializeField, Min(0f)] private float servantAttributeMultiplier = 1f;         // 召唤物全属性倍率。
    // [SerializeField] private bool servantAttributeMultiplierUsesOccupiedSlots;       // 是否按占用仆从数放大全属性倍率。

    public string WeaponName => ItemName;
    public WeaponKind WeaponKind => weaponKind;
    public WeaponProjectileKind ProjectileKind => projectileKind;
    public Sprite Icon => ItemIcon;
    public GameObject HudPrefab => hudPrefab;
    public GameObject RuntimePrefab => runtimePrefab;
    public float Damage => damage;
    public FireMode FireMode => fireMode;
    public float ShotsPerSecond => shotsPerSecond;
    public int ProjectileCount => projectileCount;
    public bool HasConfiguredProjectileSpeed => projectileSpeed >= 0f;
    public float ProjectileSpeed => projectileSpeed;
    public bool HasConfiguredAttackRange => attackRange >= 0f;
    public float AttackRange => attackRange;
    public int PiercingCount => hasInfinitePiercing ? int.MaxValue : piercingCount;
    public bool HasInfinitePiercing => hasInfinitePiercing;
    public float Knockback => knockback;
    public bool HasConfiguredRecoilImpulse => recoilImpulse >= 0f;
    public float RecoilImpulse => recoilImpulse;
    public bool HasInfiniteAmmo => hasInfiniteAmmo;
    public int AmmoCapacity => ammoCapacity;
    public int AmmoCost => ammoCost;
    public bool HasConfiguredReloadDuration => reloadDuration >= 0f;
    public float ReloadDuration => reloadDuration;
    public bool CanShootWhileReloading => canShootWhileReloading;
    public int CardSlotCount => cardSlotCount;
    public float ExplosionRadius => explosionRadius;
    // public float ServantSlotCost => servantSlotCost;
    // public bool UsesAllServantSlots => usesAllServantSlots;
    // public float ManaCost => manaCost;
    // public float ServantSizeMultiplier => servantSizeMultiplier;
    // public float ServantAttributeMultiplier => servantAttributeMultiplier;
    // public bool ServantAttributeMultiplierUsesOccupiedSlots => servantAttributeMultiplierUsesOccupiedSlots;
}
