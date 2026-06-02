using UnityEngine;
// 武器种类枚举
public enum WeaponKind
{
    Rifle,
    Staff
}
// 武器信息存储类型
[CreateAssetMenu(fileName = "WeaponInfo", menuName = "GameData/WeaponInfo")]
public class WeaponInfo : ItemsBase
{
    [Header("种类")]
    [SerializeField] private WeaponKind weaponKind = WeaponKind.Rifle;      // 武器种类
    [SerializeField] private GameObject hudPrefab;                          // 武器HUD预制件

    [Header("属性")]
    [SerializeField, Min(0f)] private float damage = 10f;                   // 武器伤害
    [SerializeField] private FireMode fireMode;                             // 射击模式
    [SerializeField, Min(0)] private int cardSlotCount = 1;                 // 卡槽数量
    [SerializeField, Min(0)] private int ammoCapacity = 30;                 // 弹药容量
    [SerializeField, Min(0)] private int ammoCost = 1;                      // 弹药消耗
    [SerializeField, Min(0f)] private float shotsPerSecond = 1f;            // 射击速度

    public string WeaponName => ItemName;
    public WeaponKind WeaponKind => weaponKind;
    public Sprite Icon => ItemIcon;
    public GameObject HudPrefab => hudPrefab;
    public float Damage => damage;
    public FireMode FireMode => fireMode;
    public int CardSlotCount => cardSlotCount;
    public int AmmoCapacity => ammoCapacity;
    public int AmmoCost => ammoCost;
    public float ShotsPerSecond => shotsPerSecond;
}
