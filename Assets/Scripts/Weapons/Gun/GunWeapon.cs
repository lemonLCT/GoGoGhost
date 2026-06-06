using UnityEngine;

[RequireComponent(typeof(WeaponCardSlots))]
public class GunWeapon : WeaponBase
{
    private const float DefaultDamage = 30f;
    private const float DefaultProjectileSpeed = 40f;
    private const float DefaultProjectileLifetime = 3f;
    private const float DefaultShotsPerSecond = 4f;
    private const int DefaultAmmoCapacity = 12;
    private const int DefaultAmmoPerShot = 1;
    private const float DefaultReloadDuration = 1f;
    private const float DefaultRecoilImpulse = 1f;
    private const float DefaultAimRange = 100f;
    private const int DefaultProjectileCount = 1;
    private const int DefaultPiercingCount = 1;
    private const float DefaultExplosionRadius = 4f;

    [Header("枪械")]
    [SerializeField, Min(0f)] private float damage = DefaultDamage;                  // 单个投射物的基础伤害。
    [SerializeField, Min(0.01f)] private float projectileSpeed = DefaultProjectileSpeed; // 投射物飞行速度。
    [SerializeField, Min(0.01f)] private float projectileLifetime = DefaultProjectileLifetime; // 投射物自动回收前的存活时间。
    [SerializeField, Min(1)] private int projectileCount = DefaultProjectileCount;   // 单次开火发射的投射物数量。
    [SerializeField, Min(0f)] private float horizontalSpreadAngle = 8f;              // 多投射物时相邻投射物的水平夹角。
    [SerializeField, Min(0f)] private float recoilImpulse = DefaultRecoilImpulse;    // 开火时施加给玩家的后坐力冲量。
    [SerializeField, Min(0f)] private float explosionRadius = DefaultExplosionRadius; // 火箭弹范围伤害半径。
    [SerializeField] private Projectile projectilePrefab;                            // 子弹或火箭弹预制体。
    [SerializeField] private Transform firePoint;                                    // 投射物发射位置，未设置时使用武器自身。
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;     // 瞄准射线和投射物命中的目标层。
    [SerializeField] private Camera aimCamera;                                       // 屏幕中心瞄准相机，未设置时使用 Camera.main。
    [SerializeField, Min(1f)] private float aimRange = DefaultAimRange;              // 瞄准射线最大检测距离。

    private WeaponCardSlots cardSlots;

    protected override void Awake()
    {
        ResolveCardSlots();
        ApplyGunStats();
        base.Awake();
    }

    private void OnEnable()
    {
        ResolveCardSlots();
        cardSlots.CardsChanged += HandleCardsChanged;
    }

    private void OnDisable()
    {
        if (cardSlots != null)
        {
            cardSlots.CardsChanged -= HandleCardsChanged;
        }
    }

    private void Reset()
    {
        ResolveCardSlots();
        ApplyGunStats();
    }

    private void OnValidate()
    {
        ApplyGunStats();
    }

