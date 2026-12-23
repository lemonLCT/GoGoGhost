using System.Collections.Generic;
using UnityEngine;

public sealed class WeaponCardShotContext
{
    private readonly List<Vector3> projectileDirections = new List<Vector3>(1);

    public WeaponCardShotContext(Vector3 baseDirection)
        : this(baseDirection, null)
    {
    }

    public WeaponCardShotContext(Vector3 baseDirection, Bullet bulletPrefab)
    {
        BaseDirection = baseDirection.sqrMagnitude > 0.0001f ? baseDirection.normalized : Vector3.forward;
        BulletPrefab = bulletPrefab;
        projectileDirections.Add(BaseDirection);
    }

    public Vector3 BaseDirection { get; }
    public Bullet BulletPrefab { get; private set; }
    public int ProjectileCount => projectileDirections.Count;

    public Vector3 GetProjectileDirection(int index)
    {
        if (index < 0 || index >= projectileDirections.Count)
        {
            return BaseDirection;
        }

        return projectileDirections[index];
    }

    public void SetBulletPrefab(Bullet bulletPrefab)
    {
        if (bulletPrefab != null)
        {
            BulletPrefab = bulletPrefab;
        }
    }

    public void SetHorizontalSpread(int projectileCount, float angleStep)
    {
        projectileDirections.Clear();

        int count = Mathf.Max(1, projectileCount);
        float step = Mathf.Max(0f, angleStep);
        if (count <= 1 || step <= 0f)
        {
            projectileDirections.Add(BaseDirection);
            return;
        }

        float centerOffset = (count - 1) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            float angle = (i - centerOffset) * step;
            projectileDirections.Add((Quaternion.AngleAxis(angle, Vector3.up) * BaseDirection).normalized);
        }
    }
}
