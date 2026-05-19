using UnityEngine;

public interface IProjectileImpactEffect
{
    void ApplyImpactEffect(Collider hitCollider, Vector3 hitPoint, IDamageable damageable);
}

[RequireComponent(typeof(Collider))]
public class Bullet : Projectile
{
    public void Initialize(float damage, float speed, float lifetime, LayerMask hitLayers, Transform ownerRoot)
    {
        InitializeProjectile(damage, speed, lifetime, hitLayers, ownerRoot);
    }

    protected override void OnValidImpact(Collider hitCollider, Vector3 hitPoint)
    {
        IDamageable damageable = GetDamageable(hitCollider);
        if (damageable != null && damageable.IsAlive)
        {
            damageable.TakeDamage(Damage);
            OnDamageableHit(hitCollider, hitPoint, damageable);
        }

        DestroyProjectile();
    }

    protected virtual void OnDamageableHit(Collider hitCollider, Vector3 hitPoint, IDamageable damageable)
    {
    }
}
