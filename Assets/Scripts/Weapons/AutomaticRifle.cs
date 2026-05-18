using UnityEngine;
using UnityEngine.Serialization;

public class AutomaticRifle : WeaponBase
{
    private const float RifleShotsPerSecond = 8f;
    private const float RifleMaxCharge = 100f;
    private const float RifleChargePerShot = 5f;
    private const float RifleChargeDelay = 1f;
    private const float RifleChargePerSecond = 40f;
    private const bool RifleChargeWhileFireHeld = false;
    private const float RifleRecoilImpulse = 50f;

    [Header("Rifle")]
    [SerializeField, Min(0f)] private float damage = 12f;
    [SerializeField, Min(0.01f)] private float bulletSpeed = 40f;
    [SerializeField, Min(0.01f)] private float bulletLifetime = 3f;
    [SerializeField] private Bullet bulletPrefab;
    [SerializeField, FormerlySerializedAs("muzzle")] private Transform FirePos;
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
    [SerializeField] private Camera aimCamera;
    [SerializeField, Min(1f)] private float aimRange = 100f;

    protected override void Awake()
    {
        ApplyRifleFireStats();
        base.Awake();
    }

    private void Reset()
    {
        ApplyRifleFireStats();
    }

    private void OnValidate()
    {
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
        Quaternion bulletRotation = Quaternion.LookRotation(normalizedFireDirection, Vector3.up);
        Bullet bullet = ObjectPoolManager.Instance.Get(bulletPrefab, firePoint.position, bulletRotation);
        if (bullet == null)
        {
            return;
        }

        bullet.Initialize(damage, bulletSpeed, bulletLifetime, hitLayers, transform.root);

        Vector3 recoilOriginPosition = GetRecoilOriginPosition(transform.root.position);
        Vector3 recoilDirection = targetPoint - recoilOriginPosition;
        NotifyRecoilImpulse(recoilDirection, bullet.transform.forward, firePoint.forward);

        OnBulletSpawned(bullet);
    }

    protected virtual void OnBulletSpawned(Bullet bullet)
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

    private void ApplyRifleFireStats()
    {
        SetFireMode(FireMode.FullAuto);
        ConfigureFireStats(
            RifleMaxCharge,
            RifleMaxCharge,
            RifleChargePerShot,
            RifleChargeDelay,
            RifleChargePerSecond,
            RifleChargeWhileFireHeld,
            RifleShotsPerSecond);
        ConfigureRecoil(RifleRecoilImpulse);
    }
}
