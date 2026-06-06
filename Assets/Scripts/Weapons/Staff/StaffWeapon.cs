using UnityEngine;

[RequireComponent(typeof(WeaponCardSlots))]
public sealed class StaffWeapon : WeaponBase
{
    private const float StaffShotsPerSecond = 1.25f;
    private const int StaffAmmoCapacity = 4;
    private const int StaffAmmoPerShot = 1;
    private const float StaffReloadDuration = 0.75f;
    private const float StaffRecoilImpulse = 8f;

    [Header("Staff")]
    [SerializeField, Min(0f)] private float damage = 24f;
    [SerializeField, Min(0.01f)] private float projectileSpeed = 18f;
    [SerializeField, Min(0.01f)] private float projectileLifetime = 5f;
    [SerializeField] private Bullet projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
    [SerializeField] private Camera aimCamera;
    [SerializeField, Min(1f)] private float aimRange = 100f;

    [Header("Homing")]
    [SerializeField, Min(0f)] private float homingRadius = 18f;
    [SerializeField, Min(0f)] private float homingTurnDegreesPerSecond = 180f;
    [SerializeField, Min(0f)] private float homingStartDelay = 0.12f;

    private WeaponCardSlots cardSlots;

    public float CurrentMana => CurrentAmmoCount;
    public float MaxMana => MaxAmmoCount;

    protected override void Awake()
    {
        ResolveCardSlots();
        ApplyStaffFireStats();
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
        ApplyStaffFireStats();
    }

    private void OnValidate()
    {
        ApplyStaffFireStats();
    }

    protected override void FireShot()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning($"{name} cannot fire because no magic projectile prefab is assigned.", this);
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
        WeaponCardShotContext shotContext = new WeaponCardShotContext(normalizedFireDirection, projectilePrefab);
        if (cardSlots != null)
        {
            cardSlots.ModifyShotContext(shotContext);
        }

        float baseDamage = GetConfiguredDamage(damage);
        float cardModifiedDamage = cardSlots != null ? cardSlots.ModifyDamage(baseDamage) : baseDamage;
        float effectiveDamage = ApplyOwnerDamageMultiplier(cardModifiedDamage);
        Vector3 firstProjectileDirection = normalizedFireDirection;
        Vector3 recoilOriginPosition = GetRecoilOriginPosition(transform.root.position);
        Vector3 recoilDirection = targetPoint - recoilOriginPosition;

        for (int i = 0; i < shotContext.ProjectileCount; i++)
        {
            Vector3 projectileDirection = shotContext.GetProjectileDirection(i);
            Bullet projectile = SpawnProjectile(
                projectilePrefab,
                shotContext.BulletPrefab,
                origin.position,
                projectileDirection,
                effectiveDamage);
            if (i == 0 && projectile != null)
            {
                firstProjectileDirection = projectile.transform.forward;
            }
        }

        NotifyRecoilImpulse(recoilDirection, firstProjectileDirection, origin.forward);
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

    private void ApplyStaffFireStats()
    {
        ResolveCardSlots();
        ConfigureCardSlots(cardSlots);

        float baseShotsPerSecond = GetConfiguredShotsPerSecond(StaffShotsPerSecond);
        float cardModifiedShotsPerSecond = cardSlots != null
            ? cardSlots.ModifyShotsPerSecond(baseShotsPerSecond)
            : baseShotsPerSecond;
        float effectiveShotsPerSecond = ApplyOwnerFireRateMultiplier(cardModifiedShotsPerSecond);

        SetFireMode(FireMode.SemiAuto);
        ConfigureFireStats(
            StaffAmmoCapacity,
            StaffAmmoCapacity,
            StaffAmmoPerShot,
            StaffReloadDuration,
            effectiveShotsPerSecond);
        ConfigureRecoil(GetConfiguredRecoilImpulse(StaffRecoilImpulse));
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
        ApplyStaffFireStats();
    }

    private Bullet SpawnProjectile(
        Bullet prefab,
        Bullet impactEffectSource,
        Vector3 position,
        Vector3 direction,
        float projectileDamage)
    {
        Quaternion projectileRotation = Quaternion.LookRotation(direction, Vector3.up);
        Bullet projectile = ObjectPoolManager.Instance.Get(prefab, position, projectileRotation);
        if (projectile == null)
        {
            return null;
        }

        HomingMagicProjectile magicProjectile = projectile as HomingMagicProjectile;
        if (magicProjectile != null)
        {
            magicProjectile.InitializeMagic(
                projectileDamage,
                GetConfiguredProjectileSpeed(projectileSpeed),
                projectileLifetime,
                hitLayers,
                transform.root,
                homingRadius,
                homingTurnDegreesPerSecond,
                homingStartDelay,
                impactEffectSource);
        }
        else
        {
            projectile.Initialize(
                projectileDamage,
                GetConfiguredProjectileSpeed(projectileSpeed),
                projectileLifetime,
                hitLayers,
                transform.root,
                GetConfiguredPiercingCount(1));
        }

        return projectile;
    }

    protected override void OnRuntimeStatsChanged()
    {
        ApplyStaffFireStats();
    }
}
