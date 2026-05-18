using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(WeaponBase))]
public sealed class WeaponPickup : MonoBehaviour
{
    [Header("Pickup")]
    [SerializeField, Min(0f)] private float pickupRadius = 2f;

    [Header("Drop")]
    [SerializeField] private Vector3 dropLocalVelocity = new Vector3(0f, 1.2f, 1.6f);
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
        IsEquipped = true;
        transform.SetParent(holdPoint, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        SetPhysicsEnabled(false);
    }

    public void DropFrom(Transform dropOrigin)
    {
        ResolveReferences();
        IsEquipped = false;

        Transform origin = dropOrigin != null ? dropOrigin : transform;
        Vector3 worldPosition = origin.position;
        Quaternion worldRotation = origin.rotation;
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(worldPosition, worldRotation);
        SetPhysicsEnabled(true);

        if (weaponRigidbody == null)
        {
            return;
        }

        weaponRigidbody.linearVelocity = origin.TransformDirection(dropLocalVelocity);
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
