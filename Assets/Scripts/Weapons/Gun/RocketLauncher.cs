using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(WeaponCardSlots))]
public class RocketLauncher : WeaponBase
{
    private const float RocketShotsPerSecond = 0.75f;
    private const float RocketMaxCharge = 3f;
    private const float RocketChargePerShot = 1f;
    private const float RocketChargeDelay = 1.5f;
    private const float RocketChargePerSecond = 0.75f;
    private const bool RocketChargeWhileFireHeld = false;
    private const float RocketRecoilImpulse = 85f;

    [Header("Rocket Launcher")]
    [SerializeField, Min(0f)] private float damage = 80f;
    [SerializeField, Min(0.01f)] private float explosionRadius = 4f;
    [SerializeField, Min(0.01f)] private float rocketSpeed = 18f;
    [SerializeField, Min(0.01f)] private float rocketLifetime = 6f;
    [SerializeField] private RocketProjectile rocketPrefab;
    [SerializeField, FormerlySerializedAs("muzzle")] private Transform FirePos;
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
    [SerializeField] private Camera aimCamera;
    [SerializeField, Min(1f)] private float aimRange = 100f;

    private WeaponCardSlots cardSlots;

    protected override void Awake()
    {
        ResolveCardSlots();
        ApplyRocketFireStats();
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
        ApplyRocketFireStats();
    }

    private void OnValidate()
    {
        ApplyRocketFireStats();
        explosionRadius = Mathf.Max(0.01f, explosionRadius);
    }

    protected override void FireShot()
    {
        if (rocketPrefab == null)
        {
            Debug.LogWarning($"{name} cannot fire because no rocket prefab is assigned.", this);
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
        WeaponCardShotContext shotContext = new WeaponCardShotContext(normalizedFireDirection);
        if (cardSlots != null)
        {
            cardSlots.ModifyShotContext(shotContext);
        }

<<<<<<< HEAD:Assets/Scripts/Weapons/Gun/RocketLauncher.cs
        float effectiveDamage = cardSlots != null ? cardSlots.ModifyDamage(damage) : damage;
        Vector3 firstRocketDirection = normalizedFireDirection;
=======
        float effectiveDamage = ApplyOwnerDamageMultiplier(damage);
        rocket.Initialize(effectiveDamage, explosionRadius, rocketSpeed, rocketLifetime, hitLayers, transform.root);

>>>>>>> lsj/power:Assets/Scripts/Weapons/RocketLauncher.cs
        Vector3 recoilOriginPosition = GetRecoilOriginPosition(transform.root.position);
        Vector3 recoilDirection = targetPoint - recoilOriginPosition;

        for (int i = 0; i < shotContext.ProjectileCount; i++)
        {
            Vector3 rocketDirection = shotContext.GetProjectileDirection(i);
            RocketProjectile rocket = SpawnRocket(firePoint.position, rocketDirection, effectiveDamage);
            if (i == 0 && rocket != null)
            {
                firstRocketDirection = rocket.transform.forward;
            }
        }

        NotifyRecoilImpulse(recoilDirection, firstRocketDirection, firePoint.forward);
    }

    protected virtual void OnRocketSpawned(RocketProjectile rocket)
    {
    }

    private Vector3 GetAimTargetPoint(Transform firePoint)
    {
        Camera cameraReference = aimCamera != null ? aimCamera : Camera.main;
        if (cameraReference == null)
        {
            return firePoint.position + firePoint.forward * aimRange;
        }

        Ray aimRay = cameraReference.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (TryGetAimHit(aimRay, out RaycastHit hit))
        {
            return hit.point;
        }

        return aimRay.GetPoint(aimRange);
    }

    private bool TryGetAimHit(Ray aimRay, out RaycastHit hit)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            aimRay,
            aimRange,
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

    private void ApplyRocketFireStats()
    {
<<<<<<< HEAD:Assets/Scripts/Weapons/Gun/RocketLauncher.cs
        float effectiveShotsPerSecond = cardSlots != null
            ? cardSlots.ModifyShotsPerSecond(RocketShotsPerSecond)
            : RocketShotsPerSecond;
=======
        float effectiveShotsPerSecond = ApplyOwnerFireRateMultiplier(RocketShotsPerSecond);
>>>>>>> lsj/power:Assets/Scripts/Weapons/RocketLauncher.cs
        SetFireMode(FireMode.SemiAuto);
        ConfigureFireStats(
            RocketMaxCharge,
            RocketMaxCharge,
            RocketChargePerShot,
            RocketChargeDelay,
            RocketChargePerSecond,
            RocketChargeWhileFireHeld,
            effectiveShotsPerSecond);
        ConfigureRecoil(RocketRecoilImpulse);
    }

<<<<<<< HEAD:Assets/Scripts/Weapons/Gun/RocketLauncher.cs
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
        ApplyRocketFireStats();
    }

    private RocketProjectile SpawnRocket(Vector3 position, Vector3 direction, float rocketDamage)
    {
        Quaternion rocketRotation = Quaternion.LookRotation(direction, Vector3.up);
        RocketProjectile rocket = ObjectPoolManager.Instance.Get(rocketPrefab, position, rocketRotation);
        if (rocket == null)
        {
            return null;
        }

        rocket.Initialize(rocketDamage, explosionRadius, rocketSpeed, rocketLifetime, hitLayers, transform.root);
        OnRocketSpawned(rocket);
        return rocket;
    }
=======
    protected override void OnRuntimeStatsChanged()
    {
        ApplyRocketFireStats();
    }
>>>>>>> lsj/power:Assets/Scripts/Weapons/RocketLauncher.cs
}
