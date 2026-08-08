using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class BasicMeleeEnemy : EnemyBase
{
    private enum MeleeState
    {
        Idle,
        Move,
        Attack,
        HitReact,
        Dead
    }

    private static readonly RaycastHit[] LocalAvoidanceHits = new RaycastHit[8];

    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private string fallbackTargetTag = "Player";

    [Header("Melee Attack")]
    [SerializeField, Min(0f)] private float attackRange = 1.5f;
    [SerializeField, Min(0f)] private float attackVerticalTolerance = 1.2f;
    [SerializeField, Min(0.1f)] private float airbornePressureDistance = 0.8f;
    [SerializeField, Min(0f)] private float attackDamage = 10f;
    [SerializeField, Min(0.01f)] private float attackCooldown = 1f;
    [SerializeField] private bool logMissingDamageReceiver = false;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float stoppingDistance = 1.2f;
    [SerializeField, Min(0f)] private float turnSpeed = 720f;
    [SerializeField, Min(0.1f)] private float idealAttackDistance = 1.35f;
    [SerializeField, Min(0.05f)] private float destinationUpdateInterval = 0.25f;
    [SerializeField, Min(0.02f)] private float slotDestinationUpdateInterval = 0.1f;
    [SerializeField, Min(0.1f)] private float destinationRefreshDistance = 0.35f;
    [SerializeField, Min(0.1f)] private float slotArriveDistance = 0.45f;

    [Header("Roaming")]
    [SerializeField, Min(0.1f)] private float roamRadiusMinMultiplier = 3f;
    [SerializeField, Min(0.1f)] private float roamRadiusMaxMultiplier = 9f;
    [SerializeField, Min(0.1f)] private float roamRepathDistance = 0.5f;
    [SerializeField, Min(0f)] private float roamWaitDuration = 0.5f;

    [Header("Avoidance Priority")]
    [SerializeField, Range(0, 99)] private int attackingAvoidancePriority = 20;
    [SerializeField, Range(0, 99)] private int slotMoveAvoidancePriority = 35;
    [SerializeField, Range(0, 99)] private int roamingAvoidancePriority = 65;
    [SerializeField, Range(0, 99)] private int disabledAvoidancePriority = 90;

    [Header("Local Detour")]
    [SerializeField] private LayerMask localDetourMask = ~0;
    [SerializeField, Min(0.05f)] private float localDetourCheckInterval = 0.2f;
    [SerializeField, Min(0.05f)] private float localDetourCastRadius = 0.35f;
    [SerializeField, Min(0.1f)] private float localDetourCastDistance = 1.4f;
    [SerializeField, Min(0f)] private float localDetourCastHeight = 0.5f;
    [SerializeField, Min(0.1f)] private float localDetourSideDistance = 1.15f;
    [SerializeField, Min(0f)] private float localDetourForwardDistance = 0.7f;
    [SerializeField, Min(0.1f)] private float localDetourDuration = 0.8f;
    [SerializeField, Min(0.1f)] private float localDetourArriveDistance = 0.45f;
    [SerializeField, Min(0.1f)] private float localDetourSampleDistance = 1.5f;

    [Header("Animation State")]
    [SerializeField, Min(0f)] private float hitReactDuration = 0.12f;
    [SerializeField, Min(0f)] private float hitReactCooldown = 0.25f;

    private NavMeshAgent agent;
    private EnemyAttackSlotManager slotManager;
    private EnemyMeleeAnimatorDriver animatorDriver;
    private Collider[] ownColliders;
    private float nextAttackTime;
    private float nextDestinationUpdateTime;
    private float roamWaitEndTime;
    private float nextRoamSelectionTime;
    private float nextLocalDetourCheckTime;
    private float localDetourEndTime;
    private int occupiedSlotIndex = -1;
    private Vector3 currentDestination;
    private Vector3 currentRoamDestination;
    private Vector3 currentLocalDetourDestination;
    private float hitReactEndTime;
    private float nextHitReactTime;
    private MeleeState currentState = MeleeState.Idle;
    private bool hasWarnedAgentOffNavMesh;
    private bool hasRoamDestination;
    private bool isWaitingAtRoamDestination;
    private bool hasLocalDetour;

    public Transform Target
    {
        get => target;
        set
        {
            target = value;
            IgnorePhysicalCollisionWith(target);
            if (slotManager != null)
            {
                slotManager.SetTargetIfMissing(target);
            }
        }
    }

    public float AttackRange => attackRange;
    public float AttackVerticalTolerance => attackVerticalTolerance;
    public float AirbornePressureDistance => airbornePressureDistance;
    public float AttackDamage => attackDamage;
    public float AttackCooldown => attackCooldown;
    public float StoppingDistance => stoppingDistance;
    public float TurnSpeed => turnSpeed;
    public float IdealAttackDistance => idealAttackDistance;

    protected override void Awake()
    {
        base.Awake();
        agent = GetComponent<NavMeshAgent>();
        animatorDriver = GetComponent<EnemyMeleeAnimatorDriver>();
        if (animatorDriver == null)
        {
            animatorDriver = gameObject.AddComponent<EnemyMeleeAnimatorDriver>();
        }

        ownColliders = GetComponentsInChildren<Collider>();
        agent.updateRotation = true;
        TryAssignFallbackTarget();
        EnsureSlotManager();
        slotManager.SetTargetIfMissing(target);
        slotManager.RegisterCandidate(this);
        nextDestinationUpdateTime = Time.time + Random.Range(0f, destinationUpdateInterval);
        nextLocalDetourCheckTime = Time.time + Random.Range(0f, localDetourCheckInterval);
        ChangeState(MeleeState.Idle, true);
    }

    protected virtual void Update()
    {
        if (!IsAlive)
        {
            ChangeState(MeleeState.Dead);
            return;
        }

        if (target == null)
        {
            TryAssignFallbackTarget();
        }

        TickState();
    }

    protected virtual void OnValidate()
    {
        attackRange = Mathf.Max(0f, attackRange);
        attackVerticalTolerance = Mathf.Max(0f, attackVerticalTolerance);
        airbornePressureDistance = Mathf.Max(0.1f, airbornePressureDistance);
        attackDamage = Mathf.Max(0f, attackDamage);
        attackCooldown = Mathf.Max(0.01f, attackCooldown);
        stoppingDistance = Mathf.Max(0f, stoppingDistance);
        turnSpeed = Mathf.Max(0f, turnSpeed);
        idealAttackDistance = Mathf.Max(0.1f, idealAttackDistance);
        destinationUpdateInterval = Mathf.Max(0.05f, destinationUpdateInterval);
        slotDestinationUpdateInterval = Mathf.Max(0.02f, slotDestinationUpdateInterval);
        destinationRefreshDistance = Mathf.Max(0.1f, destinationRefreshDistance);
        slotArriveDistance = Mathf.Max(0.1f, slotArriveDistance);
        roamRadiusMinMultiplier = Mathf.Max(0.1f, roamRadiusMinMultiplier);
        roamRadiusMaxMultiplier = Mathf.Max(roamRadiusMinMultiplier, roamRadiusMaxMultiplier);
        roamRepathDistance = Mathf.Max(0.1f, roamRepathDistance);
        roamWaitDuration = Mathf.Max(0f, roamWaitDuration);
        localDetourCheckInterval = Mathf.Max(0.05f, localDetourCheckInterval);
        localDetourCastRadius = Mathf.Max(0.05f, localDetourCastRadius);
        localDetourCastDistance = Mathf.Max(0.1f, localDetourCastDistance);
        localDetourCastHeight = Mathf.Max(0f, localDetourCastHeight);
        localDetourSideDistance = Mathf.Max(0.1f, localDetourSideDistance);
        localDetourForwardDistance = Mathf.Max(0f, localDetourForwardDistance);
        localDetourDuration = Mathf.Max(0.1f, localDetourDuration);
        localDetourArriveDistance = Mathf.Max(0.1f, localDetourArriveDistance);
        localDetourSampleDistance = Mathf.Max(0.1f, localDetourSampleDistance);
        hitReactDuration = Mathf.Max(0f, hitReactDuration);
        hitReactCooldown = Mathf.Max(0f, hitReactCooldown);
    }

    protected virtual void OnEnable()
    {
        EnsureSlotManager();
        if (slotManager != null)
        {
            slotManager.RegisterCandidate(this);
        }
    }

    protected virtual void OnDisable()
    {
        if (slotManager != null)
        {
            slotManager.UnregisterCandidate(this);
        }

        ClearAttackSlotState();
    }

    public override void OnPoolRent()
    {
        base.OnPoolRent();

        if (agent != null)
        {
            agent.enabled = true;
            if (agent.isOnNavMesh)
            {
                agent.isStopped = false;
            }

            agent.avoidancePriority = roamingAvoidancePriority;
        }

        hasWarnedAgentOffNavMesh = false;
        hasRoamDestination = false;
        isWaitingAtRoamDestination = false;
        hasLocalDetour = false;
        occupiedSlotIndex = -1;
        nextAttackTime = 0f;
        hitReactEndTime = 0f;
        nextHitReactTime = 0f;
        nextDestinationUpdateTime = Time.time + Random.Range(0f, destinationUpdateInterval);
        nextLocalDetourCheckTime = Time.time + Random.Range(0f, localDetourCheckInterval);
        TryAssignFallbackTarget();
        EnsureSlotManager();
        slotManager.SetTargetIfMissing(target);
        slotManager.RegisterCandidate(this);
        ChangeState(MeleeState.Idle, true);
    }

    public override void OnPoolReturn()
    {
        if (slotManager != null)
        {
            slotManager.UnregisterCandidate(this);
        }

        ClearAttackSlotState();
        base.OnPoolReturn();
        ChangeState(MeleeState.Idle, true);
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

    protected override void OnDamaged(float damage)
    {
        base.OnDamaged(damage);

        if (currentState == MeleeState.Dead || Time.time < nextHitReactTime)
        {
            return;
        }

        hitReactEndTime = Time.time + hitReactDuration;
        nextHitReactTime = Time.time + hitReactCooldown;
        ChangeState(MeleeState.HitReact, true);
    }

    protected override void OnDied()
    {
        ReleaseAttackSlot();
        ChangeState(MeleeState.Dead, true);
        if (agent != null)
        {
            agent.isStopped = true;
            agent.avoidancePriority = disabledAvoidancePriority;
            agent.enabled = false;
        }

        base.OnDied();
    }

    private void ChangeState(MeleeState nextState, bool force = false)
    {
        if (!force && currentState == MeleeState.Dead && nextState != MeleeState.Dead)
        {
            return;
        }

        if (!force && IsHitReactLocked() && nextState != MeleeState.HitReact && nextState != MeleeState.Dead)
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

    private void PlayStateAnimation(MeleeState state)
    {
        if (animatorDriver == null)
        {
            return;
        }

        switch (state)
        {
            case MeleeState.Idle:
                animatorDriver.PlayIdle();
                break;
            case MeleeState.Move:
                animatorDriver.PlayMove();
                break;
            case MeleeState.Attack:
                animatorDriver.PlayAttack();
                break;
            case MeleeState.HitReact:
                animatorDriver.PlayHitReact();
                break;
            case MeleeState.Dead:
                animatorDriver.PlayDead();
                break;
        }
    }

    private bool IsHitReactLocked()
    {
        return currentState == MeleeState.HitReact && Time.time < hitReactEndTime;
    }

    private void TickState()
    {
        switch (currentState)
        {
            case MeleeState.Idle:
                TickIdle();
                break;
            case MeleeState.Move:
                TickMove();
                break;
            case MeleeState.Attack:
                TickAttack();
                break;
            case MeleeState.HitReact:
                TickHitReact();
                break;
            case MeleeState.Dead:
                TickDead();
                break;
        }
    }

    private void TickIdle()
    {
        TickMovementState();
    }

    private void TickMove()
    {
        TickMovementState();
    }

    private void TickAttack()
    {
        TickMovementState();
    }

    private void TickHitReact()
    {
        StopAgentForHitReact();
        if (Time.time >= hitReactEndTime)
        {
            ChangeState(MeleeState.Idle);
        }
    }

    private void TickDead()
    {
    }

    private void StopAgentForHitReact()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            return;
        }

        agent.isStopped = true;
        agent.avoidancePriority = disabledAvoidancePriority;
    }

    private void TickMovementState()
    {
        if (!agent.isOnNavMesh)
        {
            ChangeState(MeleeState.Idle);
            WarnAgentOffNavMeshOnce();
            return;
        }

        agent.speed = CurrentMoveSpeed;
        agent.angularSpeed = turnSpeed;

        if (!CanMove)
        {
            ReleaseAttackSlot();
            agent.isStopped = true;
            agent.avoidancePriority = disabledAvoidancePriority;
            ChangeState(MeleeState.Idle);
            return;
        }

        if (target == null)
        {
            ReleaseAttackSlot();
            agent.isStopped = true;
            agent.avoidancePriority = disabledAvoidancePriority;
            ChangeState(MeleeState.Idle);
            return;
        }

        EnsureSlotManager();
        slotManager.SetTargetIfMissing(target);
        ValidateCurrentAttackSlot();

        if (occupiedSlotIndex >= 0)
        {
            UpdateSlotMovementAndAttack();
        }
        else
        {
            UpdateRoamingMovement();
        }
    }

    private void UpdateSlotMovementAndAttack()
    {
        if (!slotManager.TryGetSlotWorldPosition(occupiedSlotIndex, idealAttackDistance, out Vector3 slotDestination))
        {
            ReleaseAttackSlot();
            UpdateRoamingMovement();
            return;
        }

        float sqrDistance = GetHorizontalSqrDistanceToTarget();
        float attackRangeSqr = attackRange * attackRange;
        bool isInAttackRange = sqrDistance <= attackRangeSqr;
        bool isInVerticalAttackRange = GetVerticalDistanceToTarget() <= attackVerticalTolerance;

        if (!isInVerticalAttackRange && isInAttackRange)
        {
            ChangeState(MeleeState.Move);
            agent.isStopped = false;
            agent.stoppingDistance = airbornePressureDistance;
            agent.avoidancePriority = slotMoveAvoidancePriority;
            FaceTarget();
            Vector3 pressureDestination = GetHorizontalPressureDestination();
            Vector3 pressureMovementDestination = GetLocalDetourDestination(pressureDestination);
            SetDestinationThrottled(pressureMovementDestination, slotDestinationUpdateInterval);
            return;
        }

        Vector3 movementDestination = GetLocalDetourDestination(slotDestination);
        bool isAtOriginalSlot = GetHorizontalSqrDistance(slotDestination) <= slotArriveDistance * slotArriveDistance;
        bool isAtMovementDestination = GetHorizontalSqrDistance(movementDestination) <= slotArriveDistance * slotArriveDistance;
        bool isAtEffectiveAttackPosition = isAtOriginalSlot || isAtMovementDestination;

        if (CanAct && isInAttackRange && isInVerticalAttackRange && isAtEffectiveAttackPosition)
        {
            ChangeState(MeleeState.Attack);
            agent.isStopped = true;
            agent.avoidancePriority = attackingAvoidancePriority;
            FaceTarget();
            TryMeleeAttack();
            return;
        }

        ChangeState(MeleeState.Move);
        agent.isStopped = false;
        agent.stoppingDistance = slotArriveDistance;
        agent.avoidancePriority = slotMoveAvoidancePriority;
        SetDestinationThrottled(movementDestination, slotDestinationUpdateInterval);
    }

    private void UpdateRoamingMovement()
    {
        agent.stoppingDistance = roamRepathDistance;
        agent.avoidancePriority = roamingAvoidancePriority;

        if (isWaitingAtRoamDestination)
        {
            ChangeState(MeleeState.Idle);
            agent.isStopped = true;
            FaceTarget();
            if (Time.time < roamWaitEndTime)
            {
                return;
            }

            isWaitingAtRoamDestination = false;
            if (TryAcquireAttackSlot())
            {
                ChangeState(MeleeState.Move);
                return;
            }

            AssignNewRoamDestination(true);
        }

        if (!hasRoamDestination)
        {
            if (TryAcquireAttackSlot())
            {
                ChangeState(MeleeState.Move);
                return;
            }

            AssignNewRoamDestination(true);
        }

        if (!hasRoamDestination)
        {
            ChangeState(MeleeState.Idle);
            agent.isStopped = true;
            return;
        }

        if (HasReachedRoamDestination())
        {
            hasRoamDestination = false;
            isWaitingAtRoamDestination = true;
            roamWaitEndTime = Time.time + roamWaitDuration;
            ChangeState(MeleeState.Idle);
            agent.isStopped = true;
            return;
        }

        ChangeState(MeleeState.Move);
        agent.isStopped = false;
        SetDestinationThrottled(currentRoamDestination);
    }

    private void ValidateCurrentAttackSlot()
    {
        if (slotManager == null)
        {
            occupiedSlotIndex = -1;
            return;
        }

        if (occupiedSlotIndex >= 0 && slotManager.ShouldReleaseSlot(this))
        {
            ReleaseAttackSlot();
        }

        if (slotManager.HasSlot(this, out int slotIndex))
        {
            occupiedSlotIndex = slotIndex;
            hasRoamDestination = false;
            return;
        }

        occupiedSlotIndex = -1;
    }

    private bool TryAcquireAttackSlot()
    {
        if (slotManager == null)
        {
            occupiedSlotIndex = -1;
            return false;
        }

        ValidateCurrentAttackSlot();
        if (occupiedSlotIndex >= 0)
        {
            return true;
        }

        if (slotManager.TryAcquireSlot(this, out int slotIndex))
        {
            occupiedSlotIndex = slotIndex;
            hasRoamDestination = false;
            isWaitingAtRoamDestination = false;
            nextDestinationUpdateTime = 0f;
            return true;
        }

        return false;
    }

    private void AssignNewRoamDestination(bool forceSelection)
    {
        if (!forceSelection && Time.time < nextRoamSelectionTime)
        {
            return;
        }

        float minRadius = attackRange * roamRadiusMinMultiplier;
        float maxRadius = attackRange * roamRadiusMaxMultiplier;
        nextRoamSelectionTime = Time.time + destinationUpdateInterval;

        if (slotManager.TryGetRandomRoamPosition(minRadius, maxRadius, out Vector3 roamDestination))
        {
            currentRoamDestination = roamDestination;
            hasRoamDestination = true;
            isWaitingAtRoamDestination = false;
            nextDestinationUpdateTime = 0f;
            return;
        }

        if (TryGetFallbackRoamDestination(minRadius, maxRadius, out roamDestination))
        {
            currentRoamDestination = roamDestination;
            hasRoamDestination = true;
            isWaitingAtRoamDestination = false;
            nextDestinationUpdateTime = 0f;
        }
    }

    private bool TryGetFallbackRoamDestination(float minRadius, float maxRadius, out Vector3 destination)
    {
        destination = Vector3.zero;
        if (target == null)
        {
            return false;
        }

        Vector3 awayFromTarget = transform.position - target.position;
        awayFromTarget.y = 0f;
        if (awayFromTarget.sqrMagnitude <= 0.001f)
        {
            awayFromTarget = transform.forward;
            awayFromTarget.y = 0f;
        }

        if (awayFromTarget.sqrMagnitude <= 0.001f)
        {
            awayFromTarget = Vector3.forward;
        }

        awayFromTarget.Normalize();
        float radius = Mathf.Clamp((minRadius + maxRadius) * 0.5f, minRadius, maxRadius);
        Vector3 candidate = target.position + awayFromTarget * radius;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, maxRadius, NavMesh.AllAreas))
        {
            destination = hit.position;
            return true;
        }

        if (NavMesh.SamplePosition(target.position, out hit, maxRadius, NavMesh.AllAreas))
        {
            destination = hit.position;
            return true;
        }

        destination = target.position;
        return true;
    }

    private bool HasReachedRoamDestination()
    {
        if (!agent.pathPending && agent.hasPath && agent.remainingDistance <= roamRepathDistance)
        {
            return true;
        }

        return GetHorizontalSqrDistance(currentRoamDestination) <= roamRepathDistance * roamRepathDistance;
    }

    private Vector3 GetLocalDetourDestination(Vector3 desiredDestination)
    {
        if (hasLocalDetour)
        {
            bool detourArrived = GetHorizontalSqrDistance(currentLocalDetourDestination) <= localDetourArriveDistance * localDetourArriveDistance;
            bool detourTimedOut = Time.time >= localDetourEndTime;
            if (detourArrived || detourTimedOut)
            {
                hasLocalDetour = false;
            }
            else
            {
                if (Time.time >= nextLocalDetourCheckTime)
                {
                    nextLocalDetourCheckTime = Time.time + localDetourCheckInterval;
                    if (!TryFindForwardBlocker(desiredDestination, out _))
                    {
                        hasLocalDetour = false;
                    }
                }

                if (hasLocalDetour)
                {
                    return currentLocalDetourDestination;
                }
            }
        }

        if (Time.time < nextLocalDetourCheckTime)
        {
            return desiredDestination;
        }

        nextLocalDetourCheckTime = Time.time + localDetourCheckInterval;
        if (!TryFindForwardBlocker(desiredDestination, out RaycastHit blockerHit))
        {
            return desiredDestination;
        }

        if (TryBuildLocalDetour(desiredDestination, blockerHit, out Vector3 detourDestination))
        {
            currentLocalDetourDestination = detourDestination;
            localDetourEndTime = Time.time + localDetourDuration;
            hasLocalDetour = true;
            return currentLocalDetourDestination;
        }

        return desiredDestination;
    }

    private bool TryFindForwardBlocker(Vector3 desiredDestination, out RaycastHit blockerHit)
    {
        blockerHit = default;

        Vector3 toDestination = desiredDestination - transform.position;
        toDestination.y = 0f;
        float distanceToDestination = toDestination.magnitude;
        if (distanceToDestination <= 0.05f)
        {
            return false;
        }

        Vector3 direction = toDestination / distanceToDestination;
        float castDistance = Mathf.Min(localDetourCastDistance, distanceToDestination);
        Vector3 origin = transform.position + Vector3.up * localDetourCastHeight;
        int castMask = GetLocalDetourCastMask();
        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            localDetourCastRadius,
            direction,
            LocalAvoidanceHits,
            castDistance,
            castMask,
            QueryTriggerInteraction.Ignore);

        float bestDistance = float.PositiveInfinity;
        int bestHitIndex = -1;
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = LocalAvoidanceHits[i].collider;
            if (IsIgnoredLocalDetourCollider(hitCollider))
            {
                continue;
            }

            float hitDistance = LocalAvoidanceHits[i].distance;
            if (hitDistance < bestDistance)
            {
                bestDistance = hitDistance;
                bestHitIndex = i;
            }
        }

        if (bestHitIndex < 0)
        {
            return false;
        }

        blockerHit = LocalAvoidanceHits[bestHitIndex];
        return true;
    }

    private bool TryBuildLocalDetour(Vector3 desiredDestination, RaycastHit blockerHit, out Vector3 detourDestination)
    {
        detourDestination = Vector3.zero;

        Vector3 toDestination = desiredDestination - transform.position;
        toDestination.y = 0f;
        if (toDestination.sqrMagnitude <= 0.001f)
        {
            return false;
        }

        Vector3 forward = toDestination.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 toBlocker = blockerHit.point - transform.position;
        toBlocker.y = 0f;

        float sideSign = 1f;
        if (toBlocker.sqrMagnitude > 0.001f)
        {
            float blockerSide = Vector3.Dot(toBlocker.normalized, right);
            if (Mathf.Abs(blockerSide) > 0.05f)
            {
                sideSign = blockerSide > 0f ? -1f : 1f;
            }
            else
            {
                sideSign = occupiedSlotIndex % 2 == 0 ? 1f : -1f;
            }
        }

        Vector3 candidate = transform.position
            + forward * localDetourForwardDistance
            + right * (sideSign * localDetourSideDistance);

        if (NavMesh.SamplePosition(candidate, out NavMeshHit navHit, localDetourSampleDistance, NavMesh.AllAreas))
        {
            detourDestination = navHit.position;
            return true;
        }

        Vector3 oppositeCandidate = transform.position
            + forward * localDetourForwardDistance
            - right * (sideSign * localDetourSideDistance);

        if (NavMesh.SamplePosition(oppositeCandidate, out navHit, localDetourSampleDistance, NavMesh.AllAreas))
        {
            detourDestination = navHit.position;
            return true;
        }

        return false;
    }

    private int GetLocalDetourCastMask()
    {
        int originalMask = localDetourMask.value;
        int filteredMask = RemoveNonDefaultLayerFromMask(originalMask, gameObject.layer);
        if (target != null)
        {
            filteredMask = RemoveNonDefaultLayerFromMask(filteredMask, target.gameObject.layer);
        }

        return filteredMask == 0 ? originalMask : filteredMask;
    }

    private static int RemoveNonDefaultLayerFromMask(int mask, int layer)
    {
        if (layer == 0)
        {
            return mask;
        }

        return mask & ~(1 << layer);
    }

    private bool IsIgnoredLocalDetourCollider(Collider candidate)
    {
        if (candidate == null || IsOwnCollider(candidate) || IsTargetCollider(candidate))
        {
            return true;
        }

        BasicMeleeEnemy meleeEnemy = candidate.GetComponentInParent<BasicMeleeEnemy>();
        return meleeEnemy != null;
    }

    private bool IsTargetCollider(Collider candidate)
    {
        if (candidate == null || target == null)
        {
            return false;
        }

        Transform candidateTransform = candidate.transform;
        if (candidateTransform == target || candidateTransform.IsChildOf(target) || target.IsChildOf(candidateTransform))
        {
            return true;
        }

        Rigidbody attachedRigidbody = candidate.attachedRigidbody;
        if (attachedRigidbody == null)
        {
            return false;
        }

        Transform rigidbodyTransform = attachedRigidbody.transform;
        return rigidbodyTransform == target
            || rigidbodyTransform.IsChildOf(target)
            || target.IsChildOf(rigidbodyTransform);
    }

    private bool IsOwnCollider(Collider candidate)
    {
        if (candidate == null || ownColliders == null)
        {
            return false;
        }

        for (int i = 0; i < ownColliders.Length; i++)
        {
            if (ownColliders[i] == candidate)
            {
                return true;
            }
        }

        return false;
    }

    private void SetDestinationThrottled(Vector3 destination)
    {
        SetDestinationThrottled(destination, destinationUpdateInterval);
    }

    private void SetDestinationThrottled(Vector3 destination, float updateInterval)
    {
        Vector3 toDestination = destination - currentDestination;
        toDestination.y = 0f;
        bool destinationChanged = toDestination.sqrMagnitude >= destinationRefreshDistance * destinationRefreshDistance;

        if (Time.time < nextDestinationUpdateTime && !destinationChanged && agent.hasPath)
        {
            return;
        }

        currentDestination = destination;
        nextDestinationUpdateTime = Time.time + Mathf.Max(0.02f, updateInterval);
        agent.SetDestination(destination);
    }

    private float GetHorizontalSqrDistanceToTarget()
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        return toTarget.sqrMagnitude;
    }

    private float GetVerticalDistanceToTarget()
    {
        return Mathf.Abs(target.position.y - transform.position.y);
    }

    private Vector3 GetHorizontalPressureDestination()
    {
        Vector3 toEnemyFromTarget = transform.position - target.position;
        toEnemyFromTarget.y = 0f;

        if (toEnemyFromTarget.sqrMagnitude <= 0.001f)
        {
            toEnemyFromTarget = -transform.forward;
            toEnemyFromTarget.y = 0f;
        }

        if (toEnemyFromTarget.sqrMagnitude <= 0.001f)
        {
            toEnemyFromTarget = Vector3.back;
        }

        Vector3 directionFromTarget = toEnemyFromTarget.normalized;
        Vector3 candidate = target.position + directionFromTarget * airbornePressureDistance;
        candidate.y = transform.position.y;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, localDetourSampleDistance, NavMesh.AllAreas))
        {
            return hit.position;
        }

        return candidate;
    }

    private float GetHorizontalSqrDistance(Vector3 position)
    {
        Vector3 toPosition = position - transform.position;
        toPosition.y = 0f;
        return toPosition.sqrMagnitude;
    }

    private void TryMeleeAttack()
    {
        if (Time.time < nextAttackTime)
        {
            return;
        }

        nextAttackTime = Time.time + attackCooldown;
        if (currentState == MeleeState.Attack)
        {
            ChangeState(MeleeState.Attack, true);
        }
        else
        {
            ChangeState(MeleeState.Attack);
        }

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

        damageable.TakeDamage(new DamageInfo(attackDamage, transform.root.gameObject));
        return true;
    }

    private void FaceTarget()
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude <= 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(toTarget);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }

    private void ReleaseAttackSlot()
    {
        if (slotManager != null)
        {
            slotManager.ReleaseSlot(this);
        }

        ClearAttackSlotState();
    }

    private void ClearAttackSlotState()
    {
        occupiedSlotIndex = -1;
        hasRoamDestination = false;
        isWaitingAtRoamDestination = false;
        hasLocalDetour = false;
    }

    private void EnsureSlotManager()
    {
        if (slotManager == null)
        {
            slotManager = EnemyAttackSlotManager.GetOrCreate();
        }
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
                IgnorePhysicalCollisionWith(target);
                if (slotManager != null)
                {
                    slotManager.SetTargetIfMissing(target);
                }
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
