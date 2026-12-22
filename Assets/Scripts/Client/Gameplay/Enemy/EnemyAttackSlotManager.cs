using UnityEngine;
using UnityEngine.AI;

public class EnemyAttackSlotManager : MonoBehaviour
{
    private const int DefaultSlotCount = 6;

    public static EnemyAttackSlotManager Instance { get; private set; }

    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private string fallbackTargetTag = "Player";

    [Header("Attack Slots")]
    [SerializeField, Range(1, DefaultSlotCount)] private int slotCount = DefaultSlotCount;
    [SerializeField, Min(0.1f)] private float idealAttackDistance = 1.35f;
    [SerializeField, Min(0.1f)] private float slotReleaseDistance = 4f;
    [SerializeField, Min(0.1f)] private float navMeshSampleDistance = 1.5f;
    [SerializeField, Min(0.1f)] private float targetGroundSampleDistance = 4f;
    [SerializeField, Min(0.02f)] private float slotPositionRefreshInterval = 0.15f;
    [SerializeField, Min(0.01f)] private float slotPositionRefreshDistance = 0.15f;

    [Header("Debug")]
    [SerializeField] private bool drawSlotGizmos = true;
    [SerializeField, Min(0.05f)] private float slotGizmoRadius = 0.18f;

    private readonly BasicMeleeEnemy[] slotOwners = new BasicMeleeEnemy[DefaultSlotCount];
    private readonly Vector3[] cachedSlotPositions = new Vector3[DefaultSlotCount];
    private readonly bool[] cachedSlotValid = new bool[DefaultSlotCount];
    private Vector3 cachedTargetPosition;
    private Vector3 cachedGroundTargetPosition;
    private float cachedAttackDistance = -1f;
    private float nextSlotPositionRefreshTime;
    private int cachedSlotCount;
    private bool hasCachedGroundTargetPosition;

    public Transform Target
    {
        get
        {
            EnsureTarget();
            return target;
        }
    }

