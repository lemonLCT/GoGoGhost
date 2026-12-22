using UnityEngine;

[DisallowMultipleComponent]
public sealed class HomingMagicProjectile : Bullet
{
    private const int InitialTargetCapacity = 16;

    [Header("Homing")]
    [SerializeField, Min(0f)] private float homingRadius = 18f;
    [SerializeField, Min(0f)] private float homingTurnDegreesPerSecond = 180f;
    [SerializeField, Min(0f)] private float homingStartDelay = 0.12f;
    [SerializeField] private LayerMask targetLayers = Physics.DefaultRaycastLayers;

    private Collider[] targetBuffer = new Collider[InitialTargetCapacity];
    private IDamageable targetDamageable;
    private Collider targetCollider;
    private IProjectileImpactEffect impactEffect;
    private float homingStartTime;

    public void InitializeMagic(
        float damage,
        float speed,
        float lifetime,
        LayerMask hitLayers,
        Transform ownerRoot,
        float homingRadius,
        float homingTurnDegreesPerSecond,
        float homingStartDelay,
        Bullet impactEffectSource = null)
    {
        this.homingRadius = Mathf.Max(0f, homingRadius);
        this.homingTurnDegreesPerSecond = Mathf.Max(0f, homingTurnDegreesPerSecond);
        this.homingStartDelay = Mathf.Max(0f, homingStartDelay);
        impactEffect = impactEffectSource as IProjectileImpactEffect;
        targetLayers = hitLayers;
        homingStartTime = Time.time + this.homingStartDelay;
        Initialize(damage, speed, lifetime, hitLayers, ownerRoot);
        AcquireTarget();
    }

    public override void OnPoolReturn()
    {
        targetDamageable = null;
        targetCollider = null;
        impactEffect = null;
        base.OnPoolReturn();
    }

    protected override void Update()
    {
        UpdateHoming();
        base.Update();
    }

    protected override void OnDamageableHit(Collider hitCollider, Vector3 hitPoint, IDamageable damageable)
    {
        if (impactEffect != null)
        {
            impactEffect.ApplyImpactEffect(hitCollider, hitPoint, damageable);
        }
    }

    private void UpdateHoming()
    {
        if (!HasInitialized || Time.time < homingStartTime || homingTurnDegreesPerSecond <= 0f)
        {
            return;
        }

        if (targetDamageable == null || !targetDamageable.IsAlive || targetCollider == null)
        {
            return;
        }

        Vector3 targetDirection = targetCollider.bounds.center - transform.position;
        if (targetDirection.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        float maxRadiansDelta = homingTurnDegreesPerSecond * Mathf.Deg2Rad * Time.deltaTime;
        Vector3 newDirection = Vector3.RotateTowards(
            transform.forward,
            targetDirection.normalized,
            maxRadiansDelta,
            0f);

        if (newDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(newDirection, Vector3.up);
        }
    }

    private void AcquireTarget()
    {
        targetDamageable = null;
        targetCollider = null;

        int targetCount;
        // 触发器也参与粗筛，感应区占满缓冲区时仍需检查其余候选。
        while ((targetCount = Physics.OverlapSphereNonAlloc(transform.position, homingRadius, targetBuffer,
                   targetLayers, QueryTriggerInteraction.Collide)) == targetBuffer.Length)
        {
            System.Array.Resize(ref targetBuffer, targetBuffer.Length * 2);
        }

        float bestDistanceSqr = float.MaxValue;
        for (int i = 0; i < targetCount; i++)
        {
            Collider candidate = targetBuffer[i];
            if (!CanUseTarget(candidate))
            {
                continue;
            }

            IDamageable damageable = GetDamageable(candidate);
            if (damageable == null || !damageable.IsAlive)
            {
                continue;
            }

            float distanceSqr = (candidate.bounds.center - transform.position).sqrMagnitude;
            if (distanceSqr >= bestDistanceSqr)
            {
                continue;
            }

            bestDistanceSqr = distanceSqr;
            targetDamageable = damageable;
            targetCollider = candidate;
        }
    }

    private bool CanUseTarget(Collider candidate)
    {
        return candidate != null
            && !IsOwnerCollider(candidate)
            && WeaponHitQuery.IsBodyOrObstacle(candidate)
            && candidate.GetComponentInParent<PlayerController>() == null;
    }
}
