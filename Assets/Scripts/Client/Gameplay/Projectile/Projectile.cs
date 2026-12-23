using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public abstract class Projectile : MonoBehaviour, IPoolable
{
    protected float Damage { get; private set; }
    protected float Speed { get; private set; }
    protected float Lifetime { get; private set; }
    protected LayerMask HitLayers { get; private set; }
    protected Transform OwnerRoot { get; private set; }
    protected GameObject Instigator => OwnerRoot != null ? OwnerRoot.gameObject : null;
    protected bool HasInitialized { get; private set; }

    private float aliveTime;
    private PooledObject pooledObject;
    protected HashSet<IDamageable> PiercedTargets { get; private set; }

    protected void PreparePiercing(int count)
    {
        if (count > 1) PiercedTargets ??= new HashSet<IDamageable>();
        PiercedTargets?.Clear();
    }

    protected virtual bool IsTerminated => false;

    protected void InitializeProjectile(float damage, float speed, float lifetime, LayerMask hitLayers, Transform ownerRoot)
    {
        Damage = damage;
        Speed = speed;
        Lifetime = lifetime;
        HitLayers = hitLayers;
        OwnerRoot = ownerRoot;
        aliveTime = 0f;
        HasInitialized = true;
#if UNITY_EDITOR
        CombatTelemetry.Observer?.Launch(this, ownerRoot, speed);
#endif
    }

    public virtual void OnPoolRent()
    {
        // 对象池会在实例 Awake 之后补挂 PooledObject。
        if (!pooledObject) pooledObject = GetComponent<PooledObject>();
        aliveTime = 0f;
        HasInitialized = false;
    }

    public virtual void OnPoolReturn()
    {
        aliveTime = 0f;
        HasInitialized = false;
        OwnerRoot = null;
        PiercedTargets?.Clear();
    }

    protected virtual void Update()
    {
        if (!HasInitialized || IsTerminated)
        {
            return;
        }

        aliveTime += Time.deltaTime;
        if (aliveTime >= Lifetime)
        {
            OnLifetimeExpired();
            return;
        }

        Vector3 movement = transform.forward * Speed * Time.deltaTime;
#if UNITY_EDITOR
        CombatTelemetry.Observer?.Travel(this, transform.position, movement);
#endif
        if (TryGetContinuousHit(movement.magnitude, out RaycastHit hit))
        {
            transform.position = hit.point;
            HandleColliderEntry(hit.collider, hit.point, "sweep");
            return;
        }

        transform.position += movement;
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        HandleColliderEntry(other, transform.position, "trigger");
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        Vector3 hitPoint = collision.contactCount > 0
            ? collision.GetContact(0).point
            : transform.position;

        HandleColliderEntry(collision.collider, hitPoint, "collision");
    }

    protected abstract void OnValidImpact(Collider hitCollider, Vector3 hitPoint);

    protected virtual void OnLifetimeExpired()
    {
        DestroyProjectile();
    }

    protected void DestroyProjectile()
    {
        HasInitialized = false;
        if (pooledObject != null)
        {
            pooledObject.Release();
            return;
        }

        Destroy(gameObject);
    }

    protected bool TryDamage(Collider hitCollider)
    {
        IDamageable damageable = GetDamageable(hitCollider);
        if (damageable == null || !damageable.IsAlive)
        {
            return false;
        }

        damageable.TakeDamage(new DamageInfo(Damage, Instigator));
        return true;
    }

    protected IDamageable GetDamageable(Collider hitCollider)
    {
        return hitCollider != null
            ? hitCollider.GetComponentInParent<IDamageable>()
            : null;
    }

    protected bool IsOwnerCollider(Collider hitCollider)
    {
        return OwnerRoot != null && hitCollider != null && hitCollider.transform.root == OwnerRoot;
    }

    protected bool IsInHitLayers(int layer)
    {
        return (HitLayers.value & (1 << layer)) != 0;
    }

    protected bool CanHitCollider(Collider hitCollider)
    {
        return HasInitialized
            && !IsTerminated
            && hitCollider != null
            && !IsOwnerCollider(hitCollider)
            && IsInHitLayers(hitCollider.gameObject.layer)
            && WeaponHitQuery.IsBodyOrObstacle(hitCollider)
            && !(PiercedTargets is { Count: > 0 } && PiercedTargets.Contains(GetDamageable(hitCollider)));
    }

    private void HandleColliderEntry(Collider hitCollider, Vector3 hitPoint, string source)
    {
        if (!CanHitCollider(hitCollider))
        {
            return;
        }

#if UNITY_EDITOR
        CombatTelemetry.Observer?.Impact(this, hitCollider, source);
#endif
        OnValidImpact(hitCollider, hitPoint);
    }

    private bool TryGetContinuousHit(float distance, out RaycastHit hit)
    {
        return WeaponHitQuery.Nearest(new Ray(transform.position, transform.forward), distance,
            HitLayers, OwnerRoot, out hit, PiercedTargets);
    }
}
