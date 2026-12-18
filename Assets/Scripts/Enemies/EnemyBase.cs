using System;
using UnityEngine;

[RequireComponent(typeof(EnemyStatusController))]
public abstract class EnemyBase : MonoBehaviour, IDamageable, IPoolable
{
    [Header("Health")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 3f;

    private EnemyStatusController statusController;
    private Collider[] physicalColliders;
    private float currentHealth;
    private bool isDead;
    private GameObject lastDamageInstigator;

    public event Action<EnemyBase> Died;

    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public float MoveSpeed => moveSpeed;
    public float CurrentMoveSpeed => CanMove ? moveSpeed * Status.SpeedMultiplier : 0f;
    public bool IsAlive => !isDead;
    public bool CanAct => IsAlive && Status.CanAct;
    public bool CanMove => IsAlive && Status.CanAct;
    public EnemyStatusController Status => statusController;
    public GameObject LastDamageInstigator => lastDamageInstigator;

    protected virtual void Awake()
    {
        statusController = GetComponent<EnemyStatusController>();
        physicalColliders = GetComponentsInChildren<Collider>(true);
        currentHealth = maxHealth;
    }

    public virtual void OnPoolRent()
    {
        currentHealth = maxHealth;
        isDead = false;
        lastDamageInstigator = null;
        Status.ClearAllStatuses();
    }

    public virtual void OnPoolReturn()
    {
        lastDamageInstigator = null;
        Status.ClearAllStatuses();
    }

    public virtual void TakeDamage(float damage)
    {
        TakeDamage(new DamageInfo(damage, null));
    }

    public virtual void TakeDamage(DamageInfo damageInfo)
    {
        if (isDead || damageInfo.Amount <= 0f)
        {
            return;
        }

        float previousHealth = currentHealth;
        currentHealth = Mathf.Max(0f, currentHealth - damageInfo.Amount);
        float actualDamage = previousHealth - currentHealth;
        if (actualDamage > 0f)
        {
            lastDamageInstigator = damageInfo.Instigator;
#if UNITY_EDITOR
            CombatTelemetry.Observer?.Damage(this, previousHealth, lastDamageInstigator);
#endif
        }

        Debug.Log($"Enemy {name} took {actualDamage} damage. Health: {currentHealth}/{maxHealth}", this);
        OnDamaged(damageInfo.Amount);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public virtual void Heal(float amount)
    {
        if (isDead || amount <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealed(amount);
    }

    public virtual void ApplySlow(float duration, float speedMultiplier)
    {
        Status.ApplySlow(duration, speedMultiplier);
    }

    public virtual void ApplyStun(float duration)
    {
        Status.ApplyStun(duration);
    }

    protected virtual void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        // 死亡监听器可能立即回收敌人并清空来源，在通知它们之前按最后一次有效伤害归属计数。
        if (lastDamageInstigator)
            lastDamageInstigator.GetComponentInParent<PlayerController>(true)?.RecordKill();
        Status.ClearAllStatuses();
#if UNITY_EDITOR
        CombatTelemetry.Observer?.Death(this, lastDamageInstigator);
#endif
        Died?.Invoke(this);
        OnDied();
    }

    protected virtual void OnDamaged(float damage)
    {
    }

    protected virtual void OnHealed(float amount)
    {
    }

    protected virtual void OnDied()
    {
        PooledObject pooledObject = GetComponent<PooledObject>();
        if (pooledObject != null)
        {
            pooledObject.Release();
            return;
        }

        gameObject.SetActive(false);
    }

    protected void IgnorePhysicalCollisionWith(Transform other)
    {
        if (other == null)
        {
            return;
        }

        if (physicalColliders == null)
        {
            physicalColliders = GetComponentsInChildren<Collider>(true);
        }

        Collider[] otherColliders = other.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < physicalColliders.Length; i++)
        {
            Collider ownCollider = physicalColliders[i];
            if (ownCollider == null)
            {
                continue;
            }

            for (int j = 0; j < otherColliders.Length; j++)
            {
                Collider otherCollider = otherColliders[j];
                if (otherCollider == null || otherCollider == ownCollider)
                {
                    continue;
                }

                Physics.IgnoreCollision(ownCollider, otherCollider, true);
            }
        }
    }
}
