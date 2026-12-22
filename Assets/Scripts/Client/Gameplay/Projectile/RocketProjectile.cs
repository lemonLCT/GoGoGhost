using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class RocketProjectile : Projectile
{
    private float explosionRadius;
    private bool hasExploded;

    protected override bool IsTerminated => hasExploded;

    public void Initialize(
        float damage,
        float explosionRadius,
        float speed,
        float lifetime,
        LayerMask hitLayers,
        Transform ownerRoot)
    {
        this.explosionRadius = explosionRadius;
        hasExploded = false;
        InitializeProjectile(damage, speed, lifetime, hitLayers, ownerRoot);
    }

    protected override void OnValidImpact(Collider hitCollider, Vector3 hitPoint)
    {
        Explode(hitPoint);
    }

    protected override void OnLifetimeExpired()
    {
        Explode(transform.position);
    }

    private void DamageTargetsInRadius(Vector3 explosionPoint)
    {
        if (Damage <= 0f || explosionRadius <= 0f)
        {
            return;
        }

        Collider[] colliders = Physics.OverlapSphere(
            explosionPoint,
            explosionRadius,
            HitLayers,
            QueryTriggerInteraction.Collide);

        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();
        foreach (Collider hitCollider in colliders)
        {
            if (hitCollider == null || IsOwnerCollider(hitCollider) || !WeaponHitQuery.IsBodyOrObstacle(hitCollider))
            {
                continue;
            }

            IDamageable damageable = hitCollider.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive || damagedTargets.Contains(damageable))
            {
                continue;
            }

            damageable.TakeDamage(new DamageInfo(Damage, Instigator));
            damagedTargets.Add(damageable);
        }
    }

    private void Explode(Vector3 explosionPoint)
    {
        if (hasExploded)
        {
            return;
        }

        hasExploded = true;
        DamageTargetsInRadius(explosionPoint);
        DestroyProjectile();
    }
}