    public float IdealAttackDistance => idealAttackDistance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        EnsureTarget();
    }

    private void OnDisable()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        ClearSlots();
    }

    private void OnValidate()
    {
        slotCount = Mathf.Clamp(slotCount, 1, DefaultSlotCount);
        idealAttackDistance = Mathf.Max(0.1f, idealAttackDistance);
        slotReleaseDistance = Mathf.Max(0.1f, slotReleaseDistance);
        navMeshSampleDistance = Mathf.Max(0.1f, navMeshSampleDistance);
        targetGroundSampleDistance = Mathf.Max(0.1f, targetGroundSampleDistance);
        slotPositionRefreshInterval = Mathf.Max(0.02f, slotPositionRefreshInterval);
        slotPositionRefreshDistance = Mathf.Max(0.01f, slotPositionRefreshDistance);
        slotGizmoRadius = Mathf.Max(0.05f, slotGizmoRadius);
    }

    public static EnemyAttackSlotManager GetOrCreate()
    {
        if (Instance != null)
        {
            return Instance;
        }

        EnemyAttackSlotManager existingManager = FindAnyObjectByType<EnemyAttackSlotManager>();
        if (existingManager != null)
        {
            Instance = existingManager;
            return Instance;
        }

        GameObject managerObject = new GameObject(nameof(EnemyAttackSlotManager));
        Instance = managerObject.AddComponent<EnemyAttackSlotManager>();
        return Instance;
    }

    public void SetTargetIfMissing(Transform newTarget)
    {
        if (target == null && newTarget != null)
        {
            target = newTarget;
        }
    }

    public bool TryAcquireSlot(BasicMeleeEnemy enemy, out int slotIndex)
    {
        slotIndex = -1;
        if (enemy == null || !enemy.IsAlive || Target == null)
        {
            return false;
        }

        CleanupInvalidOwners();

        if (HasSlot(enemy, out slotIndex))
        {
            return true;
        }

        float bestSqrDistance = float.PositiveInfinity;
        int bestSlotIndex = -1;
        Vector3 enemyPosition = enemy.transform.position;

        for (int i = 0; i < slotCount; i++)
        {
            if (slotOwners[i] != null)
            {
                continue;
            }

            if (!TryGetSlotWorldPosition(i, out Vector3 slotPosition))
            {
                continue;
            }

            float sqrDistance = (slotPosition - enemyPosition).sqrMagnitude;
            if (sqrDistance < bestSqrDistance)
            {
                bestSqrDistance = sqrDistance;
                bestSlotIndex = i;
            }
        }

        if (bestSlotIndex < 0)
        {
            return false;
        }

        slotOwners[bestSlotIndex] = enemy;
        slotIndex = bestSlotIndex;
        return true;
    }

    public void ReleaseSlot(BasicMeleeEnemy enemy)
    {
        if (enemy == null)
        {
            return;
        }

        for (int i = 0; i < slotOwners.Length; i++)
        {
            if (slotOwners[i] == enemy)
            {
                slotOwners[i] = null;
            }
        }
    }

    public void RegisterCandidate(BasicMeleeEnemy enemy)
    {
    }

    public void UnregisterCandidate(BasicMeleeEnemy enemy)
    {
        ReleaseSlot(enemy);
    }

    public bool HasSlot(BasicMeleeEnemy enemy, out int slotIndex)
    {
        slotIndex = -1;
        if (enemy == null)
        {
            return false;
        }

        for (int i = 0; i < slotCount; i++)
        {
            if (slotOwners[i] == enemy)
            {
                slotIndex = i;
                return true;
            }
        }

        return false;
    }

    public bool TryGetSlotWorldPosition(int slotIndex, out Vector3 position)
    {
        return TryGetSlotWorldPosition(slotIndex, idealAttackDistance, out position);
    }

    public bool TryGetSlotWorldPosition(int slotIndex, float attackDistance, out Vector3 position)
    {
        position = Vector3.zero;
        if (slotIndex < 0 || slotIndex >= slotCount || Target == null)
        {
            return false;
        }

        RefreshSlotPositionCache(attackDistance);
        if (cachedSlotValid[slotIndex])
        {
            position = cachedSlotPositions[slotIndex];
            return true;
        }

        return false;
    }

    public bool TryGetRandomRoamPosition(float minRadius, float maxRadius, out Vector3 position)
    {
        position = Vector3.zero;
        if (Target == null)
        {
            return false;
        }

        float radiusMin = Mathf.Max(0.1f, Mathf.Min(minRadius, maxRadius));
        float radiusMax = Mathf.Max(radiusMin, maxRadius);
        Vector3 center = GetTargetGroundPosition();

        for (int i = 0; i < 8; i++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude <= 0.001f)
            {
                direction = Vector2.right;
            }

            float radius = Random.Range(radiusMin, radiusMax);
            Vector3 candidate = center + new Vector3(direction.x, 0f, direction.y) * radius;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, navMeshSampleDistance, NavMesh.AllAreas))
            {
                position = hit.position;
                return true;
            }
        }

        return false;
    }

    public bool ShouldReleaseSlot(BasicMeleeEnemy enemy)
    {
        if (enemy == null || !enemy.IsAlive || Target == null)
        {
            return true;
        }

        return !enemy.gameObject.activeInHierarchy;
    }

    private void EnsureTarget()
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
            }
        }
        catch (UnityException)
        {
        }
    }

    private void CleanupInvalidOwners()
    {
        for (int i = 0; i < slotOwners.Length; i++)
        {
            BasicMeleeEnemy owner = slotOwners[i];
            if (owner == null || !owner.gameObject.activeInHierarchy || ShouldReleaseSlot(owner))
            {
                slotOwners[i] = null;
            }
        }
    }

    private void ClearSlots()
    {
        for (int i = 0; i < slotOwners.Length; i++)
        {
            slotOwners[i] = null;
        }
    }

    private void RefreshSlotPositionCache(float attackDistance)
    {
        if (target == null)
        {
            return;
        }

        float clampedAttackDistance = Mathf.Max(0.1f, attackDistance);
        int currentSlotCount = Mathf.Clamp(slotCount, 1, DefaultSlotCount);
        Vector3 targetPosition = GetTargetGroundPosition();
        Vector3 toCachedTargetPosition = targetPosition - cachedTargetPosition;
        toCachedTargetPosition.y = 0f;

        bool targetMoved = toCachedTargetPosition.sqrMagnitude >= slotPositionRefreshDistance * slotPositionRefreshDistance;
        bool attackDistanceChanged = Mathf.Abs(clampedAttackDistance - cachedAttackDistance) > 0.01f;
        bool slotCountChanged = currentSlotCount != cachedSlotCount;
        bool refreshIntervalElapsed = Time.time >= nextSlotPositionRefreshTime;

        if (!targetMoved && !attackDistanceChanged && !slotCountChanged && !refreshIntervalElapsed)
        {
            return;
        }

        cachedTargetPosition = targetPosition;
        cachedAttackDistance = clampedAttackDistance;
        cachedSlotCount = currentSlotCount;
        nextSlotPositionRefreshTime = Time.time + slotPositionRefreshInterval;

        for (int i = 0; i < cachedSlotValid.Length; i++)
        {
            cachedSlotValid[i] = false;
        }

        for (int i = 0; i < currentSlotCount; i++)
        {
            float angle = i * (360f / currentSlotCount);
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 candidate = targetPosition + direction * clampedAttackDistance;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, navMeshSampleDistance, NavMesh.AllAreas))
            {
                cachedSlotPositions[i] = hit.position;
                cachedSlotValid[i] = true;
            }
        }
    }

    private Vector3 GetTargetGroundPosition()
    {
        if (target == null)
        {
            return hasCachedGroundTargetPosition ? cachedGroundTargetPosition : Vector3.zero;
        }

        if (NavMesh.SamplePosition(target.position, out NavMeshHit hit, targetGroundSampleDistance, NavMesh.AllAreas))
        {
            cachedGroundTargetPosition = hit.position;
            hasCachedGroundTargetPosition = true;
            return cachedGroundTargetPosition;
        }

        return hasCachedGroundTargetPosition ? cachedGroundTargetPosition : target.position;
    }

    private void OnDrawGizmos()
    {
        if (!drawSlotGizmos || target == null)
        {
            return;
        }

        int currentSlotCount = Mathf.Clamp(slotCount, 1, DefaultSlotCount);
        float attackDistance = Mathf.Max(0.1f, idealAttackDistance);
        Vector3 center = target.position;

        for (int i = 0; i < currentSlotCount; i++)
        {
            float angle = i * (360f / currentSlotCount);
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 slotPosition = center + direction * attackDistance;

            if (Application.isPlaying && i < cachedSlotValid.Length && cachedSlotValid[i])
            {
                slotPosition = cachedSlotPositions[i];
            }

            bool occupied = i < slotOwners.Length
                && slotOwners[i] != null
                && slotOwners[i].gameObject.activeInHierarchy;

            Vector3 gizmoPosition = slotPosition + Vector3.up * 0.1f;
            Gizmos.color = occupied ? new Color(1f, 0.2f, 0.1f, 0.9f) : new Color(0.2f, 1f, 0.35f, 0.9f);
            Gizmos.DrawSphere(gizmoPosition, slotGizmoRadius);

            Gizmos.color = occupied ? new Color(1f, 0.2f, 0.1f, 0.35f) : new Color(0.2f, 1f, 0.35f, 0.35f);
            Gizmos.DrawLine(center + Vector3.up * 0.1f, gizmoPosition);
        }
    }
}
