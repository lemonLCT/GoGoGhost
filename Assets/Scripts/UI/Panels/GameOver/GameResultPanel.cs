using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class  GameResultPanel: BasePanel
{
    private const string GameplaySceneName = "Scene_Demo";
    private const string MainMenuSceneName = "MainMenuScene";

    [Header("按钮引用")]
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;

    private void OnEnable()
    {
        restartButton.onClick.AddListener(
            OnRestartButtonClicked);

        mainMenuButton.onClick.AddListener(
            OnMainMenuButtonClicked);
    }

    private void OnDisable()
    {
        restartButton.onClick.RemoveListener(
            OnRestartButtonClicked);

        mainMenuButton.onClick.RemoveListener(
            OnMainMenuButtonClicked);
    }

    private void OnRestartButtonClicked()
    {
        CloseCurrentPanel();

        GameRoot.Instance.Game.BeginLoading();
        // 重新加载场景
        SceneManager.LoadScene(GameplaySceneName);
        // 背包重新加载
        
    }

    private void OnMainMenuButtonClicked()
    {
        CloseCurrentPanel();

        GameRoot.Instance.Game.EnterMainMenu();

        SceneManager.LoadScene(MainMenuSceneName);
    }

    private void CloseCurrentPanel()
    {
        GameRoot.Instance.UI.ClosePanel(PanelName);
    }
}