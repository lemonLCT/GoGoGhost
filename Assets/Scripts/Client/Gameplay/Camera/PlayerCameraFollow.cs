using UnityEngine;
#if UNITY_EDITOR
using Input = GoGoGhostInput;
#endif

public class PlayerCameraFollow : MonoBehaviour
{
    internal static event System.Action<PlayerCameraFollow> Starting;

    private const float DefaultThirdPersonDistance = 4f;

    [Header("Follow Target")]
    [SerializeField] private Transform target;
    [SerializeField, Min(0.01f)] private float distance = 6f;
    [SerializeField] private Vector3 focusOffset = new Vector3(0f, 0.8f, 0f);

    [Header("构图")]
    [SerializeField] private Vector2 targetViewportPosition = new Vector2(0.42f, 0.42f);

    [Header("Smoothing")]
    [SerializeField, Min(0.01f)] private float positionSmoothTime = 0.12f;
    [SerializeField, Min(0.01f)] private float rotationSmoothTime = 0.08f;
    [SerializeField] private bool useCurrentViewOnStart = true;
    [SerializeField] private bool snapToTargetOnStart = false;

    [Header("Mouse Look")]
    [SerializeField, Min(0f)] private float mouseSensitivity = 2f;
    [SerializeField] private bool invertY = false;
    [SerializeField] private float minPitch = -89f;
    [SerializeField] private float maxPitch = 89f;

    [Header("Collision")]
    [SerializeField] private LayerMask collisionLayers = Physics.DefaultRaycastLayers;
    [SerializeField] private bool useMapAndObstacleCollisionLayers = true;
    [SerializeField, Min(0.01f)] private float collisionRadius = 0.25f;
    [SerializeField, Min(0f)] private float collisionOffset = 0.1f;
    [SerializeField, Min(0.01f)] private float minDistance = 1.2f;
    [SerializeField, Min(0.01f)] private float cameraDistanceSmoothTime = 0.08f;

    [Header("Cursor")]
    [SerializeField] private bool lockCursorOnStart = true;
    [SerializeField] private bool allowCursorUnlockWithEscape = true;
    [SerializeField] private bool relockCursorOnLeftClick = true;


    private SettingsManager settingsManager;        // 全局设置管理器，用于获取鼠标灵敏度和Y轴反转设置

    private Camera cameraComponent;
    private CharacterController targetCharacterController;
    private Collider targetCollider;
    private Transform cachedTarget;
    private Vector3 smoothedFocusPosition;
    private Vector3 focusVelocity;
    private float yaw;
    private float pitch;
    private float targetYaw;
    private float targetPitch;
    private float yawVelocity;
    private float pitchVelocity;
    private float currentCameraDistance;
    private float cameraDistanceVelocity;
    private Vector3 currentFollowOffset;
    private Vector3 localFollowOffset;
    private Vector3 followOffsetVelocity;
    private bool hasSmoothedFocusPosition;
    private bool hasWarnedParenting;
    private bool hasStarted;
    private bool useDesignedViewOnStart;
    private readonly RaycastHit[] collisionHitBuffer = new RaycastHit[32];
    
    // 全局设置变量
    public float MouseSensitivity => mouseSensitivity;  // 获取鼠标灵敏度
    public bool InvertY => invertY;                     // 获取Y轴反转设置


    public Transform Target
    {
        get => target;
        set
        {
            target = value;
            CacheTargetComponents();
            cameraDistanceVelocity = 0f;
            hasSmoothedFocusPosition = false;
            hasWarnedParenting = false;

            if (hasStarted && target != null && useCurrentViewOnStart)
            {
                CaptureCurrentViewFromTransform();
            }
            else
            {
                currentCameraDistance = distance;
            }
        }
    }

    private void Awake()
    {
        cameraComponent = GetComponent<Camera>();
        CacheTargetComponents();
    }

    private void OnEnable()
    {
        if (lockCursorOnStart)
        {
            LockCursor();
        }
    }

