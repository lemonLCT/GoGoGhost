using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(WeaponBase))]
public sealed class WeaponPickup : MonoBehaviour
{
    [Header("Pickup")]
    [SerializeField, Min(0f)] private float pickupRadius = 2f;

    [Header("Drop")]
    [SerializeField, Min(0.1f)] private float dropForwardDistance = 3f;
    [SerializeField, Range(1f, 89f)] private float dropAngle = 60f;
    [SerializeField, Min(0f)] private float dropHeadClearance = 0.15f;
    [SerializeField, Min(0f)] private float dropForwardOffset = 0.35f;
    [SerializeField] private Vector3 dropAngularVelocity = new Vector3(0f, 4f, 1.5f);

    private WeaponBase weapon;
    private Rigidbody weaponRigidbody;
    private Collider[] weaponColliders;

    public WeaponBase Weapon => weapon;
    public float PickupRadius => pickupRadius;
    public bool IsEquipped { get; private set; }

    private void Awake()
    {
        ResolveReferences();
    }

    private void Reset()
    {
        ResolveReferences();
        EnsureRigidbody();
    }

    private void OnValidate()
    {
        pickupRadius = Mathf.Max(0f, pickupRadius);
        dropForwardDistance = Mathf.Max(0.1f, dropForwardDistance);
        dropAngle = Mathf.Clamp(dropAngle, 1f, 89f);
        dropHeadClearance = Mathf.Max(0f, dropHeadClearance);
        dropForwardOffset = Mathf.Max(0f, dropForwardOffset);
    }

    public bool CanBePickedUpBy(Transform picker)
    {
        if (IsEquipped || picker == null)
        {
            return false;
        }

        Vector3 offset = transform.position - picker.position;
        return offset.sqrMagnitude <= pickupRadius * pickupRadius;
    }

    public void AttachTo(Transform holdPoint)
    {
        if (holdPoint == null)
        {
            return;
        }

        ResolveReferences();
        Vector3 worldScale = transform.lossyScale;
        IsEquipped = true;
        transform.SetParent(holdPoint, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = GetLocalScaleForWorldScale(holdPoint, worldScale);
        SetPhysicsEnabled(false);
    }

    public void DropFrom(Transform dropOrigin)
    {
        ResolveReferences();
        IsEquipped = false;

        Transform origin = dropOrigin != null ? dropOrigin : transform;
        Vector3 forward = GetPlanarForward(origin);
        Vector3 worldPosition = GetDropStartPosition(origin, forward);
        Quaternion worldRotation = origin.rotation;
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(worldPosition, worldRotation);
        SetPhysicsEnabled(true);

        if (weaponRigidbody == null)
        {
            return;
        }

        weaponRigidbody.linearVelocity = CalculateDropVelocity(forward);
        weaponRigidbody.angularVelocity = origin.TransformDirection(dropAngularVelocity);
        weaponRigidbody.WakeUp();
    }

    private void ResolveReferences()
    {
        if (weapon == null)
        {
            weapon = GetComponent<WeaponBase>();
        }

        if (weaponRigidbody == null)
        {
            weaponRigidbody = GetComponent<Rigidbody>();
        }

        weaponColliders = GetComponentsInChildren<Collider>(true);
    }

    private void EnsureRigidbody()
    {
        if (weaponRigidbody == null)
        {
            weaponRigidbody = gameObject.AddComponent<Rigidbody>();
        }
    }

    private Vector3 GetDropStartPosition(Transform origin, Vector3 forward)
    {
        float headHeight = origin.position.y + dropHeadClearance;
        CharacterController characterController = origin.GetComponentInParent<CharacterController>();
        if (characterController != null)
        {
            headHeight = characterController.bounds.max.y + dropHeadClearance;
        }

        return new Vector3(origin.position.x, headHeight, origin.position.z) + forward * dropForwardOffset;
    }

    private Vector3 CalculateDropVelocity(Vector3 forward)
    {
        float angleRadians = dropAngle * Mathf.Deg2Rad;
        float gravityMagnitude = Mathf.Abs(Physics.gravity.y);
        float sinDoubleAngle = Mathf.Sin(2f * angleRadians);
        float speed = Mathf.Sqrt(dropForwardDistance * gravityMagnitude / Mathf.Max(0.01f, sinDoubleAngle));
        Vector3 throwDirection = forward * Mathf.Cos(angleRadians) + Vector3.up * Mathf.Sin(angleRadians);
        return throwDirection * speed;
    }

    private static Vector3 GetPlanarForward(Transform origin)
    {
        Vector3 forward = origin.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude <= 0.0001f)
        {
            return Vector3.forward;
        }

        return forward.normalized;
    }

    private static Vector3 GetLocalScaleForWorldScale(Transform parent, Vector3 worldScale)
    {
        Vector3 parentScale = parent.lossyScale;
        return new Vector3(
            DivideScale(worldScale.x, parentScale.x),
            DivideScale(worldScale.y, parentScale.y),
            DivideScale(worldScale.z, parentScale.z));
    }

    private static float DivideScale(float value, float parentValue)
    {
        if (Mathf.Abs(parentValue) <= 0.0001f)
        {
            return value;
        }

        return value / parentValue;
    }

    private void SetPhysicsEnabled(bool enabled)
    {
        EnsureRigidbody();
        weaponRigidbody.isKinematic = !enabled;
        weaponRigidbody.useGravity = enabled;
        weaponRigidbody.detectCollisions = enabled;

        for (int i = 0; i < weaponColliders.Length; i++)
        {
            weaponColliders[i].enabled = enabled;
            weaponColliders[i].isTrigger = false;
        }
    }
}
