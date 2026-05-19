using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(WeaponCardSlots))]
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

    private WeaponCardSlots cardSlots;

    protected override void Awake()
    {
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
        ResolveCardSlots();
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
        float effectiveDamage = GetEffectiveDamage();
        int projectileCount = GetProjectileCount();
        float splitAngleStep = GetSplitAngleStep();
        Vector3 firstBulletDirection = normalizedFireDirection;
        Vector3 recoilOriginPosition = GetRecoilOriginPosition(transform.root.position);
        Vector3 recoilDirection = targetPoint - recoilOriginPosition;

        for (int i = 0; i < projectileCount; i++)
        {
            // 分裂卡通过横向角度偏移生成多发弹丸；没有分裂卡时循环只生成一发。
            Vector3 bulletDirection = GetSplitDirection(normalizedFireDirection, projectileCount, splitAngleStep, i);
            Bullet bullet = SpawnBullet(firePoint.position, bulletDirection, effectiveDamage);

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
        // 急迫卡只影响射击间隔，不改变充能容量与单发消耗。
        float effectiveShotsPerSecond = RifleShotsPerSecond * GetFireRateMultiplier();
        SetFireMode(FireMode.FullAuto);
        ConfigureFireStats(
            RifleMaxCharge,
            RifleMaxCharge,
            RifleChargePerShot,
            RifleChargeDelay,
            RifleChargePerSecond,
            RifleChargeWhileFireHeld,
            effectiveShotsPerSecond);
        ConfigureRecoil(RifleRecoilImpulse);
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

    protected override void OnRuntimeStatsChanged()
    {
        ApplyRifleFireStats();
    }

    private float GetEffectiveDamage()
    {
        // 力量卡按卡槽倍率提升单发伤害，当前规则是一张力量卡 +10%。
        float damageMultiplier = cardSlots != null ? cardSlots.DamageMultiplier : 1f;
        return ApplyOwnerDamageMultiplier(damage * damageMultiplier);
    }

    private float GetFireRateMultiplier()
    {
        // 急迫卡按卡槽倍率提升每秒射击次数，当前规则是一张急迫卡 +10%。
        float cardMultiplier = cardSlots != null ? cardSlots.FireRateMultiplier : 1f;
        return cardMultiplier * ApplyOwnerFireRateMultiplier(1f);
    }

    private int GetProjectileCount()
    {
        // 分裂卡存在时由卡槽提供弹丸数量，否则保持原本单发行为。
        return cardSlots != null ? cardSlots.ProjectileCount : 1;
    }

    private float GetSplitAngleStep()
    {
        // 分裂角度集中配置在卡槽上，方便每把武器按需要覆盖 Inspector 数值。
        return cardSlots != null ? cardSlots.SplitAngleStep : 0f;
    }

    private Bullet SpawnBullet(Vector3 position, Vector3 direction, float bulletDamage)
    {
        // 子弹生成保持原有 Initialize 数据流，只把伤害替换为卡槽修正后的数值。
        Quaternion bulletRotation = Quaternion.LookRotation(direction, Vector3.up);
        Bullet bullet = ObjectPoolManager.Instance.Get(bulletPrefab, position, bulletRotation);
        if (bullet == null)
        {
            return null;
        }

        bullet.Initialize(bulletDamage, bulletSpeed, bulletLifetime, hitLayers, transform.root);
        OnBulletSpawned(bullet);
        return bullet;
    }

    private static Vector3 GetSplitDirection(Vector3 baseDirection, int projectileCount, float angleStep, int projectileIndex)
    {
        // 以中间弹为基准，让 3 发分裂弹形成左、中、右三个方向。
        if (projectileCount <= 1 || angleStep <= 0f)
        {
            return baseDirection;
        }

        float centerOffset = (projectileCount - 1) * 0.5f;
        float angle = (projectileIndex - centerOffset) * angleStep;
        return (Quaternion.AngleAxis(angle, Vector3.up) * baseDirection).normalized;
    }
}
