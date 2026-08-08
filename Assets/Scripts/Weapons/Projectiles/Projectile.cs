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
    }

    public virtual void OnPoolRent()
    {
        aliveTime = 0f;
        HasInitialized = false;
    }

    public virtual void OnPoolReturn()
    {
        aliveTime = 0f;
        HasInitialized = false;
        OwnerRoot = null;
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
        if (TryGetContinuousHit(movement.magnitude, out RaycastHit hit))
        {
            transform.position = hit.point;
            HandleColliderEntry(hit.collider, hit.point);
            return;
        }

        transform.position += movement;
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        HandleColliderEntry(other, transform.position);
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        Vector3 hitPoint = collision.contactCount > 0
            ? collision.GetContact(0).point
            : transform.position;

        HandleColliderEntry(collision.collider, hitPoint);
    }

    protected abstract void OnValidImpact(Collider hitCollider, Vector3 hitPoint);

    protected virtual void OnLifetimeExpired()
    {
        DestroyProjectile();
    }

    protected void DestroyProjectile()
    {
        PooledObject pooledObject = GetComponent<PooledObject>();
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
            && IsInHitLayers(hitCollider.gameObject.layer);
    }

    private void HandleColliderEntry(Collider hitCollider, Vector3 hitPoint)
    {
        if (!CanHitCollider(hitCollider))
        {
            return;
        }

        OnValidImpact(hitCollider, hitPoint);
    }

    private bool TryGetContinuousHit(float distance, out RaycastHit hit)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            transform.position,
            transform.forward,
            distance,
            HitLayers,
            QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

        foreach (RaycastHit candidate in hits)
        {
            if (CanHitCollider(candidate.collider))
            {
                hit = candidate;
                return true;
            }
        }

        hit = new RaycastHit();
        return false;
    }
}
