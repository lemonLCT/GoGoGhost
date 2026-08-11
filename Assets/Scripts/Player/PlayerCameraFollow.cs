using UnityEngine;

public class PlayerCameraFollow : MonoBehaviour
{
    private const float DefaultThirdPersonDistance = 4f;

    [Header("Follow Target")]
    [SerializeField] private Transform target;
    [SerializeField, Min(0.01f)] private float distance = 6f;
    [SerializeField] private Vector3 focusOffset = Vector3.zero;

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

    private void OnEnable()
    {
        if (lockCursorOnStart)
        {
            LockCursor();
        }
    }

    private void Start()
    {
        //
        Init(GameRoot.Instance.Settings);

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
        smoothedFocusPosition = GetTargetFocusPosition();
        hasSmoothedFocusPosition = true;

        if (useCurrentViewOnStart && !useDesignedViewOnStart)
        {
            CaptureCurrentViewFromTransform();
        }
        else if (snapToTargetOnStart || useDesignedViewOnStart)
        {
            Quaternion desiredRotation = Quaternion.Euler(pitch, yaw, 0f);
            currentCameraDistance = distance;
            transform.position = GetDesiredPosition(desiredRotation, smoothedFocusPosition, currentCameraDistance);
            transform.rotation = desiredRotation;
        }
    }
    
    /// <summary>
    /// 当对象被销毁时，取消订阅设置更改事件
    /// </summary>
    private void OnDestroy()
    {
        if (settingsManager != null)
        {
            settingsManager.SettingsChanged -= HandleSettingsChanged;
        }
    }


    /// <summary>
    /// 全局设置更改人物操作灵敏度和Y轴反转设置
    /// </summary>
    public void Init(SettingsManager settingsManager)
    {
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
        smoothedFocusPosition = GetTargetFocusPosition();
        hasSmoothedFocusPosition = true;

        Vector3 currentOffset = transform.position - smoothedFocusPosition;
        if (currentOffset.sqrMagnitude <= 0.0001f)
        {
            currentCameraDistance = distance;
            return;
        }

        distance = currentOffset.magnitude;
        currentCameraDistance = distance;
        currentFollowOffset = currentOffset;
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
        Vector3 desiredPosition = smoothedFocusPosition + currentFollowOffset;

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
        Vector3 targetFocusPosition = GetTargetFocusPosition();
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

    private Vector3 GetDesiredPosition(Quaternion desiredRotation, Vector3 focusPosition, float cameraDistance)
    {
        return focusPosition + desiredRotation * Vector3.back * cameraDistance;
    }

    private float GetCollisionAdjustedDistance(Vector3 cameraDirection)
    {
        if (cameraDirection.sqrMagnitude <= 0.0001f)
        {
            return Mathf.Max(distance, 0.01f);
        }

        float maxDistance = Mathf.Max(distance, 0.01f);
        float effectiveMinDistance = Mathf.Min(minDistance, maxDistance);
        float closestHitDistance = maxDistance;
        RaycastHit[] hits = Physics.SphereCastAll(
            smoothedFocusPosition,
            collisionRadius,
            cameraDirection.normalized,
            maxDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];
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
            return Mathf.Clamp(closestHitDistance - collisionOffset, effectiveMinDistance, maxDistance);
        }

        return maxDistance;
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
        return desiredRotation * Vector3.back * Mathf.Max(currentCameraDistance, 0.01f);
    }

    private void UpdateCurrentFollowOffset(float cameraDistance, Vector3 desiredOffset)
    {
        if (desiredOffset.sqrMagnitude <= 0.0001f)
        {
            currentFollowOffset = transform.rotation * Vector3.back * Mathf.Max(cameraDistance, 0.01f);
            return;
        }

        Vector3 targetOffset = desiredOffset.normalized * Mathf.Max(cameraDistance, 0.01f);
        bool isCollisionPullingCloser = cameraDistance < currentFollowOffset.magnitude;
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
        if (hitCollider == null || IsTargetCollider(hitCollider))
        {
            return true;
        }

        return hitCollider.GetComponentInParent<Bullet>() != null;
    }

    private Vector3 GetTargetFocusPosition()
    {
        if (cachedTarget != target)
        {
            CacheTargetComponents();
        }

        Vector3 localOffset = target.TransformDirection(focusOffset);
        if (targetCharacterController != null)
        {
            return targetCharacterController.bounds.center + localOffset;
        }

        if (targetCollider != null)
        {
            return targetCollider.bounds.center + localOffset;
        }

        return target.TransformPoint(focusOffset);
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
