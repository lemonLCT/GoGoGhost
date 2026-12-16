#if DISABLED_OLD_BASIC_MELEE_ENEMY
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class BasicMeleeEnemy : EnemyBase
{
    private static readonly List<BasicMeleeEnemy> ActiveMeleeEnemies = new List<BasicMeleeEnemy>();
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

    [Header("Anti Push")]
    [SerializeField, Min(0f)] private float playerRepelDistance = 1.05f;
    [SerializeField, Min(0f)] private float playerRepelDistanceMultiplier = 0.7f;
    [SerializeField, Min(0f)] private float playerRepelStepDistance = 1.1f;
    [SerializeField, Min(0f)] private float playerSideStepDistance = 0.8f;
    [SerializeField, Min(0f)] private float enemySeparationRadius = 0.9f;
    [SerializeField, Min(0f)] private float enemySeparationWeight = 0.7f;
    [SerializeField, Min(0f)] private float maxSeparationOffset = 1.2f;
    [SerializeField, Min(0.1f)] private float antiPushSampleDistance = 1.5f;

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

    private NavMeshAgent agent;
    private EnemyAttackSlotManager slotManager;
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
    private Vector3 cachedAntiPushSlotDestination;
    private Vector3 cachedAntiPushSourceSlotDestination;
    private float nextAntiPushDestinationRefreshTime;
    private bool hasWarnedAgentOffNavMesh;
    private bool hasRoamDestination;
    private bool isWaitingAtRoamDestination;
    private bool hasCachedAntiPushSlotDestination;
    private bool hasLocalDetour;

    public Transform Target
    {
        get => target;
        set
        {
            target = value;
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
        ownColliders = GetComponentsInChildren<Collider>();
        agent.updateRotation = true;
        TryAssignFallbackTarget();
        EnsureSlotManager();
        slotManager.SetTargetIfMissing(target);
        nextDestinationUpdateTime = Time.time + Random.Range(0f, destinationUpdateInterval);
        nextLocalDetourCheckTime = Time.time + Random.Range(0f, localDetourCheckInterval);
        nextAntiPushDestinationRefreshTime = Time.time + Random.Range(0f, slotDestinationUpdateInterval);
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
        playerRepelDistance = Mathf.Max(0f, playerRepelDistance);
        playerRepelDistanceMultiplier = Mathf.Max(0f, playerRepelDistanceMultiplier);
        playerRepelStepDistance = Mathf.Max(0f, playerRepelStepDistance);
        playerSideStepDistance = Mathf.Max(0f, playerSideStepDistance);
        enemySeparationRadius = Mathf.Max(0f, enemySeparationRadius);
        enemySeparationWeight = Mathf.Max(0f, enemySeparationWeight);
        maxSeparationOffset = Mathf.Max(0f, maxSeparationOffset);
        antiPushSampleDistance = Mathf.Max(0.1f, antiPushSampleDistance);
        localDetourCheckInterval = Mathf.Max(0.05f, localDetourCheckInterval);
        localDetourCastRadius = Mathf.Max(0.05f, localDetourCastRadius);
        localDetourCastDistance = Mathf.Max(0.1f, localDetourCastDistance);
        localDetourCastHeight = Mathf.Max(0f, localDetourCastHeight);
        localDetourSideDistance = Mathf.Max(0.1f, localDetourSideDistance);
        localDetourForwardDistance = Mathf.Max(0f, localDetourForwardDistance);
        localDetourDuration = Mathf.Max(0.1f, localDetourDuration);
        localDetourArriveDistance = Mathf.Max(0.1f, localDetourArriveDistance);
        localDetourSampleDistance = Mathf.Max(0.1f, localDetourSampleDistance);
    }

    protected virtual void OnEnable()
    {
        if (!ActiveMeleeEnemies.Contains(this))
        {
            ActiveMeleeEnemies.Add(this);
        }
    }

    protected virtual void OnDisable()
    {
        ReleaseAttackSlot();
        ActiveMeleeEnemies.Remove(this);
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
        hasCachedAntiPushSlotDestination = false;
        hasLocalDetour = false;
        occupiedSlotIndex = -1;
        nextAttackTime = 0f;
        nextDestinationUpdateTime = Time.time + Random.Range(0f, destinationUpdateInterval);
        nextLocalDetourCheckTime = Time.time + Random.Range(0f, localDetourCheckInterval);
        nextAntiPushDestinationRefreshTime = Time.time + Random.Range(0f, slotDestinationUpdateInterval);
        TryAssignFallbackTarget();
        EnsureSlotManager();
        slotManager.SetTargetIfMissing(target);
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

    protected override void OnDied()
    {
        ReleaseAttackSlot();
        if (agent != null)
        {
            agent.isStopped = true;
            agent.avoidancePriority = disabledAvoidancePriority;
            agent.enabled = false;
        }

        base.OnDied();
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

        if (!CanMove)
        {
            ReleaseAttackSlot();
            agent.isStopped = true;
            agent.avoidancePriority = disabledAvoidancePriority;
            return;
        }

        if (target == null)
        {
            ReleaseAttackSlot();
            agent.isStopped = true;
            agent.avoidancePriority = disabledAvoidancePriority;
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
        bool isAtSlot = GetHorizontalSqrDistance(slotDestination) <= slotArriveDistance * slotArriveDistance;

        if (!isInVerticalAttackRange && isInAttackRange)
        {
            agent.isStopped = false;
            agent.stoppingDistance = airbornePressureDistance;
            agent.avoidancePriority = slotMoveAvoidancePriority;
            FaceTarget();
            Vector3 pressureDestination = GetHorizontalPressureDestination();
            Vector3 pressureMovementDestination = GetLocalDetourDestination(pressureDestination);
            SetDestinationThrottled(pressureMovementDestination, slotDestinationUpdateInterval);
            return;
        }

        if (CanAct && isInAttackRange && isInVerticalAttackRange && isAtSlot)
        {
            agent.isStopped = true;
            agent.avoidancePriority = attackingAvoidancePriority;
            FaceTarget();
            TryMeleeAttack();
            return;
        }

        agent.isStopped = false;
        agent.stoppingDistance = slotArriveDistance;
        agent.avoidancePriority = slotMoveAvoidancePriority;
        Vector3 adjustedDestination = GetCachedAntiPushSlotDestination(slotDestination);
        Vector3 movementDestination = GetLocalDetourDestination(adjustedDestination);
        SetDestinationThrottled(movementDestination, slotDestinationUpdateInterval);
    }

    private void UpdateRoamingMovement()
    {
        agent.stoppingDistance = roamRepathDistance;
        agent.avoidancePriority = roamingAvoidancePriority;

        if (isWaitingAtRoamDestination)
        {
            agent.isStopped = true;
            FaceTarget();
            if (Time.time < roamWaitEndTime)
            {
                return;
            }

            isWaitingAtRoamDestination = false;
            if (TryAcquireAttackSlot())
            {
                return;
            }

            AssignNewRoamDestination(true);
        }

        if (!hasRoamDestination)
        {
            if (TryAcquireAttackSlot())
            {
                return;
            }

            AssignNewRoamDestination(true);
        }

        if (!hasRoamDestination)
        {
            agent.isStopped = true;
            return;
        }

        if (HasReachedRoamDestination())
        {
            hasRoamDestination = false;
            isWaitingAtRoamDestination = true;
            roamWaitEndTime = Time.time + roamWaitDuration;
            agent.isStopped = true;
            return;
        }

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
            if (occupiedSlotIndex != slotIndex)
            {
                hasCachedAntiPushSlotDestination = false;
            }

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
            hasCachedAntiPushSlotDestination = false;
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

    private Vector3 GetCachedAntiPushSlotDestination(Vector3 slotDestination)
    {
        Vector3 toSourceDestination = slotDestination - cachedAntiPushSourceSlotDestination;
        toSourceDestination.y = 0f;
        bool sourceDestinationChanged = toSourceDestination.sqrMagnitude >= destinationRefreshDistance * destinationRefreshDistance;

        if (!hasCachedAntiPushSlotDestination || sourceDestinationChanged || Time.time >= nextAntiPushDestinationRefreshTime)
        {
            cachedAntiPushSourceSlotDestination = slotDestination;
            cachedAntiPushSlotDestination = GetAntiPushSlotDestination(slotDestination);
            nextAntiPushDestinationRefreshTime = Time.time + slotDestinationUpdateInterval;
            hasCachedAntiPushSlotDestination = true;
        }

        return cachedAntiPushSlotDestination;
    }

    private Vector3 GetAntiPushSlotDestination(Vector3 slotDestination)
    {
        if (target == null)
        {
            return slotDestination;
        }

        Vector3 toEnemyFromTarget = transform.position - target.position;
        toEnemyFromTarget.y = 0f;
        float distanceToTarget = toEnemyFromTarget.magnitude;
        float repelDistance = Mathf.Max(playerRepelDistance, attackRange * playerRepelDistanceMultiplier);

        if (distanceToTarget > 0.001f && distanceToTarget < repelDistance)
        {
            Vector3 awayFromTarget = toEnemyFromTarget / distanceToTarget;
            Vector3 toSlot = slotDestination - transform.position;
            toSlot.y = 0f;
            Vector3 towardTarget = -awayFromTarget;
            bool slotPathPushesIntoPlayer = toSlot.sqrMagnitude <= 0.001f
                || Vector3.Dot(toSlot.normalized, towardTarget) > 0.15f;

            if (slotPathPushesIntoPlayer)
            {
                float sideSign = occupiedSlotIndex % 2 == 0 ? 1f : -1f;
                Vector3 sideStep = Vector3.Cross(Vector3.up, awayFromTarget).normalized * sideSign;
                Vector3 detour = transform.position
                    + awayFromTarget * playerRepelStepDistance
                    + sideStep * playerSideStepDistance
                    + CalculateEnemySeparationOffset();

                if (TrySampleAntiPushDestination(detour, out Vector3 sampledDetour))
                {
                    return sampledDetour;
                }
            }
        }

        Vector3 separationOffset = CalculateEnemySeparationOffset();
        if (separationOffset.sqrMagnitude <= 0.001f)
        {
            return slotDestination;
        }

        Vector3 adjustedSlotDestination = slotDestination + separationOffset;
        if (TrySampleAntiPushDestination(adjustedSlotDestination, out Vector3 sampledDestination))
        {
            return sampledDestination;
        }

        return slotDestination;
    }

    private Vector3 CalculateEnemySeparationOffset()
    {
        if (enemySeparationRadius <= 0f || enemySeparationWeight <= 0f)
        {
            return Vector3.zero;
        }

        Vector3 offset = Vector3.zero;
        float radiusSqr = enemySeparationRadius * enemySeparationRadius;

        for (int i = ActiveMeleeEnemies.Count - 1; i >= 0; i--)
        {
            BasicMeleeEnemy other = ActiveMeleeEnemies[i];
            if (other == null)
            {
                ActiveMeleeEnemies.RemoveAt(i);
                continue;
            }

            if (other == this || !other.IsAlive || !other.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector3 awayFromOther = transform.position - other.transform.position;
            awayFromOther.y = 0f;
            float sqrDistance = awayFromOther.sqrMagnitude;
            if (sqrDistance <= 0.001f || sqrDistance > radiusSqr)
            {
                continue;
            }

            float distance = Mathf.Sqrt(sqrDistance);
            float strength = 1f - Mathf.Clamp01(distance / enemySeparationRadius);
            offset += (awayFromOther / distance) * (strength * enemySeparationWeight);
        }

        if (offset.sqrMagnitude > maxSeparationOffset * maxSeparationOffset)
        {
            offset = offset.normalized * maxSeparationOffset;
        }

        return offset;
    }

    private bool TrySampleAntiPushDestination(Vector3 candidate, out Vector3 destination)
    {
        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, antiPushSampleDistance, NavMesh.AllAreas))
        {
            destination = hit.position;
            return true;
        }

        destination = Vector3.zero;
        return false;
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
        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            localDetourCastRadius,
            direction,
            LocalAvoidanceHits,
            castDistance,
            localDetourMask,
            QueryTriggerInteraction.Ignore);

        float bestDistance = float.PositiveInfinity;
        int bestHitIndex = -1;
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = LocalAvoidanceHits[i].collider;
            if (hitCollider == null || IsOwnCollider(hitCollider))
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

        Vector3 separationOffset = CalculateEnemySeparationOffset();
        Vector3 candidate = transform.position
            + forward * localDetourForwardDistance
            + right * (sideSign * localDetourSideDistance)
            + separationOffset;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit navHit, localDetourSampleDistance, NavMesh.AllAreas))
        {
            detourDestination = navHit.position;
            return true;
        }

        Vector3 oppositeCandidate = transform.position
            + forward * localDetourForwardDistance
            - right * (sideSign * localDetourSideDistance)
            + separationOffset;

        if (NavMesh.SamplePosition(oppositeCandidate, out navHit, localDetourSampleDistance, NavMesh.AllAreas))
        {
            detourDestination = navHit.position;
            return true;
        }

        return false;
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

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, antiPushSampleDistance, NavMesh.AllAreas))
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

        occupiedSlotIndex = -1;
        hasRoamDestination = false;
        isWaitingAtRoamDestination = false;
        hasCachedAntiPushSlotDestination = false;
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
#endif