    private void Start()
    {
        Starting?.Invoke(this);

        hasStarted = true;
        useDesignedViewOnStart = ShouldUseDesignedViewOnStart();
        NormalizeRuntimeSettings();

        if (lockCursorOnStart)
        {
            LockCursor();
        }

        ConfigureCollisionLayers();

        Vector3 eulerAngles = transform.eulerAngles;
        yaw = NormalizeAngle(eulerAngles.y);
        pitch = Mathf.Clamp(NormalizeAngle(eulerAngles.x), minPitch, maxPitch);
        targetYaw = yaw;
        targetPitch = pitch;
        currentCameraDistance = distance;

        if (target == null)
        {
            return;
        }

        CacheTargetComponents();
        WarnIfCameraIsChildOfTarget();
        smoothedFocusPosition = GetTargetBodyPosition();
        hasSmoothedFocusPosition = true;

        if (useCurrentViewOnStart && !useDesignedViewOnStart)
        {
            CaptureCurrentViewFromTransform();
        }
        else if (snapToTargetOnStart || useDesignedViewOnStart)
        {
            Quaternion desiredRotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredPosition = GetDesiredPosition(desiredRotation, smoothedFocusPosition, distance);
            currentFollowOffset = desiredPosition - GetCollisionPivotPosition();
            currentCameraDistance = currentFollowOffset.magnitude;
            transform.position = desiredPosition;
            transform.rotation = desiredRotation;
        }
    }
    
    private void OnDestroy()
    {
        if (settingsManager != null)
        {
            settingsManager.SettingsChanged -= HandleSettingsChanged;
        }
    }

    public void Init(SettingsManager settingsManager)
    {
        if (this.settingsManager != null)
            this.settingsManager.SettingsChanged -= HandleSettingsChanged;

        this.settingsManager = settingsManager;
        mouseSensitivity = settingsManager.MouseSensitivity;
        invertY = settingsManager.InvertY;
        settingsManager.SettingsChanged += HandleSettingsChanged;
    }

    private void HandleSettingsChanged(SettingsSaveData settings)
    {
        mouseSensitivity = settings.MouseSensitivity;
        invertY = settings.InvertY;
    }

    
    //---------------------------------------------------------------------


