using UnityEngine;

public class PlayerCameraFollow : MonoBehaviour
{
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
    [SerializeField] private float minPitch = -35f;
    [SerializeField] private float maxPitch = 70f;

    [Header("Collision")]
    [SerializeField] private LayerMask collisionLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0.01f)] private float collisionRadius = 0.25f;
    [SerializeField, Min(0f)] private float collisionOffset = 0.1f;
    [SerializeField, Min(0.01f)] private float minDistance = 1.2f;
    [SerializeField, Min(0.01f)] private float cameraDistanceSmoothTime = 0.08f;

    [Header("Cursor")]
    [SerializeField] private bool lockCursorOnStart = true;
    [SerializeField] private bool allowCursorUnlockWithEscape = true;
    [SerializeField] private bool relockCursorOnLeftClick = true;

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
    private bool hasSmoothedFocusPosition;
    private bool hasWarnedParenting;

    public Transform Target
    {
        get => target;
        set
        {
            target = value;
            CacheTargetComponents();
            currentCameraDistance = distance;
            cameraDistanceVelocity = 0f;
            hasSmoothedFocusPosition = false;
            hasWarnedParenting = false;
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
        if (lockCursorOnStart)
        {
            LockCursor();
        }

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

        if (useCurrentViewOnStart)
        {
            Vector3 currentOffset = transform.position - smoothedFocusPosition;
            if (currentOffset.sqrMagnitude > 0.0001f)
            {
                distance = currentOffset.magnitude;
                currentCameraDistance = distance;
                SetAnglesFromOffset(currentOffset);
            }
        }
        else if (snapToTargetOnStart)
        {
            Quaternion desiredRotation = Quaternion.Euler(pitch, yaw, 0f);
            currentCameraDistance = distance;
            transform.position = GetDesiredPosition(desiredRotation, smoothedFocusPosition, currentCameraDistance);
            transform.rotation = desiredRotation;
        }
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
        Vector3 cameraDirection = desiredRotation * Vector3.back;
        float targetCameraDistance = GetCollisionAdjustedDistance(cameraDirection);
        UpdateCurrentCameraDistance(targetCameraDistance);
        Vector3 desiredPosition = GetDesiredPosition(desiredRotation, smoothedFocusPosition, currentCameraDistance);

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
        float maxDistance = Mathf.Max(distance, 0.01f);
        float effectiveMinDistance = Mathf.Min(minDistance, maxDistance);
        float closestHitDistance = maxDistance;
        RaycastHit[] hits = Physics.SphereCastAll(
            smoothedFocusPosition,
            collisionRadius,
            cameraDirection,
            maxDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider == null || IsTargetCollider(hit.collider))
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

    private bool IsTargetCollider(Collider hitCollider)
    {
        if (target == null)
        {
            return false;
        }

        Transform hitTransform = hitCollider.transform;
        return hitTransform == target || hitTransform.IsChildOf(target);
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
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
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
