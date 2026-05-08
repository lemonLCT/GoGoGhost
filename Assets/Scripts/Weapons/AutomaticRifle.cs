using UnityEngine;

public class AutomaticRifle : WeaponBase
{
    [Header("Rifle")]
    [SerializeField, Min(0f)] private float damage = 12f;
    [SerializeField, Min(0.01f)] private float range = 60f;
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
    [SerializeField] private Transform muzzle;
    [SerializeField] private bool showDebugRay = false;

    protected override void Awake()
    {
        SetFireMode(FireMode.FullAuto);
        base.Awake();
    }

    private void Reset()
    {
        SetFireMode(FireMode.FullAuto);
    }

    protected override void FireShot()
    {
        Transform firePoint = muzzle != null ? muzzle : transform;
        Ray ray = new Ray(firePoint.position, firePoint.forward);

        if (showDebugRay)
        {
            Debug.DrawRay(ray.origin, ray.direction * range, Color.red, 0.1f);
        }

        if (!Physics.Raycast(ray, out RaycastHit hit, range, hitLayers, QueryTriggerInteraction.Ignore))
        {
            OnShotMissed(ray);
            return;
        }

        IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
        if (damageable != null && damageable.IsAlive)
        {
            damageable.TakeDamage(damage);
            OnShotHit(hit, true);
            return;
        }

        if (showDebugRay)
        {
            Debug.Log($"{name} hit {hit.collider.name}, but no IDamageable was found.", this);
        }

        OnShotHit(hit, false);
    }

    protected virtual void OnShotHit(RaycastHit hit, bool damageApplied)
    {
    }

    protected virtual void OnShotMissed(Ray ray)
    {
    }
}
