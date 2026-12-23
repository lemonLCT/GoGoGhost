using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PowerUpgradePanel : BasePanel
{
    [Serializable]
    public sealed class OptionBinding
    {
        public GameObject root;
        public Button button;
        public TMP_Text titleText;
        public TMP_Text descriptionText;
    }

    [SerializeField] private Power power;
    [SerializeField] private bool findPowerOnAwake = true;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private OptionBinding[] optionBindings = new OptionBinding[3];

    private bool isSubscribed;

    private void Awake()
    {
        ResolvePower();
        ResolveBindings();
        Hide();
    }

    private void OnEnable()
    {
        ResolvePower();
        ResolveBindings();
        Subscribe();

        if (power != null && power.IsChoosingUpgrade)
        {
            Show(power.CurrentOptions);
        }
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    public override void ClosePanel(string panelName)
    {
        Hide();
        gameObject.SetActive(false);
    }

    private void Show(IReadOnlyList<PowerUpgradeOption> options)
    {
        SetPanelRootVisible(true);

        for (int i = 0; i < optionBindings.Length; i++)
        {
            OptionBinding binding = optionBindings[i];
            bool hasOption = options != null && i < options.Count;
            SetBindingVisible(binding, hasOption);

            if (!hasOption || binding == null)
            {
                continue;
            }

            PowerUpgradeOption option = options[i];
            if (binding.titleText != null)
            {
                binding.titleText.SetText(option.DisplayName);
            }

            if (binding.descriptionText != null)
            {
                binding.descriptionText.SetText(GetDescription(option));
            }

            if (binding.button != null)
            {
                int capturedIndex = i;
                binding.button.onClick.RemoveAllListeners();
                binding.button.onClick.AddListener(() => Select(capturedIndex));
                binding.button.interactable = true;
            }
        }
    }

    private void Select(int optionIndex)
    {
        if (power == null || !power.SelectUpgrade(optionIndex))
        {
            return;
        }

        if (!power.IsChoosingUpgrade)
        {
            Hide();
        }
    }

    private void Hide()
    {
        for (int i = 0; i < optionBindings.Length; i++)
        {
            SetBindingVisible(optionBindings[i], false);
        }

        SetPanelRootVisible(false);
    }

    private void ResolvePower()
    {
        if (power != null || !findPowerOnAwake)
        {
            return;
        }

#if UNITY_2023_1_OR_NEWER
        power = FindAnyObjectByType<Power>();
#else
        power = FindObjectOfType<Power>();
#endif
    }

    private void ResolveBindings()
    {
        Transform[] descendants = GetComponentsInChildren<Transform>(true);

        if (panelRoot == null)
        {
            Transform panelTransform = FindChild(descendants, "PowerUpgradeRoot");
            if (panelTransform != null)
            {
                panelRoot = panelTransform.gameObject;
            }
        }

        if (optionBindings == null || optionBindings.Length != 3)
        {
            optionBindings = new OptionBinding[3];
        }

        for (int i = 0; i < optionBindings.Length; i++)
        {
            if (optionBindings[i] == null)
            {
                optionBindings[i] = new OptionBinding();
            }

            OptionBinding binding = optionBindings[i];
            int optionNumber = i + 1;
            if (binding.root == null)
            {
                Transform optionTransform = FindChild(descendants, $"PowerOption{optionNumber}");
                if (optionTransform != null)
                {
                    binding.root = optionTransform.gameObject;
                }
            }

            if (binding.button == null && binding.root != null)
            {
                binding.button = binding.root.GetComponent<Button>();
            }

            if (binding.titleText == null)
            {
                Transform titleTransform = FindChild(descendants, $"PowerOptionTitle{optionNumber}");
                if (titleTransform != null)
                {
                    binding.titleText = titleTransform.GetComponent<TMP_Text>();
                }
            }

            if (binding.descriptionText == null)
            {
                Transform descriptionTransform = FindChild(descendants, $"PowerOptionDescription{optionNumber}");
                if (descriptionTransform != null)
                {
                    binding.descriptionText = descriptionTransform.GetComponent<TMP_Text>();
                }
            }
        }
    }

    private static Transform FindChild(Transform[] descendants, string childName)
    {
        for (int i = 0; i < descendants.Length; i++)
        {
            if (descendants[i].name == childName)
            {
                return descendants[i];
            }
        }

        return null;
    }

    private void Subscribe()
    {
        if (power == null || isSubscribed)
        {
            return;
        }

        power.UpgradeOptionsOffered += Show;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (power == null || !isSubscribed)
        {
            return;
        }

        power.UpgradeOptionsOffered -= Show;
        isSubscribed = false;
    }

    private void SetPanelRootVisible(bool visible)
    {
        if (panelRoot == null || panelRoot == gameObject)
        {
            return;
        }

        panelRoot.SetActive(visible);
    }

    private static void SetBindingVisible(OptionBinding binding, bool visible)
    {
        if (binding == null)
        {
            return;
        }

        GameObject root = binding.root != null
            ? binding.root
            : binding.button != null
                ? binding.button.gameObject
                : null;

        if (root != null)
        {
            root.SetActive(visible);
        }
    }

    private static string GetDescription(PowerUpgradeOption option)
    {
        if (!string.IsNullOrEmpty(option.Description))
        {
            return option.Description;
        }

        switch (option.EffectType)
        {
            case PowerUpgradeEffectType.MaxHealth:
                return $"最大生命值 +{option.Value:0}";
            case PowerUpgradeEffectType.OutgoingDamageMultiplier:
                return $"伤害倍率 +{option.Value * 100f:0}%";
            case PowerUpgradeEffectType.Armor:
                return $"护甲 +{option.Value:0}";
            case PowerUpgradeEffectType.MagicResist:
                return $"魔抗 +{option.Value:0}";
            case PowerUpgradeEffectType.WeaponFireRateMultiplier:
                return $"武器攻速 +{option.Value * 100f:0}%";
            case PowerUpgradeEffectType.MoveSpeedMultiplier:
                return $"移动速度 +{option.Value * 100f:0}%";
            case PowerUpgradeEffectType.ActiveSkill:
                return "获得主动技能";
            default:
                return string.Empty;
        }
    }
}
