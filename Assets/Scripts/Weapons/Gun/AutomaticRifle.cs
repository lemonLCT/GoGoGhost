using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(WeaponCardSlots))]
public class AutomaticRifle : WeaponBase
{
    private const string DefaultWeaponInfoAssetPath = "Assets/GameData/Weapon/AutomaticRifle.asset";
    private const string DefaultIconResourcePath = "UI/WeaponIcon/AutomaticRifle";
    private const float RifleShotsPerSecond = 8f;       // 自动步枪基础射速，每秒可射击的子弹数。
    private const int RifleAmmoCapacity = 20;           // 自动步枪满弹匣时的子弹数量。
    private const int RifleAmmoPerShot = 1;             // 自动步枪每次射击消耗的子弹数量。
    private const float RifleReloadDuration = 1f;       // 自动步枪打空弹匣后的固定换弹时间。

    [Header("自动步枪")]
    [SerializeField, Min(0f)] private float damage = 12f;                    // 单发子弹基础伤害，发射前会叠加卡牌和玩家伤害倍率。
    [SerializeField, Min(0.01f)] private float bulletSpeed = 40f;            // 子弹飞行速度。
    [SerializeField, Min(0.01f)] private float bulletLifetime = 3f;          // 子弹自动回收前的存活时间。
    [SerializeField, Min(0f)] private float RifleRecoilImpulse = 35f;        // 开火时施加给玩家的后坐力冲量。

    [SerializeField] private Bullet bulletPrefab;                            // 对象池生成子弹时使用的子弹预制体。
    [SerializeField, FormerlySerializedAs("muzzle")] private Transform FirePos; // 子弹发射位置，未设置时使用武器自身 Transform。
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers; // 瞄准射线和子弹命中的目标层。
    [SerializeField] private Camera aimCamera;                               // 用于屏幕中心瞄准的相机，未设置时使用 Camera.main。
    [SerializeField, Min(1f)] private float aimRange = 100f;                 // 瞄准射线的最大检测距离。

    private WeaponCardSlots cardSlots;                                       // 当前武器挂载的卡槽组件，用于修改伤害、射速和弹丸数量。

    protected override void Awake()
    {
        AssignDefaultWeaponInfo();
        ResolveCardSlots();
        ApplyRifleFireStats();
        base.Awake();
    }

    private void OnEnable()
    {
        // 自动步枪监听卡槽变化，拾取急迫卡后能立即刷新射速。
        ResolveCardSlots();
        cardSlots.CardsChanged += HandleCardsChanged;
    }

    private void OnDisable()
    {
        // 禁用武器时解除事件订阅，避免对象销毁后还收到卡槽回调。
        if (cardSlots != null)
        {
            cardSlots.CardsChanged -= HandleCardsChanged;
        }
    }

    private void Reset()
    {
        AssignDefaultWeaponInfo();
        ResolveCardSlots();
        ApplyRifleFireStats();
    }

    private void OnValidate()
    {
        AssignDefaultWeaponInfo();
        ApplyRifleFireStats();
    }

    protected override void FireShot()
    {
        if (bulletPrefab == null)
        {
            Debug.LogWarning($"{name} cannot fire because no bullet prefab is assigned.", this);
            return;
        }

        Transform firePoint = FirePos != null ? FirePos : transform;
        Vector3 targetPoint = GetAimTargetPoint(firePoint);
        Vector3 fireDirection = targetPoint - firePoint.position;
        if (fireDirection.sqrMagnitude <= 0.0001f)
        {
            fireDirection = firePoint.forward;
        }

        Vector3 normalizedFireDirection = fireDirection.normalized;
        WeaponCardShotContext shotContext = new WeaponCardShotContext(normalizedFireDirection, bulletPrefab);
        if (cardSlots != null)
        {
            cardSlots.ModifyShotContext(shotContext);
        }

        float baseDamage = GetConfiguredDamage(damage);
        float cardModifiedDamage = cardSlots != null ? cardSlots.ModifyDamage(baseDamage) : baseDamage;
        float effectiveDamage = ApplyOwnerDamageMultiplier(cardModifiedDamage);
        Vector3 firstBulletDirection = normalizedFireDirection;
        Vector3 recoilOriginPosition = GetRecoilOriginPosition(transform.root.position);
        Vector3 recoilDirection = targetPoint - recoilOriginPosition;

        for (int i = 0; i < shotContext.ProjectileCount; i++)
        {
            Vector3 bulletDirection = shotContext.GetProjectileDirection(i);
            Bullet bullet = SpawnBullet(shotContext.BulletPrefab, firePoint.position, bulletDirection, effectiveDamage);

            if (i == 0 && bullet != null)
            {
                firstBulletDirection = bullet.transform.forward;
            }
        }

        NotifyRecoilImpulse(recoilDirection, firstBulletDirection, firePoint.forward);
    }

    protected virtual void OnBulletSpawned(Bullet bullet)
    {
    }

    private Vector3 GetAimTargetPoint(Transform firePoint)
    {
        Camera cameraReference = aimCamera != null ? aimCamera : Camera.main;
        float effectiveAimRange = GetConfiguredAttackRange(aimRange);
        if (cameraReference == null)
        {
            return firePoint.position + firePoint.forward * effectiveAimRange;
        }

        Ray aimRay = cameraReference.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (TryGetAimHit(aimRay, effectiveAimRange, out RaycastHit hit))
        {
            return hit.point;
        }

        return aimRay.GetPoint(effectiveAimRange);
    }

