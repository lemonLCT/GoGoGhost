using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController))]
public sealed class Power : MonoBehaviour
{
    [Header("Experience")]
    [SerializeField, Min(1)] private int level = 1;
    [SerializeField, Min(0f)] private float currentExperience;
    [SerializeField, Min(1f)] private float firstLevelExperience = 20f;
    [SerializeField, Min(1f)] private float levelExperienceGrowth = 1.25f;
    [SerializeField] private List<float> experienceRequiredByLevel = new List<float> { 20f, 35f, 55f, 80f };

    [Header("Upgrade Options")]
    [SerializeField, Min(1)] private int optionCount = 3;
    [SerializeField] private List<PowerUpgradeDefinition> upgradeDefinitions = CreateDefaultUpgradeDefinitions();

    [Header("Pause")]
    [SerializeField] private bool pauseWhenChoosingUpgrade = true;

    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerWeaponController weaponController;

    private readonly Dictionary<string, int> upgradeRanks = new Dictionary<string, int>();
    private readonly List<PowerUpgradeOption> currentOptions = new List<PowerUpgradeOption>();
    private int pendingUpgradeSelections;
    private bool hasPausedGame;
    private float savedTimeScale = 1f;

    public event Action<float, float> ExperienceChanged;
    public event Action<int> LevelChanged;
    public event Action<IReadOnlyList<PowerUpgradeOption>> UpgradeOptionsOffered;
    public event Action<PowerUpgradeOption> UpgradeSelected;
    public event Action<PowerUpgradeOption> ActiveSkillUpgradeSelected;

    public int Level => level;
    public float CurrentExperience => currentExperience;
    public float ExperienceToNextLevel => GetExperienceRequiredForLevel(level);
    public IReadOnlyList<PowerUpgradeOption> CurrentOptions => currentOptions;
    public bool IsChoosingUpgrade => currentOptions.Count > 0;

    private void Awake()
    {
        ResolveReferences();
        SanitizeConfiguration();
    }

    private void OnValidate()
    {
        SanitizeConfiguration();
    }

    private void OnDisable()
    {
        ResumeGameTimeIfNeeded();
    }

    public void AddExperience(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        currentExperience += amount;
        ProcessExperienceGain();
        ExperienceChanged?.Invoke(currentExperience, ExperienceToNextLevel);
    }

    public int GetUpgradeRank(string upgradeKey)
    {
        if (string.IsNullOrEmpty(upgradeKey))
        {
            return 0;
        }

        return upgradeRanks.TryGetValue(upgradeKey, out int rank) ? rank : 0;
    }

    public bool SelectUpgrade(int optionIndex)
    {
        if (optionIndex < 0 || optionIndex >= currentOptions.Count)
        {
            return false;
        }

        PowerUpgradeOption selectedOption = currentOptions[optionIndex];
        ApplyUpgrade(selectedOption);
        upgradeRanks[selectedOption.Key] = selectedOption.RankIndex + 1;
        currentOptions.Clear();
        pendingUpgradeSelections = Mathf.Max(0, pendingUpgradeSelections - 1);
        UpgradeSelected?.Invoke(selectedOption);

        if (pendingUpgradeSelections > 0)
        {
            OfferUpgradeOptions();
        }
        else
        {
            ResumeGameTimeIfNeeded();
        }

        return true;
    }

    [ContextMenu("Power/Add Experience To Next Level")]
    private void AddExperienceToNextLevel()
    {
        AddExperience(ExperienceToNextLevel);
    }

    private void ProcessExperienceGain()
    {
        float requiredExperience = GetExperienceRequiredForLevel(level);
        while (currentExperience >= requiredExperience && requiredExperience > 0f)
        {
            currentExperience -= requiredExperience;
            level++;
            pendingUpgradeSelections++;
            LevelChanged?.Invoke(level);
            requiredExperience = GetExperienceRequiredForLevel(level);
        }

        if (pendingUpgradeSelections > 0 && !IsChoosingUpgrade)
        {
            OfferUpgradeOptions();
        }
    }

