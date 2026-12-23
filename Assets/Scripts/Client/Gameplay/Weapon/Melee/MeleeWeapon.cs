using UnityEngine;

[RequireComponent(typeof(WeaponCardSlots))]
public sealed class MeleeWeapon : WeaponBase
{
    private const float DefaultDamage = 80f;
    private const float DefaultShotsPerSecond = 5f;
    private const float DefaultAttackRange = 2f;
    private const int DefaultPiercingCount = int.MaxValue;

    [Header("近战")]
    [SerializeField, Min(0f)] private float damage = DefaultDamage;              // 单次近战命中的基础伤害。
    [SerializeField, Min(0.01f)] private float attackRange = DefaultAttackRange; // 从攻击点向前检测的距离。
    [SerializeField, Min(0.01f)] private float hitRadius = 0.75f;                // 近战检测球半径。
    [SerializeField, Min(0f)] private float recoilImpulse = 0f;                  // 攻击时施加给玩家的反向冲量。
    [SerializeField] private Transform attackPoint;                              // 近战检测起点，未设置时使用武器自身。
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers; // 可被近战命中的目标层。

    private WeaponCardSlots cardSlots;

    protected override void Awake()
    {
        ResolveCardSlots();
        ApplyMeleeStats();
        base.Awake();
    }

    private void OnEnable()
    {
        ResolveCardSlots();
        cardSlots.CardsChanged += HandleCardsChanged;
    }

    private void OnDisable()
    {
        if (cardSlots != null)
        {
            cardSlots.CardsChanged -= HandleCardsChanged;
        }
    }

    private void Reset()
    {
        ResolveCardSlots();
        ApplyMeleeStats();
    }

    private void OnValidate()
    {
        ApplyMeleeStats();
    }

    protected override void FireShot()
    {
        Transform origin = attackPoint != null ? attackPoint : transform;
        float effectiveDamage = GetEffectiveDamage();
        float effectiveAttackRange = GetConfiguredAttackRange(attackRange);
        int remainingHits = GetConfiguredPiercingCount(DefaultPiercingCount);
        RaycastHit[] hits = Physics.SphereCastAll(
            origin.position,
            hitRadius,
            origin.forward,
            effectiveAttackRange,
            hitLayers,
            QueryTriggerInteraction.Collide);

        Transform ownerRoot = transform.root;
        for (int i = 0; i < hits.Length && remainingHits > 0; i++)
        {
            Collider hitCollider = hits[i].collider;
            if (hitCollider == null || hitCollider.transform.root == ownerRoot || !WeaponHitQuery.IsBodyOrObstacle(hitCollider))
            {
                continue;
            }

            IDamageable damageable = hitCollider.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive)
            {
                continue;
            }

            damageable.TakeDamage(new DamageInfo(effectiveDamage, ownerRoot.gameObject));
            remainingHits--;
        }

        NotifyRecoilImpulse(origin.forward);
    }

    private void ApplyMeleeStats()
    {
        ResolveCardSlots();
        ConfigureCardSlots(cardSlots);

        float baseShotsPerSecond = GetConfiguredShotsPerSecond(DefaultShotsPerSecond);
        float cardModifiedShotsPerSecond = cardSlots != null
            ? cardSlots.ModifyShotsPerSecond(baseShotsPerSecond)
            : baseShotsPerSecond;
        float effectiveShotsPerSecond = ApplyOwnerFireRateMultiplier(cardModifiedShotsPerSecond);

        SetFireMode(FireMode.SemiAuto);
        ConfigureFireStats(1, 1, 1, 0f, effectiveShotsPerSecond);
        ConfigureRecoil(GetConfiguredRecoilImpulse(recoilImpulse));
    }

    private void ResolveCardSlots()
    {
        if (cardSlots != null)
        {
            return;
        }

        cardSlots = GetComponent<WeaponCardSlots>();
        if (cardSlots == null)
        {
            cardSlots = gameObject.AddComponent<WeaponCardSlots>();
        }
    }

    private void HandleCardsChanged()
    {
        ApplyMeleeStats();
    }

    private float GetEffectiveDamage()
    {
        float baseDamage = GetConfiguredDamage(damage);
        float cardModifiedDamage = cardSlots != null ? cardSlots.ModifyDamage(baseDamage) : baseDamage;
        return ApplyOwnerDamageMultiplier(cardModifiedDamage);
    }

    protected override void OnRuntimeStatsChanged()
    {
        ApplyMeleeStats();
    }
}
