using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class EnemyStatusController : MonoBehaviour
{
    private readonly List<EnemyStatusEffect> activeEffects = new List<EnemyStatusEffect>();

    private IDamageable damageable;

    public bool IsStunned { get; private set; }
    public bool CanAct => !IsStunned;
    public float SpeedMultiplier { get; private set; } = 1f;
    public bool HasAnyStatus => activeEffects.Count > 0;

    private void Awake()
    {
        damageable = GetComponent<IDamageable>();
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            activeEffects[i].Tick(deltaTime, damageable);
            activeEffects[i].RemainingDuration -= deltaTime;
            if (activeEffects[i].RemainingDuration <= 0f)
            {
                activeEffects.RemoveAt(i);
            }
        }

        RecalculateStatusValues();
    }

    public void ApplyBurn(float duration, float damagePerSecond)
    {
        ApplyBurn(duration, damagePerSecond, null);
    }

    public void ApplyBurn(float duration, float damagePerSecond, GameObject instigator)
    {
        if (duration <= 0f || damagePerSecond <= 0f)
        {
            return;
        }

        activeEffects.Add(new EnemyStatusEffect(
            EnemyStatusType.Burn,
            duration,
            1f,
            damagePerSecond,
            instigator));
        RecalculateStatusValues();
    }

    public void ApplySlow(float duration, float speedMultiplier)
    {
        if (duration <= 0f)
        {
            return;
        }

        activeEffects.Add(new EnemyStatusEffect(
            EnemyStatusType.Slow,
            duration,
            Mathf.Clamp01(speedMultiplier)));
        RecalculateStatusValues();
    }

    public void ApplyStun(float duration)
    {
        if (duration <= 0f)
        {
            return;
        }

        activeEffects.Add(new EnemyStatusEffect(EnemyStatusType.Stun, duration, 0f));
        RecalculateStatusValues();
    }

    public void ClearStatus(EnemyStatusType statusType)
    {
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            if (activeEffects[i].Type == statusType)
            {
                activeEffects.RemoveAt(i);
            }
        }

        RecalculateStatusValues();
    }

    public void ClearAllStatuses()
    {
        activeEffects.Clear();
        RecalculateStatusValues();
    }

    public bool HasStatus(EnemyStatusType statusType)
    {
        for (int i = 0; i < activeEffects.Count; i++)
        {
            if (activeEffects[i].Type == statusType)
            {
                return true;
            }
        }

        return false;
    }

    private void RecalculateStatusValues()
    {
        bool isStunned = false;
        float speedMultiplier = 1f;

        for (int i = 0; i < activeEffects.Count; i++)
        {
            EnemyStatusEffect effect = activeEffects[i];
            switch (effect.Type)
            {
                case EnemyStatusType.Stun:
                    isStunned = true;
                    break;
                case EnemyStatusType.Slow:
                    speedMultiplier = Mathf.Min(speedMultiplier, effect.SpeedMultiplier);
                    break;
            }
        }

        IsStunned = isStunned;
        SpeedMultiplier = isStunned ? 0f : speedMultiplier;
    }

    private sealed class EnemyStatusEffect
    {
        public EnemyStatusEffect(
            EnemyStatusType type,
            float duration,
            float speedMultiplier,
            float damagePerSecond = 0f,
            GameObject instigator = null)
        {
            Type = type;
            RemainingDuration = duration;
            SpeedMultiplier = speedMultiplier;
            DamagePerSecond = damagePerSecond;
            Instigator = instigator;
        }

        public EnemyStatusType Type { get; }
        public float RemainingDuration { get; set; }
        public float SpeedMultiplier { get; }
        private float DamagePerSecond { get; }
        private GameObject Instigator { get; }

        public void Tick(float deltaTime, IDamageable damageable)
        {
            if (Type != EnemyStatusType.Burn || damageable == null || !damageable.IsAlive)
            {
                return;
            }

            damageable.TakeDamage(new DamageInfo(DamagePerSecond * deltaTime, Instigator));
        }
    }
}