    protected override void FireShot()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning($"{name} cannot fire because no projectile prefab is assigned.", this);
            return;
        }

        Transform origin = firePoint != null ? firePoint : transform;
        Vector3 targetPoint = GetAimTargetPoint(origin);
        Vector3 fireDirection = targetPoint - origin.position;
        if (fireDirection.sqrMagnitude <= 0.0001f)
        {
            fireDirection = origin.forward;
        }

        Vector3 normalizedFireDirection = fireDirection.normalized;
        WeaponCardShotContext shotContext = new WeaponCardShotContext(normalizedFireDirection, projectilePrefab as Bullet);
        int baseProjectileCount = GetConfiguredProjectileCount(projectileCount);
        shotContext.SetHorizontalSpread(baseProjectileCount, baseProjectileCount > 1 ? horizontalSpreadAngle : 0f);

        if (cardSlots != null)
        {
            cardSlots.ModifyShotContext(shotContext);
        }

        float baseDamage = GetConfiguredDamage(damage);
        float cardModifiedDamage = cardSlots != null ? cardSlots.ModifyDamage(baseDamage) : baseDamage;
        float effectiveDamage = ApplyOwnerDamageMultiplier(cardModifiedDamage);
        float effectiveProjectileSpeed = GetConfiguredProjectileSpeed(projectileSpeed);
        int effectivePiercingCount = GetConfiguredPiercingCount(DefaultPiercingCount);
        float effectiveExplosionRadius = GetConfiguredExplosionRadius(explosionRadius);
        Vector3 firstProjectileDirection = normalizedFireDirection;
        Vector3 recoilOriginPosition = GetRecoilOriginPosition(transform.root.position);
        Vector3 recoilDirection = targetPoint - recoilOriginPosition;

        for (int i = 0; i < shotContext.ProjectileCount; i++)
        {
            Vector3 projectileDirection = shotContext.GetProjectileDirection(i);
            Projectile spawnedProjectile = SpawnProjectile(
                ResolveProjectilePrefab(shotContext),
                origin.position,
                projectileDirection,
                effectiveDamage,
                effectiveProjectileSpeed,
                effectivePiercingCount,
                effectiveExplosionRadius);

            if (i == 0 && spawnedProjectile != null)
            {
                firstProjectileDirection = spawnedProjectile.transform.forward;
            }
        }

        NotifyRecoilImpulse(recoilDirection, firstProjectileDirection, origin.forward);
    }

    protected virtual void OnProjectileSpawned(Projectile projectile)
    {
    }

    private Vector3 GetAimTargetPoint(Transform origin)
    {
        Camera cameraReference = aimCamera != null ? aimCamera : Camera.main;
        float effectiveAimRange = GetConfiguredAttackRange(aimRange);
        if (cameraReference == null)
        {
            return origin.position + origin.forward * effectiveAimRange;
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

    private void ApplyGunStats()
    {
        ResolveCardSlots();
        ConfigureCardSlots(cardSlots);

        float baseShotsPerSecond = GetConfiguredShotsPerSecond(DefaultShotsPerSecond);
        float cardModifiedShotsPerSecond = cardSlots != null
            ? cardSlots.ModifyShotsPerSecond(baseShotsPerSecond)
            : baseShotsPerSecond;
        float effectiveShotsPerSecond = ApplyOwnerFireRateMultiplier(cardModifiedShotsPerSecond);

        SetFireMode(FireMode.FullAuto);
        ConfigureFireStats(
            DefaultAmmoCapacity,
            DefaultAmmoCapacity,
            DefaultAmmoPerShot,
            DefaultReloadDuration,
            effectiveShotsPerSecond);
        ConfigureRecoil(GetConfiguredRecoilImpulse(recoilImpulse));
    }

    private void ResolveCardSlots()
    {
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
        ApplyGunStats();
    }

    private Projectile ResolveProjectilePrefab(WeaponCardShotContext shotContext)
    {
        return shotContext != null && shotContext.BulletPrefab != null
            ? shotContext.BulletPrefab
            : projectilePrefab;
    }

    private Projectile SpawnProjectile(
        Projectile prefab,
        Vector3 position,
        Vector3 direction,
        float projectileDamage,
        float effectiveProjectileSpeed,
        int effectivePiercingCount,
        float effectiveExplosionRadius)
    {
        if (prefab == null)
        {
            return null;
        }

        Quaternion projectileRotation = Quaternion.LookRotation(direction, Vector3.up);
        RocketProjectile rocketPrefab = prefab as RocketProjectile;
        if (rocketPrefab != null)
        {
            RocketProjectile rocket = ObjectPoolManager.Instance.Get(rocketPrefab, position, projectileRotation);
            if (rocket == null)
            {
                return null;
            }

            rocket.Initialize(
                projectileDamage,
                effectiveExplosionRadius,
                effectiveProjectileSpeed,
                projectileLifetime,
                hitLayers,
                transform.root);
            OnProjectileSpawned(rocket);
            return rocket;
        }

        Bullet bulletPrefab = prefab as Bullet;
        if (bulletPrefab == null)
        {
            Debug.LogWarning($"{name} cannot fire because projectile prefab must inherit Bullet or RocketProjectile.", this);
            return null;
        }

        Bullet bullet = ObjectPoolManager.Instance.Get(bulletPrefab, position, projectileRotation);
        if (bullet == null)
        {
            return null;
        }

        bullet.Initialize(
            projectileDamage,
            effectiveProjectileSpeed,
            projectileLifetime,
            hitLayers,
            transform.root,
            effectivePiercingCount);
        OnProjectileSpawned(bullet);
        return bullet;
    }

    protected override void OnRuntimeStatsChanged()
    {
        ApplyGunStats();
    }
}
