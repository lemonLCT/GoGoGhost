#if UNITY_EDITOR
using UnityEngine;

// 只让编辑器的受管试玩订阅。正式构建不包含观察器，也不需要 Runtime 引用 Editor 程序集。
public interface ICombatObserver
{
    void Aim(Ray ray, Collider selected, Transform owner);
    void Launch(Projectile projectile, Transform owner, float speed);
    void Travel(Projectile projectile, Vector3 start, Vector3 movement);
    void Impact(Projectile projectile, Collider collider, string source);
    void Damage(EnemyBase enemy, float previousHealth, GameObject instigator);
    void Death(EnemyBase enemy, GameObject instigator);
}

public static class CombatTelemetry
{
    public static ICombatObserver Observer { get; set; }
}
#endif
