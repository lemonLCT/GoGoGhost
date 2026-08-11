using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PausePanel : BasePanel
{
    [Header("按钮引用")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button saveAndReturnButton;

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
    }
    private void OnContinueButtonClicked()
    {
        // 处理继续按钮点击事件
        GameRoot.Instance.Game.Resume();
    }
    // 处理设置按钮点击事件
    private void OnSettingsButtonClicked()
    {
        GameRoot.Instance.UI.OpenPanel(UIConst.SettingsPanel);
    }

    private void OnSaveAndReturnButtonClicked()
    {
        GameRoot.Instance.UI.ClosePanel(UIConst.PausePanel);
        GameRoot.Instance.Game.EnterMainMenu();
        SceneManager.LoadScene("MainMenuScene");
    }
}
