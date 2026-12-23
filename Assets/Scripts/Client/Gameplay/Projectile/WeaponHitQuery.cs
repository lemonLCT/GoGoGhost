using System.Collections.Generic;
using UnityEngine;

internal static class WeaponHitQuery
{
    // 由主线程同步查询并立即选出最近命中。满缓冲区时 PhysX 不保证已返回最近点。
    private static RaycastHit[] hits = new RaycastHit[32];

    public static bool IsBodyOrObstacle(Collider collider)
    {
        // 飞行恶魔的本体是触发器。只接受与伤害组件同节点的触发器，排除拾取区和子节点感应区。
        return !collider.isTrigger ||
            (collider.TryGetComponent(out IDamageable damageable) && damageable.IsAlive);
    }

    public static bool Nearest(Ray ray, float distance, LayerMask layers, Transform ownerRoot,
        out RaycastHit hit, HashSet<IDamageable> pierced = null)
    {
        int count;
        while ((count = Physics.RaycastNonAlloc(ray, hits, distance, layers, QueryTriggerInteraction.Collide)) == hits.Length)
        {
            System.Array.Resize(ref hits, hits.Length * 2);
        }

        hit = default;
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit candidate = hits[i];
            Collider collider = candidate.collider;
            if (!collider || candidate.distance >= nearest || collider.transform.root == ownerRoot ||
                !IsBodyOrObstacle(collider)) continue;
            if (pierced is { Count: > 0 } && pierced.Contains(collider.GetComponentInParent<IDamageable>())) continue;
            hit = candidate;
            nearest = candidate.distance;
        }
        return nearest < float.PositiveInfinity;
    }
}
