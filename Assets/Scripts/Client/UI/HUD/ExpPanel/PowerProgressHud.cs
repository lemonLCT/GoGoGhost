using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PowerProgressHud : BasePanel
{
    [Header("局内升级引用")]
    [SerializeField] private Power power;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Slider experienceSlider;

    private void Awake()
    {
        ResolveBindings();
        ConfigureSlider();
    }

    private void OnEnable()
    {
        ResolveBindings();
        Subscribe();
        Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void HandleExperienceChanged(float currentExperience, float experienceToNextLevel)
    {
        RefreshExperience(currentExperience, experienceToNextLevel);
    }

    private void HandleLevelChanged(int currentLevel)
    {
        RefreshLevel(currentLevel);
    }

    private void Refresh()
    {
        if (power == null)
        {
            return;
        }

        RefreshLevel(power.Level);
        RefreshExperience(power.CurrentExperience, power.ExperienceToNextLevel);
    }

    private void RefreshLevel(int currentLevel)
    {
        if (levelText != null)
        {
            levelText.SetText("Lv.{0}", currentLevel);
        }
    }

    private void RefreshExperience(float currentExperience, float experienceToNextLevel)
    {
        if (experienceSlider == null)
        {
            return;
        }

        float normalizedExperience = experienceToNextLevel > 0f
            ? Mathf.Clamp01(currentExperience / experienceToNextLevel)
            : 0f;
        experienceSlider.SetValueWithoutNotify(normalizedExperience);
    }

    private void ConfigureSlider()
    {
        if (experienceSlider == null)
        {
            return;
        }

        experienceSlider.minValue = 0f;
        experienceSlider.maxValue = 1f;
        experienceSlider.wholeNumbers = false;
    }

    private void ResolveBindings()
    {
        if (power == null)
        {
            power = FindAnyObjectByType<Power>();
        }

        if (levelText == null)
        {
            Transform levelTransform = transform.Find("PowerLevelText");
            if (levelTransform != null)
            {
                levelText = levelTransform.GetComponent<TMP_Text>();
            }
        }

        if (experienceSlider == null)
        {
            Transform sliderTransform = transform.Find("PowerExperienceSlider");
            if (sliderTransform != null)
            {
                experienceSlider = sliderTransform.GetComponent<Slider>();
            }
        }
    }

    private void Subscribe()
    {
        if (power == null)
        {
            return;
        }

        power.ExperienceChanged -= HandleExperienceChanged;
        power.ExperienceChanged += HandleExperienceChanged;
        power.LevelChanged -= HandleLevelChanged;
        power.LevelChanged += HandleLevelChanged;
    }

    private void Unsubscribe()
    
    {
        if (power == null)
        {
            return;
        }

        power.ExperienceChanged -= HandleExperienceChanged;
        power.LevelChanged -= HandleLevelChanged;
    }
}
