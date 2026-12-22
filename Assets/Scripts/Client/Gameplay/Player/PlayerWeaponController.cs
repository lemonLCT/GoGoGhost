using UnityEngine;
#if UNITY_EDITOR
using Input = GoGoGhostInput;
#endif

[DisallowMultipleComponent]
[RequireComponent(typeof(WeaponCardInventory))]
public class PlayerWeaponController : MonoBehaviour
{
    [SerializeField] private WeaponBase currentWeapon;
    [SerializeField] private bool findWeaponInChildrenOnAwake = true;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private WeaponCardInventory weaponCardInventory;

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

        if (weaponCardInventory == null)
        {
            weaponCardInventory = GetComponent<WeaponCardInventory>();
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

    public WeaponSaveData CaptureSaveData()
    {
        string weaponId = currentWeapon != null && currentWeapon.WeaponInfo != null
            ? currentWeapon.WeaponInfo.ItemID
            : string.Empty;
        int currentAmmo = currentWeapon != null ? currentWeapon.CurrentAmmoCount : 0;
        WeaponCardSlots slots = currentWeapon != null
            ? currentWeapon.GetComponent<WeaponCardSlots>()
            : null;
        System.Collections.Generic.List<WeaponCardSlotSave> equippedCards = slots != null
            ? slots.CaptureSaveData()
            : new System.Collections.Generic.List<WeaponCardSlotSave>();
        System.Collections.Generic.List<string> storedCardIds = weaponCardInventory.CaptureSaveData();

        return new WeaponSaveData(
            weaponId,
            currentAmmo,
            equippedCards,
            storedCardIds);
    }

    public void RestoreSaveData(WeaponSaveData saveData, DataManager dataManager)
    {
        weaponCardInventory.RestoreSaveData(saveData.StoredCardIds, dataManager.WeaponCards);

        if (string.IsNullOrEmpty(saveData.WeaponId))
        {
            RemoveCurrentWeaponForRestore();
            CurrentWeaponChanged?.Invoke(null);
            return;
        }

        if (!dataManager.TryGetItem(saveData.WeaponId, out ItemsBase item)
            || !(item is WeaponInfo weaponInfo)
            || weaponInfo.RuntimePrefab == null)
        {
            Debug.LogWarning($"找不到可恢复的武器 ID：{saveData.WeaponId}，保留当前武器。", this);
            return;
        }

        GameObject weaponObject = Instantiate(weaponInfo.RuntimePrefab);
        WeaponBase restoredWeapon = weaponObject.GetComponentInChildren<WeaponBase>(true);
        if (restoredWeapon == null)
        {
            DestroyWeaponObject(weaponObject);
            Debug.LogWarning($"武器 {saveData.WeaponId} 的运行时 Prefab 缺少 WeaponBase。", weaponInfo);
            return;
        }

        RemoveCurrentWeaponForRestore();
        EquipWeapon(restoredWeapon);

        WeaponCardSlots slots = restoredWeapon.GetComponent<WeaponCardSlots>();
        if (slots != null)
        {
            slots.RestoreSaveData(saveData.EquippedCards, dataManager.WeaponCards);
        }

        restoredWeapon.RefreshRuntimeStats();
        restoredWeapon.RestoreAmmo(saveData.CurrentAmmo);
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

    private void RemoveCurrentWeaponForRestore()
    {
        if (currentWeapon == null)
        {
            return;
        }

        currentWeapon.StopFire();
        UnsubscribeFromWeapon();
        GameObject weaponObject = currentPickup != null
            ? currentPickup.gameObject
            : currentWeapon.gameObject;
        currentWeapon = null;
        currentPickup = null;
        DestroyWeaponObject(weaponObject);
    }

    private static void DestroyWeaponObject(GameObject weaponObject)
    {
        if (Application.isPlaying)
        {
            Destroy(weaponObject);
        }
        else
        {
            DestroyImmediate(weaponObject);
        }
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
