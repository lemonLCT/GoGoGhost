using UnityEngine;

[DisallowMultipleComponent]
public class PlayerWeaponController : MonoBehaviour
{
    [SerializeField] private WeaponBase currentWeapon;
    [SerializeField] private bool findWeaponInChildrenOnAwake = true;
    [SerializeField] private PlayerController playerController;

    [Header("Weapon Pickup")]
    [SerializeField] private Transform weaponHoldPoint;
    [SerializeField, Min(0.1f)] private float pickupRadius = 2f;
    [SerializeField] private LayerMask pickupLayers = Physics.DefaultRaycastLayers;
    [SerializeField] private KeyCode pickupKey = KeyCode.E;
    [SerializeField] private KeyCode dropKey = KeyCode.R;

    public WeaponBase CurrentWeapon => currentWeapon;
    public event System.Action<WeaponBase> CurrentWeaponChanged;

    private WeaponBase subscribedWeapon;
    private WeaponPickup currentPickup;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (weaponHoldPoint == null)
        {
            weaponHoldPoint = transform;
        }

        if (currentWeapon == null && findWeaponInChildrenOnAwake)
        {
            currentWeapon = GetComponentInChildren<WeaponBase>(true);
        }

        if (currentWeapon != null)
        {
            currentPickup = ResolveWeaponPickup(currentWeapon);
            if (currentPickup != null)
            {
                currentPickup.AttachTo(weaponHoldPoint);
            }

            currentWeapon.RefreshRuntimeStats();
        }
    }

    private void OnEnable()
    {
        SubscribeToWeapon(currentWeapon);
        CurrentWeaponChanged?.Invoke(currentWeapon);
    }

    private void Update()
    {
        if (Input.GetKeyDown(pickupKey))
        {
            TryEquipNearestWeapon();
        }

        if (Input.GetKeyDown(dropKey))
        {
            DropCurrentWeapon();
        }

        if (currentWeapon == null)
        {
            return;
        }

        RefreshWeaponRecoilOrigin();

        if (Input.GetMouseButtonDown(0))
        {
            currentWeapon.StartFire();
        }

        if (Input.GetMouseButtonUp(0))
        {
            currentWeapon.StopFire();
        }
    }

    private void OnDisable()
    {
        if (currentWeapon != null)
        {
            currentWeapon.StopFire();
        }

        UnsubscribeFromWeapon();
    }

    public void EquipWeapon(WeaponBase weapon)
    {
        if (currentWeapon == weapon)
        {
            SubscribeToWeapon(currentWeapon);
            if (currentWeapon != null)
            {
                currentWeapon.RefreshRuntimeStats();
            }

            return;
        }

        if (currentWeapon != null)
        {
            currentWeapon.StopFire();
        }

        UnsubscribeFromWeapon();
        currentWeapon = weapon;
        currentPickup = ResolveWeaponPickup(currentWeapon);

        if (currentPickup != null)
        {
            currentPickup.AttachTo(weaponHoldPoint);
        }

        SubscribeToWeapon(currentWeapon);
        if (currentWeapon != null)
        {
            currentWeapon.RefreshRuntimeStats();
        }

        CurrentWeaponChanged?.Invoke(currentWeapon);
    }

    public bool TryEquipNearestWeapon()
    {
        WeaponPickup nearestPickup = FindNearestPickup();
        if (nearestPickup == null)
        {
            return false;
        }

        if (currentWeapon != null)
        {
            DropCurrentWeapon();
        }

        EquipWeapon(nearestPickup.Weapon);
        return true;
    }

    public bool DropCurrentWeapon()
    {
        if (currentWeapon == null)
        {
            return false;
        }

        currentWeapon.StopFire();
        UnsubscribeFromWeapon();

        WeaponPickup pickup = currentPickup != null ? currentPickup : ResolveWeaponPickup(currentWeapon);
        pickup.DropFrom(weaponHoldPoint != null ? weaponHoldPoint : transform);

        currentWeapon = null;
        currentPickup = null;
        CurrentWeaponChanged?.Invoke(null);
        return true;
    }

    private WeaponPickup FindNearestPickup()
    {
        Collider[] candidates = Physics.OverlapSphere(
            transform.position,
            pickupRadius,
            pickupLayers,
            QueryTriggerInteraction.Collide);

        WeaponPickup nearestPickup = null;
        float nearestDistanceSqr = float.MaxValue;

        for (int i = 0; i < candidates.Length; i++)
        {
            WeaponPickup pickup = candidates[i].GetComponentInParent<WeaponPickup>();
            if (pickup == null || !pickup.CanBePickedUpBy(transform))
            {
                continue;
            }

            float distanceSqr = (pickup.transform.position - transform.position).sqrMagnitude;
            if (distanceSqr >= nearestDistanceSqr)
            {
                continue;
            }

            nearestPickup = pickup;
            nearestDistanceSqr = distanceSqr;
        }

        return nearestPickup;
    }

    private static WeaponPickup ResolveWeaponPickup(WeaponBase weapon)
    {
        if (weapon == null)
        {
            return null;
        }

        WeaponPickup pickup = weapon.GetComponent<WeaponPickup>();
        if (pickup == null)
        {
            pickup = weapon.gameObject.AddComponent<WeaponPickup>();
        }

        return pickup;
    }

    private void SubscribeToWeapon(WeaponBase weapon)
    {
        if (!isActiveAndEnabled || weapon == null || subscribedWeapon == weapon)
        {
            return;
        }

        weapon.RecoilImpulseGenerated += HandleRecoilImpulseGenerated;
        subscribedWeapon = weapon;
        RefreshWeaponRecoilOrigin();
    }

    private void UnsubscribeFromWeapon()
    {
        if (subscribedWeapon == null)
        {
            return;
        }

        subscribedWeapon.RecoilImpulseGenerated -= HandleRecoilImpulseGenerated;
        subscribedWeapon = null;
    }

    private void HandleRecoilImpulseGenerated(Vector3 impulse)
    {
        if (playerController != null)
        {
            playerController.AddExternalImpulse(impulse);
        }
    }

    private void RefreshWeaponRecoilOrigin()
    {
        if (currentWeapon == null || playerController == null)
        {
            return;
        }

        currentWeapon.SetRecoilOriginPosition(playerController.CenterPosition);
    }
}
