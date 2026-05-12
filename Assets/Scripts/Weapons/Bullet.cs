using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Bullet : MonoBehaviour
{
    private float damage;
    private float speed;
    private float lifetime;
    private LayerMask hitLayers;
    private Transform ownerRoot;
    private float aliveTime;
    private bool hasInitialized;

    public void Initialize(float damage, float speed, float lifetime, LayerMask hitLayers, Transform ownerRoot)
    {
        this.damage = damage;
        this.speed = speed;
        this.lifetime = lifetime;
        this.hitLayers = hitLayers;
        this.ownerRoot = ownerRoot;
        hasInitialized = true;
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
            Destroy(gameObject);
            return;
        }

        Vector3 movement = transform.forward * speed * Time.deltaTime;
        if (TryGetHit(movement.magnitude, out RaycastHit hit))
        {
            HandleHit(hit.collider);
            transform.position = hit.point;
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
        if (!hasInitialized || hitCollider == null || IsOwnerCollider(hitCollider) || !IsInHitLayers(hitCollider.gameObject.layer))
        {
            return;
        }

        IDamageable damageable = hitCollider.GetComponentInParent<IDamageable>();
        if (damageable != null && damageable.IsAlive)
        {
            damageable.TakeDamage(damage);
        }

        Destroy(gameObject);
    }

    private bool TryGetHit(float distance, out RaycastHit hit)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            transform.position,
            transform.forward,
            distance,
            hitLayers,
            QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

        foreach (RaycastHit candidate in hits)
        {
            if (IsOwnerCollider(candidate.collider))
            {
                continue;
            }

            hit = candidate;
            return true;
        }

        hit = new RaycastHit();
        return false;
    }

    private bool IsOwnerCollider(Collider hitCollider)
    {
        return ownerRoot != null && hitCollider.transform.root == ownerRoot;
    }

    private bool IsInHitLayers(int layer)
    {
        return (hitLayers.value & (1 << layer)) != 0;
    }
}
