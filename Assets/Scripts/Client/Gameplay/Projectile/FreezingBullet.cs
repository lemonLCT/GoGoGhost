using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class FreezingBullet : Bullet, IProjectileImpactEffect
{
    [SerializeField, Min(0f)] private float slowDuration = 2.5f;
    [SerializeField, Range(0f, 1f)] private float speedMultiplier = 0.35f;

    protected override void OnDamageableHit(Collider hitCollider, Vector3 hitPoint, IDamageable damageable)
    {
        ApplyImpactEffect(hitCollider, hitPoint, damageable);
    }

    public void ApplyImpactEffect(Collider hitCollider, Vector3 hitPoint, IDamageable damageable)
    {
        EnemyStatusController statusController = hitCollider.GetComponentInParent<EnemyStatusController>();
        if (statusController != null)
        {
            statusController.ApplySlow(slowDuration, speedMultiplier);
        }
    }
}
