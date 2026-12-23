using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController))]
public sealed class Power : MonoBehaviour
{
    internal static event Action<Power> Initializing;

    [Header("Experience")]
    [SerializeField, Min(1)] private int level = 1;
    [SerializeField, Min(0f)] private float currentExperience;

    [Header("Upgrade Options")]
    [SerializeField, Min(1)] private int optionCount = 3;
    [SerializeField] private List<PowerUpgradeDefinition> upgradeDefinitions = CreateDefaultUpgradeDefinitions();

    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerWeaponController weaponController;
    [SerializeField] private GameManager gameManager;

    private readonly Dictionary<string, int> upgradeRanks = new Dictionary<string, int>();
    private readonly List<PowerUpgradeOption> currentOptions = new List<PowerUpgradeOption>();
    private int pendingUpgradeSelections;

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
        if (gameManager == null)
            Initializing?.Invoke(this);

        ResolveReferences();
        SanitizeConfiguration();
    }

    internal void Init(GameManager game)
    {
        gameManager = game;
    }

    private void OnValidate()
    {
        SanitizeConfiguration();
    }

    private void OnDisable()
    {
        CompleteUpgradeSelectionIfNeeded();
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

    public PowerSaveData CaptureSaveData()
    {
        List<PowerUpgradeRankSave> ranks = new List<PowerUpgradeRankSave>();
        for (int i = 0; i < upgradeDefinitions.Count; i++)
        {
            PowerUpgradeDefinition definition = upgradeDefinitions[i];
            if (definition == null)
            {
                continue;
            }

            int rank = GetUpgradeRank(definition.Key);
            if (rank > 0)
            {
                ranks.Add(new PowerUpgradeRankSave(definition.Key, rank));
            }
        }

        return new PowerSaveData(level, currentExperience, ranks);
    }

    public void ResetRunProgress()
    {
        ResolveReferences();
        playerController.ResetRunStats();
        level = 1;
        currentExperience = 0f;
        pendingUpgradeSelections = 0;
        currentOptions.Clear();
        upgradeRanks.Clear();
        LevelChanged?.Invoke(level);
        ExperienceChanged?.Invoke(currentExperience, ExperienceToNextLevel);
    }

    public void RestoreSaveData(PowerSaveData data)
    {
        ResetRunProgress();
        level = Mathf.Max(1, data.Level);
        currentExperience = Mathf.Max(0f, data.CurrentExperience);

        IReadOnlyList<PowerUpgradeRankSave> savedRanks = data.UpgradeRanks;
        for (int i = 0; i < savedRanks.Count; i++)
        {
            PowerUpgradeRankSave savedRank = savedRanks[i];
            PowerUpgradeDefinition definition = FindUpgradeDefinition(savedRank.UpgradeId);
            if (definition == null)
            {
                Debug.LogWarning($"无法恢复强化 ID：{savedRank.UpgradeId}。", this);
                continue;
            }

            int rank = Mathf.Max(0, savedRank.Rank);
            for (int rankIndex = 0; rankIndex < rank; rankIndex++)
            {
                PowerUpgradeOption option = definition.CreateOption(rankIndex);
                if (option != null)
                {
                    ApplyUpgrade(option);
                }
            }

            upgradeRanks[definition.Key] = rank;
        }

        LevelChanged?.Invoke(level);
        ExperienceChanged?.Invoke(currentExperience, ExperienceToNextLevel);
    }
    // 选择一个升级选项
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
            CompleteUpgradeSelectionIfNeeded();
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
            CompleteUpgradeSelectionIfNeeded();
            return;
        }

        Shuffle(availableOptions);
        int count = Mathf.Min(optionCount, availableOptions.Count);
        for (int i = 0; i < count; i++)
        {
            currentOptions.Add(availableOptions[i]);
        }

        BeginUpgradeSelection();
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

    private PowerUpgradeDefinition FindUpgradeDefinition(string upgradeId)
    {
        for (int i = 0; i < upgradeDefinitions.Count; i++)
        {
            PowerUpgradeDefinition definition = upgradeDefinitions[i];
            if (definition != null && definition.Key == upgradeId)
            {
                return definition;
            }
        }

        return null;
    }

    private float GetExperienceRequiredForLevel(int sourceLevel)
    {
        return 20f * Mathf.Max(1, sourceLevel);
    }

    private void BeginUpgradeSelection()
    {
        ResolveReferences();
        if (gameManager != null)
        {
            gameManager.BeginUpgradeSelection();
            return;
        }

        Time.timeScale = 0f;
    }

    private void CompleteUpgradeSelectionIfNeeded()
    {
        ResolveReferences();
        if (gameManager != null)
        {
            gameManager.CompleteUpgradeSelection();
            return;
        }

        Time.timeScale = 1f;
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

        if (gameManager == null)
        {
            gameManager = FindAnyObjectByType<GameManager>();
        }
    }

    private void SanitizeConfiguration()
    {
        level = Mathf.Max(1, level);
        currentExperience = Mathf.Max(0f, currentExperience);
        optionCount = Mathf.Max(1, optionCount);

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
                    new PowerUpgradeLevel("生命强化", "最大生命值 +20，并回复20生命", 20f)
                }),
            new PowerUpgradeDefinition(
                "damage",
                PowerUpgradeEffectType.OutgoingDamageMultiplier,
                new List<PowerUpgradeLevel>
                {
                    new PowerUpgradeLevel("伤害强化", "最终伤害 +10%", 0.10f)
                }),
            new PowerUpgradeDefinition(
                "fire_rate",
                PowerUpgradeEffectType.WeaponFireRateMultiplier,
                new List<PowerUpgradeLevel>
                {
                    new PowerUpgradeLevel("攻速强化", "武器攻速 +10%", 0.10f)
                }),
            new PowerUpgradeDefinition(
                "move_speed",
                PowerUpgradeEffectType.MoveSpeedMultiplier,
                new List<PowerUpgradeLevel>
                {
                    new PowerUpgradeLevel("移速强化", "移动速度 +8%", 0.08f)
                })
        };
    }
}