    private void OfferUpgradeOptions()
    {
        currentOptions.Clear();

        List<PowerUpgradeOption> availableOptions = BuildAvailableOptions();
        if (availableOptions.Count == 0)
        {
            pendingUpgradeSelections = 0;
            ResumeGameTimeIfNeeded();
            return;
        }

        Shuffle(availableOptions);
        int count = Mathf.Min(optionCount, availableOptions.Count);
        for (int i = 0; i < count; i++)
        {
            currentOptions.Add(availableOptions[i]);
        }

        PauseGameTimeIfNeeded();
        UpgradeOptionsOffered?.Invoke(currentOptions);
    }

    private List<PowerUpgradeOption> BuildAvailableOptions()
    {
        List<PowerUpgradeOption> availableOptions = new List<PowerUpgradeOption>();
        if (upgradeDefinitions == null)
        {
            return availableOptions;
        }

        for (int i = 0; i < upgradeDefinitions.Count; i++)
        {
            PowerUpgradeDefinition definition = upgradeDefinitions[i];
            if (definition == null)
            {
                continue;
            }

            int currentRank = GetUpgradeRank(definition.Key);
            PowerUpgradeOption option = definition.CreateOption(currentRank);
            if (option != null)
            {
                availableOptions.Add(option);
            }
        }

        return availableOptions;
    }

    private void ApplyUpgrade(PowerUpgradeOption option)
    {
        ResolveReferences();

        switch (option.EffectType)
        {
            case PowerUpgradeEffectType.MaxHealth:
                playerController.AddMaxHealth(option.Value, true);
                break;
            case PowerUpgradeEffectType.OutgoingDamageMultiplier:
                playerController.AddOutgoingDamageMultiplier(option.Value);
                RefreshCurrentWeaponStats();
                break;
            case PowerUpgradeEffectType.Armor:
                playerController.AddArmor(option.Value);
                break;
            case PowerUpgradeEffectType.MagicResist:
                playerController.AddMagicResist(option.Value);
                break;
            case PowerUpgradeEffectType.WeaponFireRateMultiplier:
                playerController.AddWeaponFireRateMultiplier(option.Value);
                RefreshCurrentWeaponStats();
                break;
            case PowerUpgradeEffectType.MoveSpeedMultiplier:
                playerController.AddMoveSpeedMultiplier(option.Value);
                break;
            case PowerUpgradeEffectType.ActiveSkill:
                ActiveSkillUpgradeSelected?.Invoke(option);
                break;
        }
    }

    private void RefreshCurrentWeaponStats()
    {
        if (weaponController == null)
        {
            weaponController = GetComponent<PlayerWeaponController>();
        }

        if (weaponController != null && weaponController.CurrentWeapon != null)
        {
            weaponController.CurrentWeapon.RefreshRuntimeStats();
        }
    }

    private float GetExperienceRequiredForLevel(int sourceLevel)
    {
        int index = Mathf.Max(0, sourceLevel - 1);
        if (experienceRequiredByLevel != null && index < experienceRequiredByLevel.Count)
        {
            return Mathf.Max(1f, experienceRequiredByLevel[index]);
        }

        float baseExperience = experienceRequiredByLevel != null && experienceRequiredByLevel.Count > 0
            ? Mathf.Max(1f, experienceRequiredByLevel[experienceRequiredByLevel.Count - 1])
            : firstLevelExperience;

        int growthSteps = experienceRequiredByLevel != null && experienceRequiredByLevel.Count > 0
            ? index - experienceRequiredByLevel.Count + 1
            : index;

        return Mathf.Max(1f, baseExperience * Mathf.Pow(levelExperienceGrowth, Mathf.Max(0, growthSteps)));
    }

    private void PauseGameTimeIfNeeded()
    {
        if (!pauseWhenChoosingUpgrade || hasPausedGame)
        {
            return;
        }

        savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        hasPausedGame = true;
    }

    private void ResumeGameTimeIfNeeded()
    {
        if (!hasPausedGame)
        {
            return;
        }

        Time.timeScale = savedTimeScale;
        hasPausedGame = false;
    }

