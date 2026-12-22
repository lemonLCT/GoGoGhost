using UnityEngine;

public interface IProjectileImpactEffect
{
    void ApplyImpactEffect(Collider hitCollider, Vector3 hitPoint, IDamageable damageable);
}

[RequireComponent(typeof(Collider))]
public class Bullet : Projectile
{
    private int remainingPierceHits = 1;

    public void Initialize(float damage, float speed, float lifetime, LayerMask hitLayers, Transform ownerRoot)
    {
        Initialize(damage, speed, lifetime, hitLayers, ownerRoot, 1);
    }

    public void Initialize(float damage, float speed, float lifetime, LayerMask hitLayers, Transform ownerRoot, int piercingCount)
    {
        InitializeProjectile(damage, speed, lifetime, hitLayers, ownerRoot);
        remainingPierceHits = Mathf.Max(1, piercingCount);
        PreparePiercing(remainingPierceHits);
    }

    public override void OnPoolReturn()
    {
        remainingPierceHits = 1;
        base.OnPoolReturn();
    }

    protected override void OnValidImpact(Collider hitCollider, Vector3 hitPoint)
    {
        IDamageable damageable = GetDamageable(hitCollider);
        if (damageable == null || !damageable.IsAlive)
        {
            DestroyProjectile();
            return;
        }

        // 同一发穿透弹的射线与物理回调可能先后碰到同一个目标。
        if (remainingPierceHits > 1) PiercedTargets.Add(damageable);
        damageable.TakeDamage(new DamageInfo(Damage, Instigator));
        OnDamageableHit(hitCollider, hitPoint, damageable);

        remainingPierceHits--;
        if (remainingPierceHits <= 0)
        {
            DestroyProjectile();
        }
    }

    protected virtual void OnDamageableHit(Collider hitCollider, Vector3 hitPoint, IDamageable damageable)
    {
    }
}
