using UnityEngine;
#if UNITY_EDITOR
using Input = GoGoGhostInput;
#endif
using UnityEngine.Serialization;
using System;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField, FormerlySerializedAs("maxHealth"), Min(1f)] private float baseMaxHealth = 100f;
    [SerializeField, Min(0f)] private float bonusMaxHealth;
    [SerializeField, Min(0f)] private float currentHealth = 100f;

    [Header("Defense")]
    [SerializeField, Min(0f)] private float baseArmor = 30f;
    [SerializeField, Min(0f)] private float bonusArmor;
    [SerializeField, Min(0f)] private float baseMagicResist = 30f;
    [SerializeField, Min(0f)] private float bonusMagicResist;

    [Header("局内强化倍率")]
    [SerializeField, Min(0f)] private float outgoingDamageMultiplier = 1f;
    [SerializeField, Min(0f)] private float weaponFireRateMultiplier = 1f;
    [SerializeField, Min(0f)] private float moveSpeedMultiplier = 1f;

    [Header("Movement")]
    [SerializeField, FormerlySerializedAs("moveSpeed"), Min(0f)] private float baseMoveSpeed = 5f;
    [SerializeField, FormerlySerializedAs("sprintSpeed"), Min(0f)] private float baseSprintSpeed = 8f;
    [SerializeField] private Transform cameraTransform;

    [Header("Jump And Gravity")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float groundedVelocity = -2f;
    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField] private float groundCheckDistance = 0.08f;
    [SerializeField] private LayerMask groundCheckMask = ~0;

    [Header("Fall Damping")]
    [SerializeField, Range(0f, 1f)] private float upwardImpulseGravityMultiplier = 0.35f;
    [SerializeField, Min(0f)] private float upwardImpulseGravityRecoverySpeed = 2.5f;
    [SerializeField, Min(0f)] private float upwardImpulseThreshold = 0.05f;

    [Header("Upward Lift")]
    [SerializeField, Min(0f)] private float upwardLiftImpulseToSpeed = 1f;
    [SerializeField, Min(0f)] private float maxUpwardLiftSpeed = 4f;
    [SerializeField, Min(0f)] private float upwardLiftAcceleration = 8f;
    [SerializeField, Min(0f)] private float upwardLiftReleaseSpeed = 1.25f;
    [SerializeField, Min(0f)] private float upwardLiftStopThreshold = 0.01f;

    [Header("External Impulse")]
    [SerializeField] private float externalImpulseDamping = 12f;

    [Header("Debug")]
    [SerializeField] private float groundDebugInterval = 0.25f;

    


    private CharacterController characterController;
    private Vector3 verticalVelocity;
    private Vector3 externalImpulseVelocity;
    private bool isGrounded;
    private bool raycastGrounded;
    private float jumpBufferCounter;
    private bool jumpPressedThisFrame;
    private bool hasLoggedGroundState;
    private bool previousLoggedGrounded;
    private float nextGroundDebugTime;
    private float currentGravityMultiplier = 1f;
    private float targetUpwardLiftSpeed;
    private float currentUpwardLiftSpeed;
    private Camera cachedMainCamera;


    // 事件
    public int KillCount { get; private set; }
    public event Action<int> KillCountChanged;
    public event Action<PlayerController> Died; // 人物血量归零

    public Vector3 CenterPosition => characterController != null ? characterController.bounds.center : transform.position;
    public bool IsAlive => currentHealth > 0f;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => baseMaxHealth + bonusMaxHealth;
    public float Armor => baseArmor + bonusArmor;
    public float MagicResist => baseMagicResist + bonusMagicResist;
    public float OutgoingDamageMultiplier => outgoingDamageMultiplier;
    public float WeaponFireRateMultiplier => weaponFireRateMultiplier;
    public float MoveSpeedMultiplier => moveSpeedMultiplier;

    


    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        currentHealth = Mathf.Clamp(currentHealth, 0f, MaxHealth);
        isGrounded = characterController.isGrounded;
    }

    private void OnValidate()
    {
        baseMaxHealth = Mathf.Max(1f, baseMaxHealth);
        bonusMaxHealth = Mathf.Max(0f, bonusMaxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0f, MaxHealth);
        baseArmor = Mathf.Max(0f, baseArmor);
        bonusArmor = Mathf.Max(0f, bonusArmor);
        baseMagicResist = Mathf.Max(0f, baseMagicResist);
        bonusMagicResist = Mathf.Max(0f, bonusMagicResist);
        outgoingDamageMultiplier = Mathf.Max(0f, outgoingDamageMultiplier);
        weaponFireRateMultiplier = Mathf.Max(0f, weaponFireRateMultiplier);
        moveSpeedMultiplier = Mathf.Max(0f, moveSpeedMultiplier);
        baseMoveSpeed = Mathf.Max(0f, baseMoveSpeed);
        baseSprintSpeed = Mathf.Max(0f, baseSprintSpeed);
        upwardImpulseGravityMultiplier = Mathf.Clamp01(upwardImpulseGravityMultiplier);
        upwardImpulseGravityRecoverySpeed = Mathf.Max(0f, upwardImpulseGravityRecoverySpeed);
        upwardImpulseThreshold = Mathf.Max(0f, upwardImpulseThreshold);
        upwardLiftImpulseToSpeed = Mathf.Max(0f, upwardLiftImpulseToSpeed);
        maxUpwardLiftSpeed = Mathf.Max(0f, maxUpwardLiftSpeed);
        upwardLiftAcceleration = Mathf.Max(0f, upwardLiftAcceleration);
        upwardLiftReleaseSpeed = Mathf.Max(0f, upwardLiftReleaseSpeed);
        upwardLiftStopThreshold = Mathf.Max(0f, upwardLiftStopThreshold);
    }

    private void Start()
    {
        Debug.LogWarning(
            $"[PlayerController Debug] Active on {name}, " +
            $"controllerEnabled={characterController.enabled}, " +
            $"controllerIsGrounded={characterController.isGrounded}, " +
            $"position={transform.position}",
            this);
    }

    private void Update()
    {
        jumpPressedThisFrame = Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.Space);
        raycastGrounded = CheckGroundedByRaycast();
        isGrounded = isGrounded || characterController.isGrounded || raycastGrounded;

        FaceCameraDirectionOnPlane();
        Move();
    }

    public void AddExternalImpulse(Vector3 impulse)
    {
        externalImpulseVelocity += impulse;
    }

    public void TakeDamage(float damage)
    {
        TakeDamage(new DamageInfo(damage, null));
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        TakeDamage(damageInfo.Amount, PowerDamageType.Physical);
    }

    public void TakeDamage(float damage, PowerDamageType damageType)
    {
        if (!IsAlive || damage <= 0f)
        {
            return;
        }

        float effectiveDamage = CalculateDamageAfterResistance(damage, damageType);
        currentHealth = Mathf.Max(0f, currentHealth - effectiveDamage);
        // 造成伤害后判定死亡，则触发死亡事件
        if (!IsAlive)
        {
            Died?.Invoke(this);
        }
    }

    public bool RestoreHealth(float amount)
    {
        if (!IsAlive || amount <= 0f || currentHealth >= MaxHealth)
        {
            return false;
        }

        currentHealth = Mathf.Min(MaxHealth, currentHealth + amount);
        return true;
    }

    public void AddMaxHealth(float amount, bool healAddedHealth)
    {
        if (amount <= 0f)
        {
            return;
        }

        bonusMaxHealth += amount;
        if (healAddedHealth)
        {
            currentHealth = Mathf.Min(MaxHealth, currentHealth + amount);
        }
    }

    public void AddOutgoingDamageMultiplier(float additiveMultiplier)
    {
        outgoingDamageMultiplier = Mathf.Max(0f, outgoingDamageMultiplier + additiveMultiplier);
    }

    public void AddArmor(float amount)
    {
        bonusArmor = Mathf.Max(0f, bonusArmor + amount);
    }

    public void AddMagicResist(float amount)
    {
        bonusMagicResist = Mathf.Max(0f, bonusMagicResist + amount);
    }

    public void AddWeaponFireRateMultiplier(float additiveMultiplier)
    {
        weaponFireRateMultiplier = Mathf.Max(0f, weaponFireRateMultiplier + additiveMultiplier);
    }

    public void AddMoveSpeedMultiplier(float additiveMultiplier)
    {
        moveSpeedMultiplier = Mathf.Max(0f, moveSpeedMultiplier + additiveMultiplier);
    }

    internal void RecordKill()
    {
        SetKillCount(KillCount + 1);
    }

    private void SetKillCount(int value)
    {
        if (KillCount == value) return;
        KillCount = value;
        KillCountChanged?.Invoke(KillCount);
    }

    public PlayerSaveData CaptureSaveData()
    {
        return new PlayerSaveData(currentHealth, KillCount);
    }

    public void RestoreSaveData(PlayerSaveData data)
    {
        currentHealth = Mathf.Clamp(data.CurrentHealth, 0f, MaxHealth);
        SetKillCount(data.KillCount);
    }

    public void ResetRunStats()
    {
        SetKillCount(0);
        bonusMaxHealth = 0f;
        bonusArmor = 0f;
        bonusMagicResist = 0f;
        outgoingDamageMultiplier = 1f;
        weaponFireRateMultiplier = 1f;
        moveSpeedMultiplier = 1f;
        currentHealth = baseMaxHealth;
        verticalVelocity = Vector3.zero;
        externalImpulseVelocity = Vector3.zero;
        targetUpwardLiftSpeed = 0f;
        currentUpwardLiftSpeed = 0f;
    }

    private void Move()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 inputDirection = new Vector3(horizontal, 0f, vertical);
        if (inputDirection.sqrMagnitude > 1f)
        {
            inputDirection.Normalize();
        }

        bool isSprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        float currentSpeed = (isSprinting ? baseSprintSpeed : baseMoveSpeed) * moveSpeedMultiplier;
        Transform movementReference = GetMovementReference();
        Vector3 cameraForward = movementReference.forward;
        Vector3 cameraRight = movementReference.right;
        cameraForward.y = 0f;
        cameraRight.y = 0f;
        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 movementDirection = cameraForward * inputDirection.z + cameraRight * inputDirection.x;
        if (movementDirection.sqrMagnitude > 1f)
        {
            movementDirection.Normalize();
        }

        Vector3 movement = movementDirection * currentSpeed;

        ApplyGravityAndJump();
        ApplyUpwardLift();

        Vector3 upwardLiftVelocity = Vector3.up * currentUpwardLiftSpeed;
        Vector3 totalVelocity = movement + verticalVelocity + externalImpulseVelocity + upwardLiftVelocity;
        CollisionFlags collisionFlags = characterController.Move(totalVelocity * Time.deltaTime);
        isGrounded = (collisionFlags & CollisionFlags.Below) != 0;
        DecayExternalImpulse();

        DebugGroundState(collisionFlags);
    }

    private float CalculateDamageAfterResistance(float damage, PowerDamageType damageType)
    {
        switch (damageType)
        {
            case PowerDamageType.Physical:
                return damage * GetResistanceDamageMultiplier(Armor);
            case PowerDamageType.Magic:
                return damage * GetResistanceDamageMultiplier(MagicResist);
            case PowerDamageType.True:
                return damage;
            default:
                return damage;
        }
    }

    private static float GetResistanceDamageMultiplier(float resistance)
    {
        return resistance >= 0f
            ? 100f / (100f + resistance)
            : 2f - 100f / (100f - resistance);
    }

    private void DecayExternalImpulse()
    {
        if (externalImpulseVelocity.sqrMagnitude <= 0.0001f)
        {
            externalImpulseVelocity = Vector3.zero;
            return;
        }

        float dampingFactor = 1f - Mathf.Exp(-externalImpulseDamping * Time.deltaTime);
        externalImpulseVelocity = Vector3.Lerp(externalImpulseVelocity, Vector3.zero, dampingFactor);
    }

    private void ApplyUpwardLift()
    {
        if (targetUpwardLiftSpeed <= upwardLiftStopThreshold && currentUpwardLiftSpeed <= upwardLiftStopThreshold)
        {
            targetUpwardLiftSpeed = 0f;
            currentUpwardLiftSpeed = 0f;
            return;
        }

        currentUpwardLiftSpeed = Mathf.MoveTowards(
            currentUpwardLiftSpeed,
            targetUpwardLiftSpeed,
            upwardLiftAcceleration * Time.deltaTime);

        targetUpwardLiftSpeed = Mathf.MoveTowards(
            targetUpwardLiftSpeed,
            0f,
            upwardLiftReleaseSpeed * Time.deltaTime);
    }

    private Transform GetMovementReference()
    {
        if (cameraTransform != null)
        {
            return cameraTransform;
        }

        Camera mainCamera = GetMainCamera();
        if (mainCamera != null)
        {
            return mainCamera.transform;
        }

        return transform;
    }

    private Camera GetMainCamera()
    {
        if (cachedMainCamera == null || !cachedMainCamera.isActiveAndEnabled)
        {
            cachedMainCamera = Camera.main;
        }

        return cachedMainCamera;
    }

    private void FaceCameraDirectionOnPlane()
    {
        Transform facingReference = GetMovementReference();
        Vector3 facingDirection = facingReference.forward;
        facingDirection.y = 0f;

        if (facingDirection.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        transform.rotation = Quaternion.LookRotation(facingDirection.normalized, Vector3.up);
    }

    private void ApplyGravityAndJump()
    {
        if (jumpPressedThisFrame)
        {
            jumpBufferCounter = jumpBufferTime;
            Debug.LogWarning(
                $"[PlayerController Jump Input] cachedIsGrounded={isGrounded}, " +
                $"controllerIsGrounded={characterController.isGrounded}, " +
                $"raycastGrounded={raycastGrounded}, " +
                $"verticalVelocityY={verticalVelocity.y:F3}, " +
                $"position={transform.position}",
                this);
        }
        else if (jumpBufferCounter > 0f)
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        bool hasActiveUpwardLift = HasActiveUpwardLift();
        bool canUseGround = !hasActiveUpwardLift && (isGrounded || characterController.isGrounded || raycastGrounded);

        if (canUseGround && verticalVelocity.y < 0f)
        {
            verticalVelocity.y = groundedVelocity;
        }

        if (canUseGround && jumpBufferCounter > 0f)
        {
            verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            isGrounded = false;
            raycastGrounded = false;
            jumpBufferCounter = 0f;
        }

        verticalVelocity.y += gravity * currentGravityMultiplier * Time.deltaTime;
        RecoverGravityMultiplier();
    }

    private void RecoverGravityMultiplier()
    {
        if (Mathf.Approximately(currentGravityMultiplier, 1f))
        {
            currentGravityMultiplier = 1f;
            return;
        }

        currentGravityMultiplier = Mathf.MoveTowards(
            currentGravityMultiplier,
            1f,
            upwardImpulseGravityRecoverySpeed * Time.deltaTime);
    }

    private bool HasActiveUpwardLift()
    {
        return targetUpwardLiftSpeed > upwardLiftStopThreshold || currentUpwardLiftSpeed > upwardLiftStopThreshold;
    }

    private bool CheckGroundedByRaycast()
    {
        Vector3 origin = transform.TransformPoint(characterController.center);
        float rayDistance = (characterController.height * 0.5f) + groundCheckDistance;

        return Physics.Raycast(
            origin,
            Vector3.down,
            rayDistance,
            groundCheckMask,
            QueryTriggerInteraction.Ignore);
    }

    private void DebugGroundState(CollisionFlags collisionFlags)
    {
        bool groundStateChanged = !hasLoggedGroundState || previousLoggedGrounded != isGrounded;
        bool shouldLog = jumpPressedThisFrame || groundStateChanged || Time.time >= nextGroundDebugTime;
        if (!shouldLog)
        {
            return;
        }

        Debug.LogWarning(
            $"[PlayerController Ground Debug] cachedIsGrounded={isGrounded}, " +
            $"controllerIsGrounded={characterController.isGrounded}, " +
            $"raycastGrounded={raycastGrounded}, " +
            $"collisionFlags={collisionFlags}, " +
            $"jumpPressed={jumpPressedThisFrame}, " +
            $"jumpBuffer={jumpBufferCounter:F3}, " +
            $"verticalVelocityY={verticalVelocity.y:F3}, " +
            $"position={transform.position}",
            this);

        hasLoggedGroundState = true;
        previousLoggedGrounded = isGrounded;
        nextGroundDebugTime = Time.time + groundDebugInterval;
    }
}
