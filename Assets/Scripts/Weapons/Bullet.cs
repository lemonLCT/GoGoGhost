using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Bullet : Projectile
{
    public void Initialize(float damage, float speed, float lifetime, LayerMask hitLayers, Transform ownerRoot)
    {
        InitializeProjectile(damage, speed, lifetime, hitLayers, ownerRoot);
    }

    protected override void OnValidImpact(Collider hitCollider, Vector3 hitPoint)
    {
        TryDamage(hitCollider);
        DestroyProjectile();
    }
}
