using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyStatusController))]
public class FlyingRangedEnemy : EnemyBase
{
    private enum FlyingRangedState
    {
        Idle,
        Move,
        Attack,
        Retreat,
        HitReact,
        Dead
    }

    private static readonly RaycastHit[] ObstacleHits = new RaycastHit[8];

    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private string fallbackTargetTag = "Player";

    [Header("Flight")]
    [SerializeField, Min(0.1f)] private float hoverDistance = 8f;
    [SerializeField, Min(0f)] private float minimumRetreatDistance = 4f;
    [SerializeField, Min(0f)] private float targetHeightOffset = 3f;
    [SerializeField, Min(0f)] private float verticalMoveSpeed = 4f;
    [SerializeField, Min(0f)] private float turnSpeed = 360f;
    [SerializeField, Min(0.05f)] private float arriveDistance = 0.35f;

    [Header("Obstacle Avoidance")]
    [SerializeField] private LayerMask obstacleLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0.05f)] private float obstacleCheckRadius = 0.35f;
    [SerializeField, Min(0.1f)] private float obstacleCheckDistance = 1.6f;
    [SerializeField, Min(0f)] private float obstacleLiftHeight = 1.2f;
    [SerializeField, Min(0f)] private float obstacleSideStep = 1.4f;

    [Header("Ranged Attack")]
    [SerializeField] private EnemyRangedProjectile projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField, Min(0f)] private float attackRange = 14f;
    [SerializeField, Min(0f)] private float attackDamage = 10f;
    [SerializeField, Min(0.01f)] private float attackCooldown = 1.2f;
    [SerializeField, Min(0.01f)] private float projectileSpeed = 18f;
    [SerializeField, Min(0.01f)] private float projectileLifetime = 5f;
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0f)] private float aimHeightOffset = 1f;
    [SerializeField] private bool useObjectPool = true;

    [Header("Animation State")]
    [SerializeField, Min(0f)] private float hitReactDuration = 0.12f;
    [SerializeField, Min(0f)] private float hitReactCooldown = 0.25f;

    private FlyingRangedAnimatorDriver animatorDriver;
    private FlyingRangedState currentState = FlyingRangedState.Idle;
    private float nextAttackTime;
    private float hitReactEndTime;
    private float nextHitReactTime;

    public Transform Target
    {
        get => target;
        set
        {
            target = value;
            IgnorePhysicalCollisionWith(target);
        }
    }

    protected override void Awake()
    {
        base.Awake();
        animatorDriver = GetComponent<FlyingRangedAnimatorDriver>();
        if (animatorDriver == null)
        {
            animatorDriver = gameObject.AddComponent<FlyingRangedAnimatorDriver>();
        }

        TryAssignFallbackTarget();
        ChangeState(FlyingRangedState.Idle, true);
    }

    private void Update()
    {
        if (!IsAlive)
        {
            ChangeState(FlyingRangedState.Dead);
            return;
        }

        if (target == null)
        {
            TryAssignFallbackTarget();
        }

        TickState();
    }

    private void OnValidate()
    {
        hoverDistance = Mathf.Max(0.1f, hoverDistance);
        minimumRetreatDistance = Mathf.Max(0f, Mathf.Min(minimumRetreatDistance, hoverDistance));
        targetHeightOffset = Mathf.Max(0f, targetHeightOffset);
        verticalMoveSpeed = Mathf.Max(0f, verticalMoveSpeed);
        turnSpeed = Mathf.Max(0f, turnSpeed);
        arriveDistance = Mathf.Max(0.05f, arriveDistance);
        obstacleCheckRadius = Mathf.Max(0.05f, obstacleCheckRadius);
        obstacleCheckDistance = Mathf.Max(0.1f, obstacleCheckDistance);
        obstacleLiftHeight = Mathf.Max(0f, obstacleLiftHeight);
        obstacleSideStep = Mathf.Max(0f, obstacleSideStep);
        attackRange = Mathf.Max(0f, attackRange);
        attackDamage = Mathf.Max(0f, attackDamage);
        attackCooldown = Mathf.Max(0.01f, attackCooldown);
        projectileSpeed = Mathf.Max(0.01f, projectileSpeed);
        projectileLifetime = Mathf.Max(0.01f, projectileLifetime);
        aimHeightOffset = Mathf.Max(0f, aimHeightOffset);
        hitReactDuration = Mathf.Max(0f, hitReactDuration);
        hitReactCooldown = Mathf.Max(0f, hitReactCooldown);
    }

    public override void OnPoolRent()
    {
        base.OnPoolRent();
        nextAttackTime = 0f;
        hitReactEndTime = 0f;
        nextHitReactTime = 0f;
        TryAssignFallbackTarget();
        ChangeState(FlyingRangedState.Idle, true);
    }

    public override void OnPoolReturn()
    {
        base.OnPoolReturn();
        ChangeState(FlyingRangedState.Idle, true);
    }

    protected override void OnDamaged(float damage)
    {
        base.OnDamaged(damage);

        if (currentState == FlyingRangedState.Dead || Time.time < nextHitReactTime)
        {
            return;
        }

        hitReactEndTime = Time.time + hitReactDuration;
        nextHitReactTime = Time.time + hitReactCooldown;
        ChangeState(FlyingRangedState.HitReact, true);
    }

    protected override void OnDied()
    {
        ChangeState(FlyingRangedState.Dead, true);
        base.OnDied();
    }

    private void TickState()
    {
        switch (currentState)
        {
            case FlyingRangedState.Idle:
                TickIdle();
                break;
            case FlyingRangedState.Move:
                TickMove();
                break;
            case FlyingRangedState.Attack:
                TickAttack();
                break;
            case FlyingRangedState.Retreat:
                TickRetreat();
                break;
            case FlyingRangedState.HitReact:
                TickHitReact();
                break;
            case FlyingRangedState.Dead:
                break;
        }
    }

    private void TickIdle()
    {
        if (target == null || !CanAct)
        {
            return;
        }

        FaceTarget();
        if (ShouldRetreat())
        {
            ChangeState(FlyingRangedState.Retreat);
            return;
        }

        ChangeState(IsTargetInAttackRange() ? FlyingRangedState.Attack : FlyingRangedState.Move);
    }

    private void TickMove()
    {
        if (target == null || !CanMove)
        {
            ChangeState(FlyingRangedState.Idle);
            return;
        }

        FaceTarget();
        if (ShouldRetreat())
        {
            ChangeState(FlyingRangedState.Retreat);
            return;
        }

        if (IsTargetInAttackRange() && IsNearPosition(GetHoverPosition()))
        {
            ChangeState(FlyingRangedState.Attack);
            return;
        }

        MoveTowards(GetHoverPosition());
    }

    private void TickAttack()
    {
        if (target == null || !CanAct)
        {
            ChangeState(FlyingRangedState.Idle);
            return;
        }

        FaceTarget();
        if (ShouldRetreat())
        {
            ChangeState(FlyingRangedState.Retreat);
            return;
        }

        if (!IsTargetInAttackRange())
        {
            ChangeState(FlyingRangedState.Move);
            return;
        }

        MaintainHoverHeight();
        TryFireProjectile();
    }

    private void TickRetreat()
    {
        if (target == null || !CanMove)
        {
            ChangeState(FlyingRangedState.Idle);
            return;
        }

        FaceTarget();
        MoveTowards(GetRetreatPosition());

        if (!ShouldRetreat() && IsTargetInAttackRange())
        {
            ChangeState(FlyingRangedState.Attack);
        }
    }

    private void TickHitReact()
    {
        if (Time.time >= hitReactEndTime)
        {
            ChangeState(FlyingRangedState.Idle);
        }
    }

    private void ChangeState(FlyingRangedState nextState, bool force = false)
    {
        if (!force && currentState == FlyingRangedState.Dead && nextState != FlyingRangedState.Dead)
        {
            return;
        }

        if (!force && IsHitReactLocked() && nextState != FlyingRangedState.HitReact && nextState != FlyingRangedState.Dead)
        {
            return;
        }

        if (!force && currentState == nextState)
        {
            return;
        }

        currentState = nextState;
        PlayStateAnimation(nextState);
    }

    private void PlayStateAnimation(FlyingRangedState state)
    {
        if (animatorDriver == null)
        {
            return;
        }

        switch (state)
        {
            case FlyingRangedState.Idle:
                animatorDriver.PlayIdle();
                break;
            case FlyingRangedState.Move:
                animatorDriver.PlayMove();
                break;
            case FlyingRangedState.Attack:
                animatorDriver.PlayAttack();
                break;
            case FlyingRangedState.Retreat:
                animatorDriver.PlayRetreat();
                break;
            case FlyingRangedState.HitReact:
                animatorDriver.PlayHitReact();
                break;
            case FlyingRangedState.Dead:
                animatorDriver.PlayDead();
                break;
        }
    }

    private bool IsHitReactLocked()
    {
        return currentState == FlyingRangedState.HitReact && Time.time < hitReactEndTime;
    }

    private void MoveTowards(Vector3 destination)
    {
        Vector3 adjustedDestination = GetObstacleAdjustedDestination(destination);
        Vector3 position = transform.position;
        Vector3 horizontalOffset = adjustedDestination - position;
        horizontalOffset.y = 0f;

        Vector3 horizontalStep = Vector3.ClampMagnitude(horizontalOffset, CurrentMoveSpeed * Time.deltaTime);
        float nextY = Mathf.MoveTowards(position.y, adjustedDestination.y, verticalMoveSpeed * Time.deltaTime);
        transform.position = position + horizontalStep + Vector3.up * (nextY - position.y);
    }

    private void MaintainHoverHeight()
    {
        Vector3 position = transform.position;
        float desiredY = GetDesiredFlightHeight();
        float nextY = Mathf.MoveTowards(position.y, desiredY, verticalMoveSpeed * Time.deltaTime);
        transform.position = new Vector3(position.x, nextY, position.z);
    }

    private Vector3 GetHoverPosition()
    {
        Vector3 awayFromTarget = GetAwayFromTargetDirection();
        Vector3 destination = target.position + awayFromTarget * hoverDistance;
        destination.y = GetDesiredFlightHeight();
        return destination;
    }

    private Vector3 GetRetreatPosition()
    {
        Vector3 awayFromTarget = GetAwayFromTargetDirection();
        Vector3 destination = target.position + awayFromTarget * hoverDistance;
        destination.y = GetDesiredFlightHeight();
        return destination;
    }

    private Vector3 GetAwayFromTargetDirection()
    {
        Vector3 awayFromTarget = transform.position - target.position;
        awayFromTarget.y = 0f;
        if (awayFromTarget.sqrMagnitude > 0.001f)
        {
            return awayFromTarget.normalized;
        }

        Vector3 fallback = -target.forward;
        fallback.y = 0f;
        return fallback.sqrMagnitude > 0.001f ? fallback.normalized : Vector3.back;
    }

    private Vector3 GetObstacleAdjustedDestination(Vector3 destination)
    {
        Vector3 toDestination = destination - transform.position;
        toDestination.y = 0f;
        if (toDestination.sqrMagnitude <= 0.001f)
        {
            return destination;
        }

        Vector3 direction = toDestination.normalized;
        Vector3 origin = transform.position;
        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            obstacleCheckRadius,
            direction,
            ObstacleHits,
            obstacleCheckDistance,
            obstacleLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = ObstacleHits[i].collider;
            if (IsIgnoredObstacle(hitCollider))
            {
                continue;
            }

            Vector3 sideStep = Vector3.Cross(Vector3.up, direction).normalized * obstacleSideStep;
            Vector3 adjusted = transform.position + sideStep;
            adjusted.y = Mathf.Max(destination.y, transform.position.y + obstacleLiftHeight);
            return adjusted;
        }

        return destination;
    }

    private bool IsIgnoredObstacle(Collider candidate)
    {
        if (candidate == null)
        {
            return true;
        }

        if (candidate.transform.root == transform.root)
        {
            return true;
        }

        if (target != null && candidate.transform.root == target.root)
        {
            return true;
        }

        return candidate.GetComponentInParent<EnemyBase>() != null;
    }

    private bool IsNearPosition(Vector3 position)
    {
        return Vector3.SqrMagnitude(transform.position - position) <= arriveDistance * arriveDistance;
    }

    private bool ShouldRetreat()
    {
        if (target == null || minimumRetreatDistance <= 0f)
        {
            return false;
        }

        Vector3 offset = transform.position - target.position;
        offset.y = 0f;
        return offset.sqrMagnitude < minimumRetreatDistance * minimumRetreatDistance;
    }

    private bool IsTargetInAttackRange()
    {
        if (target == null)
        {
            return false;
        }

        Vector3 firePosition = GetProjectileSpawnPosition();
        Vector3 aimPoint = GetTargetAimPoint();
        return Vector3.SqrMagnitude(aimPoint - firePosition) <= attackRange * attackRange;
    }

    private void TryFireProjectile()
    {
        if (projectilePrefab == null || Time.time < nextAttackTime)
        {
            return;
        }

        Vector3 firePosition = GetProjectileSpawnPosition();
        Vector3 aimPoint = GetTargetAimPoint();
        Vector3 direction = aimPoint - firePosition;
        if (direction.sqrMagnitude <= 0.001f)
        {
            direction = transform.forward;
        }

        Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        EnemyRangedProjectile projectile = useObjectPool
            ? ObjectPoolManager.Instance.Get(projectilePrefab, firePosition, rotation)
            : null;

        if (projectile == null)
        {
            projectile = Instantiate(projectilePrefab, firePosition, rotation);
        }

        projectile.InitializeEnemyProjectile(
            attackDamage,
            projectileSpeed,
            projectileLifetime,
            hitLayers,
            transform.root);

        nextAttackTime = Time.time + attackCooldown;
        ChangeState(FlyingRangedState.Attack, true);
    }

    private Vector3 GetProjectileSpawnPosition()
    {
        return projectileSpawnPoint != null ? projectileSpawnPoint.position : transform.position;
    }

    private Vector3 GetTargetAimPoint()
    {
        if (target == null)
        {
            return transform.position + transform.forward;
        }

        Collider targetCollider = target.GetComponentInChildren<Collider>();
        return targetCollider != null
            ? targetCollider.bounds.center
            : target.position + Vector3.up * aimHeightOffset;
    }

    private float GetDesiredFlightHeight()
    {
        return target != null ? target.position.y + targetHeightOffset : transform.position.y;
    }

    private void FaceTarget()
    {
        if (target == null)
        {
            return;
        }

        Vector3 direction = GetTargetAimPoint() - transform.position;
        if (direction.sqrMagnitude <= 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }

    private void TryAssignFallbackTarget()
    {
        if (target != null || string.IsNullOrWhiteSpace(fallbackTargetTag))
        {
            return;
        }

        try
        {
            GameObject fallbackTarget = GameObject.FindGameObjectWithTag(fallbackTargetTag);
            if (fallbackTarget != null)
            {
                target = fallbackTarget.transform;
                IgnorePhysicalCollisionWith(target);
            }
        }
        catch (UnityException)
        {
        }
    }
}