    private bool TryGetAimHit(Ray aimRay, float effectiveAimRange, out RaycastHit hit)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            aimRay,
            effectiveAimRange,
            hitLayers,
            QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

        Transform ownerRoot = transform.root;
        foreach (RaycastHit candidate in hits)
        {
            if (candidate.collider != null && candidate.collider.transform.root == ownerRoot)
            {
                continue;
            }

            hit = candidate;
            return true;
        }

        hit = new RaycastHit();
        return false;
    }

    private void ApplyRifleFireStats()
    {
        ConfigureCardSlots(cardSlots);

        float baseShotsPerSecond = GetConfiguredShotsPerSecond(RifleShotsPerSecond);
        float cardModifiedShotsPerSecond = cardSlots != null
            ? cardSlots.ModifyShotsPerSecond(baseShotsPerSecond)
            : baseShotsPerSecond;
        float effectiveShotsPerSecond = ApplyOwnerFireRateMultiplier(cardModifiedShotsPerSecond);
        SetFireMode(FireMode.FullAuto);
        ConfigureFireStats(
            RifleAmmoCapacity,
            RifleAmmoCapacity,
            RifleAmmoPerShot,
            RifleReloadDuration,
            effectiveShotsPerSecond);
        ConfigureRecoil(GetConfiguredRecoilImpulse(RifleRecoilImpulse));
    }

    private void ResolveCardSlots()
    {
        // 武器负责保证自身有卡槽组件，卡片拾取脚本只需要找到并调用它。
        if (cardSlots != null)
        {
            return;
        }

        cardSlots = GetComponent<WeaponCardSlots>();
        if (cardSlots == null)
        {
            cardSlots = gameObject.AddComponent<WeaponCardSlots>();
        }
    }

    private void HandleCardsChanged()
    {
        // 卡槽变化后重新应用基础参数，让攻速增益立刻生效。
        ApplyRifleFireStats();
    }

    private void AssignDefaultWeaponInfo()
    {
#if UNITY_EDITOR
        if (WeaponInfo != null)
        {
            return;
        }

        WeaponInfo defaultInfo = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponInfo>(DefaultWeaponInfoAssetPath);
        if (defaultInfo != null)
        {
            AssignDefaultIconPath(defaultInfo);
            SetWeaponInfo(defaultInfo);
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }

#if UNITY_EDITOR
    private static void AssignDefaultIconPath(WeaponInfo defaultInfo)
    {
        UnityEditor.SerializedObject serializedInfo = new UnityEditor.SerializedObject(defaultInfo);
        UnityEditor.SerializedProperty iconPath = serializedInfo.FindProperty("itemIconPath");
        if (iconPath != null && string.IsNullOrEmpty(iconPath.stringValue))
        {
            iconPath.stringValue = DefaultIconResourcePath;
            serializedInfo.ApplyModifiedProperties();
            UnityEditor.EditorUtility.SetDirty(defaultInfo);
        }
    }
#endif

    protected override void OnRuntimeStatsChanged()
    {
        ApplyRifleFireStats();
    }

    private float GetEffectiveDamage()
    {
        // 力量卡按卡槽倍率提升单发伤害，当前规则是一张力量卡 +10%。
        float baseDamage = GetConfiguredDamage(damage);
        float cardModifiedDamage = cardSlots != null ? cardSlots.ModifyDamage(baseDamage) : baseDamage;
        return ApplyOwnerDamageMultiplier(cardModifiedDamage);
    }

    private float GetFireRateMultiplier()
    {
        // 急迫卡按卡槽倍率提升每秒射击次数，当前规则是一张急迫卡 +10%。
        float baseShotsPerSecond = GetConfiguredShotsPerSecond(RifleShotsPerSecond);
        float cardModifiedShotsPerSecond = cardSlots != null
            ? cardSlots.ModifyShotsPerSecond(baseShotsPerSecond)
            : baseShotsPerSecond;
        return ApplyOwnerFireRateMultiplier(cardModifiedShotsPerSecond) / baseShotsPerSecond;
    }

    private int GetProjectileCount()
    {
        // 分裂卡存在时由卡槽提供弹丸数量，否则保持原本单发行为。
        return 1;
    }

    private float GetSplitAngleStep()
    {
        // 分裂角度集中配置在卡槽上，方便每把武器按需要覆盖 Inspector 数值。
        return 0f;
    }

    private Bullet SpawnBullet(Bullet projectilePrefab, Vector3 position, Vector3 direction, float bulletDamage)
    {
        // 子弹生成保持原有 Initialize 数据流，只把伤害替换为卡槽修正后的数值。
        Quaternion bulletRotation = Quaternion.LookRotation(direction, Vector3.up);
        Bullet bullet = ObjectPoolManager.Instance.Get(projectilePrefab, position, bulletRotation);
        if (bullet == null)
        {
            return null;
        }

        bullet.Initialize(
            bulletDamage,
            GetConfiguredProjectileSpeed(bulletSpeed),
            bulletLifetime,
            hitLayers,
            transform.root,
            GetConfiguredPiercingCount(1));
        OnBulletSpawned(bullet);
        return bullet;
    }
}
