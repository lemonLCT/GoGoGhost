using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EnemyRangedProjectile : MonoBehaviour, IPoolable
{
    private static readonly RaycastHit[] ContinuousHits = new RaycastHit[12];

    private float damage;
    private float speed;
    private float lifetime;
    private float aliveTime;
    private LayerMask hitLayers;
    private Transform ownerRoot;
    private bool ignoreEnemyDamageables;
    private bool hasInitialized;

    public void InitializeEnemyProjectile(
        float damage,
        float speed,
        float lifetime,
        LayerMask hitLayers,
        Transform ownerRoot,
        bool ignoreEnemyDamageables = true)
    {
        this.damage = Mathf.Max(0f, damage);
        this.speed = Mathf.Max(0f, speed);
        this.lifetime = Mathf.Max(0.01f, lifetime);
        this.hitLayers = hitLayers;
        this.ownerRoot = ownerRoot;
        this.ignoreEnemyDamageables = ignoreEnemyDamageables;
        aliveTime = 0f;
        hasInitialized = true;
    }

    public void OnPoolRent()
    {
        aliveTime = 0f;
        hasInitialized = false;
    }

    public void OnPoolReturn()
    {
        aliveTime = 0f;
        ownerRoot = null;
        hasInitialized = false;
    }

    private void Update()
    {
        if (!hasInitialized)
        {
            return;
        }

        aliveTime += Time.deltaTime;
        if (aliveTime >= lifetime)
        {
            DestroyProjectile();
            return;
        }

        Vector3 movement = transform.forward * speed * Time.deltaTime;
        if (TryGetContinuousHit(movement.magnitude, out RaycastHit hit))
        {
            transform.position = hit.point;
            HandleHit(hit.collider);
            return;
        }

        transform.position += movement;
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleHit(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.collider);
    }

    private void HandleHit(Collider hitCollider)
    {
        if (!CanHitCollider(hitCollider))
        {
            return;
        }

        IDamageable damageable = hitCollider.GetComponentInParent<IDamageable>();
        if (damageable != null && damageable.IsAlive)
        {
            GameObject instigator = ownerRoot != null ? ownerRoot.gameObject : null;
            damageable.TakeDamage(new DamageInfo(damage, instigator));
        }

        DestroyProjectile();
    }

    private bool TryGetContinuousHit(float distance, out RaycastHit hit)
    {
        int hitCount = Physics.RaycastNonAlloc(
            transform.position,
            transform.forward,
            ContinuousHits,
            distance,
            hitLayers,
            QueryTriggerInteraction.Ignore);

        System.Array.Sort(ContinuousHits, 0, hitCount, RaycastHitDistanceComparer.Instance);
        for (int i = 0; i < hitCount; i++)
        {
            if (CanHitCollider(ContinuousHits[i].collider))
            {
                hit = ContinuousHits[i];
                return true;
            }
        }

        hit = default;
        return false;
    }

    private bool CanHitCollider(Collider hitCollider)
    {
        if (!hasInitialized || hitCollider == null)
        {
            return false;
        }

        if ((hitLayers.value & (1 << hitCollider.gameObject.layer)) == 0)
        {
            return false;
        }

        if (ownerRoot != null && hitCollider.transform.root == ownerRoot)
        {
            return false;
        }

        return !ignoreEnemyDamageables || hitCollider.GetComponentInParent<EnemyBase>() == null;
    }

    private void DestroyProjectile()
    {
        PooledObject pooledObject = GetComponent<PooledObject>();
        if (pooledObject != null)
        {
            pooledObject.Release();
            return;
        }

        Destroy(gameObject);
    }

    private sealed class RaycastHitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
    {
        public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();

        public int Compare(RaycastHit left, RaycastHit right)
        {
            return left.distance.CompareTo(right.distance);
        }
    }
}
