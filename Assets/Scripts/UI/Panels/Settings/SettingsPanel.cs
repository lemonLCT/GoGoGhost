using UnityEngine;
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

        GameRoot.Instance.UI.ClosePanel(UIConst.SettingsPanel);
    }

    private void HandleCancelButtonClicked()
    {
        GameRoot.Instance.UI.ClosePanel(UIConst.SettingsPanel);
    }
}
