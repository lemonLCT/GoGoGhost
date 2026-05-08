using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class BasicMeleeEnemy : EnemyBase
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private string fallbackTargetTag = "Player";

    [Header("Melee Attack")]
    [SerializeField, Min(0f)] private float attackRange = 1.5f;
    [SerializeField, Min(0f)] private float attackDamage = 10f;
    [SerializeField, Min(0.01f)] private float attackCooldown = 1f;
    [SerializeField] private bool logMissingDamageReceiver = false;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float stoppingDistance = 1.2f;
    [SerializeField, Min(0f)] private float turnSpeed = 720f;

    private NavMeshAgent agent;
    private float nextAttackTime;
    private bool hasWarnedAgentOffNavMesh;

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    public float AttackRange => attackRange;
    public float AttackDamage => attackDamage;
    public float AttackCooldown => attackCooldown;
    public float StoppingDistance => stoppingDistance;
    public float TurnSpeed => turnSpeed;

    protected override void Awake()
    {
        base.Awake();
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = true;
        TryAssignFallbackTarget();
    }

    protected virtual void Update()
    {
        if (!IsAlive)
        {
            return;
        }

        if (target == null)
        {
            TryAssignFallbackTarget();
        }

        UpdateMovementAndAttack();
    }

    protected virtual void OnValidate()
    {
        attackRange = Mathf.Max(0f, attackRange);
        attackDamage = Mathf.Max(0f, attackDamage);
        attackCooldown = Mathf.Max(0.01f, attackCooldown);
        stoppingDistance = Mathf.Max(0f, stoppingDistance);
        turnSpeed = Mathf.Max(0f, turnSpeed);
    }

    protected virtual void OnMeleeAttack()
    {
    }

    protected virtual void OnMeleeAttackHit(Transform hitTarget, bool damageApplied)
    {
        if (!damageApplied && logMissingDamageReceiver)
        {
            Debug.Log($"{name} hit {hitTarget.name}, but no IDamageable was found.", this);
        }
    }

    private void UpdateMovementAndAttack()
    {
        if (!agent.isOnNavMesh)
        {
            WarnAgentOffNavMeshOnce();
            return;
        }

        agent.speed = CurrentMoveSpeed;
        agent.angularSpeed = turnSpeed;
        agent.stoppingDistance = Mathf.Min(stoppingDistance, attackRange);

        if (!CanMove)
        {
            agent.isStopped = true;
            return;
        }

        if (target == null)
        {
            agent.isStopped = true;
            return;
        }

        float sqrDistance = GetHorizontalSqrDistanceToTarget();
        float attackRangeSqr = attackRange * attackRange;
        bool isInAttackRange = sqrDistance <= attackRangeSqr;

        agent.isStopped = false;
        agent.SetDestination(target.position);

        if (CanAct && isInAttackRange)
        {
            agent.isStopped = true;
            TryMeleeAttack();
        }
    }

    private float GetHorizontalSqrDistanceToTarget()
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        return toTarget.sqrMagnitude;
    }

    private void TryMeleeAttack()
    {
        if (Time.time < nextAttackTime)
        {
            return;
        }

        nextAttackTime = Time.time + attackCooldown;
        OnMeleeAttack();

        bool damageApplied = TryDamageTarget();
        OnMeleeAttackHit(target, damageApplied);
    }

    private bool TryDamageTarget()
    {
        if (target == null || attackDamage <= 0f)
        {
            return false;
        }

        IDamageable damageable = target.GetComponentInParent<IDamageable>();
        if (damageable == null || !damageable.IsAlive)
        {
            return false;
        }

        damageable.TakeDamage(attackDamage);
        return true;
    }

    private void TryAssignFallbackTarget()
    {
        if (string.IsNullOrEmpty(fallbackTargetTag) || fallbackTargetTag.Trim().Length == 0)
        {
            return;
        }

        try
        {
            GameObject fallbackTarget = GameObject.FindGameObjectWithTag(fallbackTargetTag);
            if (fallbackTarget != null)
            {
                target = fallbackTarget.transform;
            }
        }
        catch (UnityException)
        {
        }
    }

    private void WarnAgentOffNavMeshOnce()
    {
        if (hasWarnedAgentOffNavMesh)
        {
            return;
        }

        Debug.LogWarning($"{name} has a NavMeshAgent, but it is not placed on a NavMesh.", this);
        hasWarnedAgentOffNavMesh = true;
    }
}
