using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class BurningBullet : Bullet, IProjectileImpactEffect
{
    [SerializeField, Min(0f)] private float burnDuration = 3f;
    [SerializeField, Min(0f)] private float burnDamagePerSecond = 4f;

    protected override void OnDamageableHit(Collider hitCollider, Vector3 hitPoint, IDamageable damageable)
    {
        ApplyImpactEffect(hitCollider, hitPoint, damageable);
    }

    public void ApplyImpactEffect(Collider hitCollider, Vector3 hitPoint, IDamageable damageable)
    {
        EnemyStatusController statusController = hitCollider.GetComponentInParent<EnemyStatusController>();
        if (statusController != null)
        {
            statusController.ApplyBurn(burnDuration, burnDamagePerSecond, Instigator);
        }
    }
}
