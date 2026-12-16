using UnityEngine;

[RequireComponent(typeof(WeaponCardSlots))]
public sealed class StaffWeapon : WeaponBase
{
    private const string StaffWeaponInfoResourcePath = "GameData/Items/Weapon/Staff";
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

    [Header("Homing")]
    [SerializeField, Min(0f)] private float homingRadius = 18f;
    [SerializeField, Min(0f)] private float homingTurnDegreesPerSecond = 180f;
    [SerializeField, Min(0f)] private float homingStartDelay = 0.12f;

    private WeaponCardSlots cardSlots;

    public float CurrentMana => CurrentAmmoCount;
    public float MaxMana => MaxAmmoCount;

    protected override void Awake()
    {
        AssignDefaultWeaponInfo();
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
        AssignDefaultWeaponInfo();
        ResolveCardSlots();
        ApplyStaffFireStats();
    }

    private void OnValidate()
    {
        AssignDefaultWeaponInfo();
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
        float effectiveProjectileSpeed = GetConfiguredProjectileSpeed(projectileSpeed);
        float maxAimDistance = effectiveProjectileSpeed * projectileLifetime;
        Vector3 baseFireDirection = GetCameraAimDirection(origin, aimCamera, hitLayers, maxAimDistance);
        WeaponCardShotContext shotContext = new WeaponCardShotContext(baseFireDirection, projectilePrefab);
        if (cardSlots != null)
        {
            cardSlots.ModifyShotContext(shotContext);
        }

        float baseDamage = GetConfiguredDamage(damage);
        float cardModifiedDamage = cardSlots != null ? cardSlots.ModifyDamage(baseDamage) : baseDamage;
        float effectiveDamage = ApplyOwnerDamageMultiplier(cardModifiedDamage);
        Vector3 firstProjectileDirection = baseFireDirection;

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

        NotifyRecoilImpulse(baseFireDirection, firstProjectileDirection, origin.forward);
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

    private void AssignDefaultWeaponInfo()
    {
        if (WeaponInfo != null)
        {
            return;
        }

        LoadWeaponInfoFromResources(StaffWeaponInfoResourcePath);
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
