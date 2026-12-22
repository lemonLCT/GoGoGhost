using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PausePanel : BasePanel
{
    [Header("按钮引用")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button saveAndReturnButton;

    private SettingsPanel settingsPanel;

    private void OnEnable()
    {
        continueButton.onClick.AddListener(OnContinueButtonClicked);
        settingsButton.onClick.AddListener(OnSettingsButtonClicked);
        saveAndReturnButton.onClick.AddListener(OnSaveAndReturnButtonClicked);
    }


    private void OnDisable()
    {
        continueButton.onClick.RemoveListener(OnContinueButtonClicked);
        settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
        saveAndReturnButton.onClick.RemoveListener(OnSaveAndReturnButtonClicked);

        if (settingsPanel != null)
        {
            settingsPanel.Closed -= HandleSettingsPanelClosed;
            settingsPanel = null;
        }
    }
    private void OnContinueButtonClicked()
    {
        // 处理继续按钮点击事件
        GameRoot.Instance.Game.Resume();
    }
    // 处理设置按钮点击事件
    private void OnSettingsButtonClicked()
    {
        SetInteractionEnabled(false);
        settingsPanel = (SettingsPanel)GameRoot.Instance.UI.OpenPanel(UIConst.SettingsPanel);
        settingsPanel.Closed += HandleSettingsPanelClosed;
    }

    private void HandleSettingsPanelClosed()
    {
        settingsPanel.Closed -= HandleSettingsPanelClosed;
        settingsPanel = null;
        SetInteractionEnabled(true);
    }

    private void SetInteractionEnabled(bool isEnabled)
    {
        continueButton.interactable = isEnabled;
        settingsButton.interactable = isEnabled;
        saveAndReturnButton.interactable = isEnabled;
    }

    private void OnSaveAndReturnButtonClicked()
    {
        GameRoot.Instance.UI.ClosePanel(UIConst.PausePanel);
        GameRoot.Instance.Game.EnterMainMenu();
        SceneManager.LoadScene(SceneNames.MainMenu);
    }
}