    private void CaptureCurrentViewFromTransform()
    {
        if (target == null)
        {
            return;
        }

        CacheTargetComponents();
        smoothedFocusPosition = GetTargetBodyPosition();
        hasSmoothedFocusPosition = true;

        Vector3 currentOffset = transform.position - GetCollisionPivotPosition();
        distance = Mathf.Max(transform.InverseTransformPoint(smoothedFocusPosition).z, 0.01f);
        currentCameraDistance = currentOffset.magnitude;
        currentFollowOffset = currentOffset;
        if (currentOffset.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        localFollowOffset = Quaternion.Inverse(transform.rotation) * currentOffset;
        followOffsetVelocity = Vector3.zero;
        cameraDistanceVelocity = 0f;
        focusVelocity = Vector3.zero;
        SetAnglesFromTransform(true);
    }

    private bool ShouldUseDesignedViewOnStart()
    {
        return distance <= minDistance + 0.05f;
    }

    private void NormalizeRuntimeSettings()
    {
        if (useDesignedViewOnStart)
        {
            distance = DefaultThirdPersonDistance;
            currentFollowOffset = Vector3.zero;
            localFollowOffset = Vector3.zero;
        }

        minDistance = Mathf.Min(minDistance, Mathf.Max(0.01f, distance - 0.05f));
        currentCameraDistance = Mathf.Max(distance, minDistance);
    }

    private void LateUpdate()
    {
        UpdateCursorLockInput();

        if (target == null)
        {
            return;
        }

        WarnIfCameraIsChildOfTarget();
        UpdateSmoothedFocusPosition();
        UpdateTargetAngles();
        SmoothAngles();

        Quaternion desiredRotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desiredOffset = GetDesiredFollowOffset(desiredRotation);
        float targetCameraDistance = GetCollisionAdjustedDistance(desiredOffset);
        UpdateCurrentCameraDistance(targetCameraDistance);
        UpdateCurrentFollowOffset(currentCameraDistance, desiredOffset);
        Vector3 desiredPosition = GetCollisionPivotPosition() + currentFollowOffset;

        transform.position = desiredPosition;
        transform.rotation = desiredRotation;
    }

    private void UpdateTargetAngles()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        targetYaw += mouseX;
        targetPitch += invertY ? mouseY : -mouseY;
        targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);
    }

    private void UpdateCursorLockInput()
    {
        if (allowCursorUnlockWithEscape && Input.GetKeyDown(KeyCode.Escape))
        {
            UnlockCursor();
            return;
        }

        if (relockCursorOnLeftClick && Input.GetMouseButtonDown(0))
        {
            LockCursor();
        }
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void SmoothAngles()
    {
        yaw = Mathf.SmoothDampAngle(
            yaw,
            targetYaw,
            ref yawVelocity,
            rotationSmoothTime,
            Mathf.Infinity,
            Time.deltaTime);
        pitch = Mathf.SmoothDampAngle(
            pitch,
            targetPitch,
            ref pitchVelocity,
            rotationSmoothTime,
            Mathf.Infinity,
            Time.deltaTime);
    }

    private void UpdateSmoothedFocusPosition()
    {
        Vector3 targetFocusPosition = GetTargetBodyPosition();
        if (!hasSmoothedFocusPosition)
        {
            smoothedFocusPosition = targetFocusPosition;
            hasSmoothedFocusPosition = true;
            return;
        }

        smoothedFocusPosition = Vector3.SmoothDamp(
            smoothedFocusPosition,
            targetFocusPosition,
            ref focusVelocity,
            positionSmoothTime,
            Mathf.Infinity,
            Time.deltaTime);
    }

    private Vector3 GetDesiredPosition(Quaternion desiredRotation, Vector3 bodyPosition, float cameraDistance)
    {
        if (cameraComponent == null)
        {
            cameraComponent = GetComponent<Camera>();
        }

        float halfFrustumHeight = cameraDistance
            * Mathf.Tan(cameraComponent.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float horizontalOffset = (0.5f - targetViewportPosition.x)
            * halfFrustumHeight
            * 2f
            * cameraComponent.aspect;
        float verticalOffset = (0.5f - targetViewportPosition.y)
            * halfFrustumHeight
            * 2f;
        Vector3 cameraOffset = new Vector3(horizontalOffset, verticalOffset, -cameraDistance);
        return bodyPosition + desiredRotation * cameraOffset;
    }

    private float GetCollisionAdjustedDistance(Vector3 cameraDirection)
    {
        float maxDistance = cameraDirection.magnitude;
        if (maxDistance <= 0.0001f)
        {
            return Mathf.Max(maxDistance, 0.01f);
        }

        float closestHitDistance = maxDistance;
        Vector3 collisionPivotPosition = GetCollisionPivotPosition();
        int hitCount = CollectCollisionHits(
            collisionPivotPosition,
            cameraDirection.normalized,
            maxDistance);

        if (hitCount == collisionHitBuffer.Length
            && Physics.SphereCast(
                collisionPivotPosition,
                collisionRadius,
                cameraDirection.normalized,
                out RaycastHit closestHit,
                maxDistance,
                collisionLayers,
                QueryTriggerInteraction.Ignore)
            && !IsIgnoredCollisionCollider(closestHit.collider))
        {
            closestHitDistance = closestHit.distance;
        }

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = collisionHitBuffer[i];
            if (IsIgnoredCollisionCollider(hit.collider))
            {
                continue;
            }

            if (hit.distance < closestHitDistance)
            {
                closestHitDistance = hit.distance;
            }
        }

        if (closestHitDistance < maxDistance)
        {
            return Mathf.Max(closestHitDistance - collisionOffset, 0.01f);
        }

        return maxDistance;
    }

    private int CollectCollisionHits(Vector3 origin, Vector3 direction, float maxDistance)
    {
        return Physics.SphereCastNonAlloc(
            origin,
            collisionRadius,
            direction,
            collisionHitBuffer,
            maxDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore);
    }

    private void ConfigureCollisionLayers()
    {
        if (!useMapAndObstacleCollisionLayers)
        {
            return;
        }

        int mapLayer = LayerMask.NameToLayer("Map");
        int obstacleLayer = LayerMask.NameToLayer("Obstacle");
        int worldLayerMask = 0;

        if (mapLayer >= 0)
        {
            worldLayerMask |= 1 << mapLayer;
        }

        if (obstacleLayer >= 0)
        {
            worldLayerMask |= 1 << obstacleLayer;
        }

        if (worldLayerMask != 0)
        {
            collisionLayers = worldLayerMask;
        }
    }

    private void UpdateCurrentCameraDistance(float targetCameraDistance)
    {
        if (currentCameraDistance <= 0f)
        {
            currentCameraDistance = distance;
        }

        if (targetCameraDistance < currentCameraDistance)
        {
            currentCameraDistance = targetCameraDistance;
            cameraDistanceVelocity = 0f;
            return;
        }

        currentCameraDistance = Mathf.SmoothDamp(
            currentCameraDistance,
            targetCameraDistance,
            ref cameraDistanceVelocity,
            cameraDistanceSmoothTime,
            Mathf.Infinity,
            Time.deltaTime);
    }

    private Vector3 GetDesiredFollowOffset(Quaternion desiredRotation)
    {
        Vector3 desiredPosition = GetDesiredPosition(
            desiredRotation,
            smoothedFocusPosition,
            Mathf.Max(distance, 0.01f));
        return desiredPosition - GetCollisionPivotPosition();
    }

    private void UpdateCurrentFollowOffset(float cameraDistance, Vector3 desiredOffset)
    {
        if (desiredOffset.sqrMagnitude <= 0.0001f)
        {
            currentFollowOffset = transform.rotation * Vector3.back * Mathf.Max(cameraDistance, 0.01f);
            return;
        }

        Vector3 targetOffset = desiredOffset.normalized * Mathf.Max(cameraDistance, 0.01f);
        bool isCollisionPullingCloser = cameraDistance < desiredOffset.magnitude;
        if (isCollisionPullingCloser)
        {
            currentFollowOffset = targetOffset;
            followOffsetVelocity = Vector3.zero;
            return;
        }

        currentFollowOffset = Vector3.SmoothDamp(
            currentFollowOffset,
            targetOffset,
            ref followOffsetVelocity,
            cameraDistanceSmoothTime,
            Mathf.Infinity,
            Time.deltaTime);
    }

    private bool IsTargetCollider(Collider hitCollider)
    {
        if (target == null)
        {
            return false;
        }

        Transform hitTransform = hitCollider.transform;
        return hitTransform == target || hitTransform.IsChildOf(target);
    }

    private bool IsIgnoredCollisionCollider(Collider hitCollider)
    {
        return hitCollider == null || IsTargetCollider(hitCollider);
    }

    private Vector3 GetTargetBodyPosition()
    {
        if (cachedTarget != target)
        {
            CacheTargetComponents();
        }

        if (targetCharacterController != null)
        {
            return targetCharacterController.bounds.center;
        }

        if (targetCollider != null)
        {
            return targetCollider.bounds.center;
        }

        return target.position;
    }

    private Vector3 GetCollisionPivotPosition()
    {
        if (target == null)
        {
            return smoothedFocusPosition;
        }

        return smoothedFocusPosition + target.TransformDirection(focusOffset);
    }

    private void SetAnglesFromOffset(Vector3 offsetFromFocus)
    {
        Vector3 currentDirection = offsetFromFocus.normalized;
        yaw = Mathf.Atan2(currentDirection.x, -currentDirection.z) * Mathf.Rad2Deg;
        pitch = Mathf.Asin(currentDirection.y) * Mathf.Rad2Deg;
        minPitch = Mathf.Min(minPitch, pitch);
        maxPitch = Mathf.Max(maxPitch, pitch);
        targetYaw = yaw;
        targetPitch = pitch;
    }

    private void SetAnglesFromTransform(bool expandPitchLimits)
    {
        Vector3 eulerAngles = transform.eulerAngles;
        yaw = NormalizeAngle(eulerAngles.y);
        pitch = NormalizeAngle(eulerAngles.x);

        if (expandPitchLimits)
        {
            minPitch = Mathf.Min(minPitch, pitch);
            maxPitch = Mathf.Max(maxPitch, pitch);
        }
        else
        {
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        targetYaw = yaw;
        targetPitch = pitch;
    }

    private void CacheTargetComponents()
    {
        cachedTarget = target;
        targetCharacterController = target != null ? target.GetComponent<CharacterController>() : null;
        targetCollider = target != null ? target.GetComponent<Collider>() : null;
    }

    private void WarnIfCameraIsChildOfTarget()
    {
        if (hasWarnedParenting || target == null || transform == target || !transform.IsChildOf(target))
        {
            return;
        }

        Debug.LogWarning(
            "PlayerCameraFollow is on a camera under the target hierarchy. " +
            "Parenting the camera to the player can weaken or break smooth follow. " +
            "Keep Main Camera outside the player hierarchy and assign Target instead.",
            this);
        hasWarnedParenting = true;
    }

    private static float NormalizeAngle(float angle)
    {
        return Mathf.Repeat(angle + 180f, 360f) - 180f;
    }
}
