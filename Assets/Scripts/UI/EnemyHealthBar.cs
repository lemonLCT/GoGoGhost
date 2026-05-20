using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class EnemyHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyBase enemy;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image fillImage;
    [SerializeField] private Image backgroundImage;

    [Header("Appearance")]
    [SerializeField, Min(1f)] private float barWidth = 110f;
    [SerializeField, Min(1f)] private float barHeight = 10f;
    [SerializeField] private Color fillColor = new Color(0.9f, 0.05f, 0.04f, 1f);
    [SerializeField] private Color backgroundColor = new Color(0.12f, 0.12f, 0.12f, 1f);

    [Header("Billboard")]
    [SerializeField] private bool billboardToMainCamera = true;

    private IDamageable damageable;
    private Camera mainCamera;

    private void Awake()
    {
        ResolveReferences();
        ConfigureSlider();
        ConfigureAppearance();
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

        if (fillImage == null && healthSlider != null && healthSlider.fillRect != null)
        {
            fillImage = healthSlider.fillRect.GetComponent<Image>();
        }

        if (backgroundImage == null && healthSlider != null)
        {
            backgroundImage = FindBackgroundImage();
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
        healthSlider.direction = Slider.Direction.LeftToRight;
        healthSlider.interactable = false;
        healthSlider.transition = Selectable.Transition.None;
    }

    private void ConfigureAppearance()
    {
        if (healthSlider == null)
        {
            return;
        }

        RectTransform sliderRect = healthSlider.transform as RectTransform;
        if (sliderRect != null)
        {
            sliderRect.sizeDelta = new Vector2(barWidth, barHeight);
        }

        ConfigureFullStretch(backgroundImage != null ? backgroundImage.rectTransform : null);

        if (healthSlider.fillRect != null)
        {
            ConfigureFullStretch(healthSlider.fillRect.parent as RectTransform);
            ConfigureFullStretch(healthSlider.fillRect);
        }

        ConfigureImage(backgroundImage, backgroundColor);
        ConfigureImage(fillImage, fillColor);
        HideHandle();
    }

    private void ConfigureImage(Image image, Color color)
    {
        if (image == null)
        {
            return;
        }

        image.sprite = null;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.color = color;
        image.raycastTarget = false;
    }

    private void ConfigureFullStretch(RectTransform rectTransform)
    {
        if (rectTransform == null)
        {
            return;
        }

        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = Vector2.zero;
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
    }

    private void HideHandle()
    {
        if (healthSlider.handleRect == null)
        {
            return;
        }

        healthSlider.handleRect.gameObject.SetActive(false);
        healthSlider.handleRect = null;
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

    private Image FindBackgroundImage()
    {
        Transform backgroundTransform = healthSlider.transform.Find("Background");
        if (backgroundTransform != null && backgroundTransform.TryGetComponent(out Image image))
        {
            return image;
        }

        Image[] images = healthSlider.GetComponentsInChildren<Image>(true);
        foreach (Image childImage in images)
        {
            RectTransform imageRectTransform = childImage.rectTransform;
            if (healthSlider.fillRect != null && imageRectTransform == healthSlider.fillRect)
            {
                continue;
            }

            if (healthSlider.handleRect != null && imageRectTransform == healthSlider.handleRect)
            {
                continue;
            }

            return childImage;
        }

        return null;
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
