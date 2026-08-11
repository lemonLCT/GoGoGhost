using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SettingsPanel : BasePanel
{
    [Header("设置控件")]
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider mouseSensitivitySlider;
    [SerializeField] private Toggle invertYToggle;

    [Header("操作按钮")]
    [SerializeField] private Button applyButton;
    [SerializeField] private Button cancelButton;

    private SettingsManager settingsManager;

    public event Action Closed;

    private void OnEnable()
    {
        applyButton.onClick.AddListener(HandleApplyButtonClicked);
        cancelButton.onClick.AddListener(HandleCancelButtonClicked);
    }

    private void OnDisable()
    {
        applyButton.onClick.RemoveListener(HandleApplyButtonClicked);
        cancelButton.onClick.RemoveListener(HandleCancelButtonClicked);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseSettingsPanel();
        }
    }

    public override void OpenPanel(string panelName)
    {
        base.OpenPanel(panelName);
        // 每次打开窗口，寻找全局的settingsManager，并将当前设置值赋给UI控件
        settingsManager = GameRoot.Instance.Settings;
        musicVolumeSlider.value = settingsManager.MusicVolume;
        mouseSensitivitySlider.value = settingsManager.MouseSensitivity;
        invertYToggle.isOn = settingsManager.InvertY;
    }

    private void HandleApplyButtonClicked()
    {
        settingsManager.Apply(
            musicVolumeSlider.value,
            mouseSensitivitySlider.value,
            invertYToggle.isOn);

        CloseSettingsPanel();
    }

    private void HandleCancelButtonClicked()
    {
        CloseSettingsPanel();
    }

    private void CloseSettingsPanel()
    {
        GameRoot.Instance.UI.ClosePanel(UIConst.SettingsPanel);
        Closed?.Invoke();
    }
}