    private void ResolveReferences()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (weaponController == null)
        {
            weaponController = GetComponent<PlayerWeaponController>();
        }
    }

    private void SanitizeConfiguration()
    {
        level = Mathf.Max(1, level);
        currentExperience = Mathf.Max(0f, currentExperience);
        firstLevelExperience = Mathf.Max(1f, firstLevelExperience);
        levelExperienceGrowth = Mathf.Max(1f, levelExperienceGrowth);
        optionCount = Mathf.Max(1, optionCount);

        if (experienceRequiredByLevel == null)
        {
            experienceRequiredByLevel = new List<float>();
        }

        for (int i = 0; i < experienceRequiredByLevel.Count; i++)
        {
            experienceRequiredByLevel[i] = Mathf.Max(1f, experienceRequiredByLevel[i]);
        }

        if (upgradeDefinitions == null)
        {
            upgradeDefinitions = new List<PowerUpgradeDefinition>();
        }

        for (int i = 0; i < upgradeDefinitions.Count; i++)
        {
            if (upgradeDefinitions[i] != null)
            {
                upgradeDefinitions[i].Sanitize();
            }
        }
    }

    private static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[swapIndex];
            list[swapIndex] = temp;
        }
    }

    private static List<PowerUpgradeDefinition> CreateDefaultUpgradeDefinitions()
    {
        return new List<PowerUpgradeDefinition>
        {
            new PowerUpgradeDefinition(
                "max_health",
                PowerUpgradeEffectType.MaxHealth,
                new List<PowerUpgradeLevel>
                {
                    new PowerUpgradeLevel("血量I", "最大生命值 +20", 20f),
                    new PowerUpgradeLevel("血量II", "最大生命值 +30", 30f),
                    new PowerUpgradeLevel("血量III", "最大生命值 +50", 50f)
                }),
            new PowerUpgradeDefinition(
                "damage",
                PowerUpgradeEffectType.OutgoingDamageMultiplier,
                new List<PowerUpgradeLevel>
                {
                    new PowerUpgradeLevel("伤害I", "伤害倍率 +10%", 0.10f),
                    new PowerUpgradeLevel("伤害II", "伤害倍率 +15%", 0.15f),
                    new PowerUpgradeLevel("伤害III", "伤害倍率 +20%", 0.20f)
                }),
            new PowerUpgradeDefinition(
                "armor",
                PowerUpgradeEffectType.Armor,
                new List<PowerUpgradeLevel>
                {
                    new PowerUpgradeLevel("护甲I", "护甲 +10", 10f),
                    new PowerUpgradeLevel("护甲II", "护甲 +15", 15f),
                    new PowerUpgradeLevel("护甲III", "护甲 +20", 20f)
                }),
            new PowerUpgradeDefinition(
                "magic_resist",
                PowerUpgradeEffectType.MagicResist,
                new List<PowerUpgradeLevel>
                {
                    new PowerUpgradeLevel("魔抗I", "魔抗 +10", 10f),
                    new PowerUpgradeLevel("魔抗II", "魔抗 +15", 15f),
                    new PowerUpgradeLevel("魔抗III", "魔抗 +20", 20f)
                }),
            new PowerUpgradeDefinition(
                "fire_rate",
                PowerUpgradeEffectType.WeaponFireRateMultiplier,
                new List<PowerUpgradeLevel>
                {
                    new PowerUpgradeLevel("攻速I", "武器攻速 +10%", 0.10f),
                    new PowerUpgradeLevel("攻速II", "武器攻速 +15%", 0.15f),
                    new PowerUpgradeLevel("攻速III", "武器攻速 +20%", 0.20f)
                }),
            new PowerUpgradeDefinition(
                "move_speed",
                PowerUpgradeEffectType.MoveSpeedMultiplier,
                new List<PowerUpgradeLevel>
                {
                    new PowerUpgradeLevel("移速I", "移动速度 +8%", 0.08f),
                    new PowerUpgradeLevel("移速II", "移动速度 +10%", 0.10f),
                    new PowerUpgradeLevel("移速III", "移动速度 +12%", 0.12f)
                })
        };
    }
}
