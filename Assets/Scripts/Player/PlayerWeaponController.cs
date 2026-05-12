using UnityEngine;

[DisallowMultipleComponent]
public class PlayerWeaponController : MonoBehaviour
{
    [SerializeField] private WeaponBase currentWeapon;
    [SerializeField] private bool findWeaponInChildrenOnAwake = true;
    [SerializeField] private PlayerController playerController;

    public WeaponBase CurrentWeapon => currentWeapon;

    private WeaponBase subscribedWeapon;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (currentWeapon == null && findWeaponInChildrenOnAwake)
        {
            currentWeapon = GetComponentInChildren<WeaponBase>(true);
        }
    }

    private void OnEnable()
    {
        SubscribeToWeapon(currentWeapon);
    }

    private void Update()
    {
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
            return;
        }

        if (currentWeapon != null)
        {
            currentWeapon.StopFire();
        }

        UnsubscribeFromWeapon();
        currentWeapon = weapon;
        SubscribeToWeapon(currentWeapon);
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
