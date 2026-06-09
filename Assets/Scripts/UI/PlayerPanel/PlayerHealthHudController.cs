using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PlayerHealthHudController : MonoBehaviour
{
    [Header("玩家")]
    [SerializeField] private PlayerController player;
    [SerializeField] private bool findPlayerOnAwake = true;

    [Header("血条显示")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private bool smoothHealthChange = true;
    [SerializeField, Min(0.01f)] private float healthChangeDuration = 0.18f;

    private float displayedHealth;
    private float targetHealth;
    private float targetMaxHealth;
    private int lastTextCurrentHealth = int.MinValue;
    private int lastTextMaxHealth = int.MinValue;

    private void Awake()
    {
        ResolveReferences();
        ConfigureSlider();
        RefreshHealth(true);
    }

    private void OnEnable()
    {
        ResolveReferences();
        RefreshHealth(true);
    }

    private void LateUpdate()
    {
        RefreshHealth(false);
    }

    public void RefreshNow()
    {
        RefreshHealth(true);
    }

    private void ResolveReferences()
    {
        if (player == null && findPlayerOnAwake)
        {
            player = FindAnyObjectByType<PlayerController>();
        }

        if (healthSlider == null)
        {
            healthSlider = FindChild<Slider>("HealthSlider");
        }

        if (healthText == null)
        {
            healthText = FindChild<TMP_Text>("HealthText");
        }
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

    private void RefreshHealth(bool immediate)
    {
        targetHealth = player != null ? player.CurrentHealth : 0f;
        targetMaxHealth = player != null ? player.MaxHealth : 0f;

        if (immediate || !smoothHealthChange)
        {
            displayedHealth = targetHealth;
        }
        else
        {
            float changeSpeed = targetMaxHealth / healthChangeDuration;
            displayedHealth = Mathf.MoveTowards(displayedHealth, targetHealth, changeSpeed * Time.deltaTime);
        }

        RefreshSlider();
        RefreshText();
    }

    private void RefreshSlider()
    {
        if (healthSlider == null)
        {
            return;
        }

        float healthPercent = targetMaxHealth > 0f ? displayedHealth / targetMaxHealth : 0f;
        healthSlider.SetValueWithoutNotify(Mathf.Clamp01(healthPercent));
    }

    private void RefreshText()
    {
        if (healthText == null)
        {
            return;
        }

        int currentHealth = Mathf.CeilToInt(displayedHealth);
        int maxHealth = Mathf.CeilToInt(targetMaxHealth);
        if (lastTextCurrentHealth == currentHealth && lastTextMaxHealth == maxHealth)
        {
            return;
        }

        lastTextCurrentHealth = currentHealth;
        lastTextMaxHealth = maxHealth;
        healthText.text = currentHealth + "/" + maxHealth;
    }

    private T FindChild<T>(string childName) where T : Component
    {
        T[] components = GetComponentsInChildren<T>(true);
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i].name == childName)
            {
                return components[i];
            }
        }

        return null;
    }
}
