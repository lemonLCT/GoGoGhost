using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class EnemyHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyBase enemy;
    [SerializeField] private Slider healthSlider;

    [Header("Billboard")]
    [SerializeField] private bool billboardToMainCamera = true;

    private IDamageable damageable;
    private Camera mainCamera;

    private void Awake()
    {
        ResolveReferences();
        ConfigureSlider();
        RefreshHealthBar();
    }

    private void OnEnable()
    {
        ResolveReferences();
        RefreshHealthBar();
    }

    private void Update()
    {
        RefreshHealthBar();
    }

    private void LateUpdate()
    {
        if (!billboardToMainCamera)
        {
            return;
        }

        Camera targetCamera = GetMainCamera();
        if (targetCamera == null)
        {
            return;
        }

        transform.rotation = targetCamera.transform.rotation;
    }

    private void ResolveReferences()
    {
        if (healthSlider == null)
        {
            healthSlider = GetComponent<Slider>();
        }

        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>();
        }

        if (healthSlider == null)
        {
            healthSlider = GetComponentInParent<Slider>();
        }

        if (enemy == null)
        {
            enemy = GetComponentInParent<EnemyBase>();
        }

        if (enemy == null)
        {
            enemy = GetComponentInChildren<EnemyBase>();
        }

        damageable = enemy != null ? enemy : FindDamageableInHierarchy();
    }

    private void RefreshHealthBar()
    {
        if (healthSlider == null || damageable == null)
        {
            return;
        }

        float healthPercent = damageable.MaxHealth > 0f
            ? damageable.CurrentHealth / damageable.MaxHealth
            : 0f;

        healthSlider.SetValueWithoutNotify(Mathf.Clamp01(healthPercent));
    }

    private void ConfigureSlider()
    {
        if (healthSlider == null)
        {
            return;
        }

        healthSlider.minValue = 0f;
        healthSlider.maxValue = 1f;
        healthSlider.wholeNumbers = false;
    }

    private Camera GetMainCamera()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        return mainCamera;
    }

    private IDamageable FindDamageableInHierarchy()
    {
        IDamageable foundDamageable = FindDamageable(GetComponentsInParent<MonoBehaviour>());
        if (foundDamageable != null)
        {
            return foundDamageable;
        }

        return FindDamageable(GetComponentsInChildren<MonoBehaviour>());
    }

    private static IDamageable FindDamageable(MonoBehaviour[] behaviours)
    {
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour is IDamageable damageable)
            {
                return damageable;
            }
        }

        return null;
    }
}
