using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class  GameResultPanel: BasePanel
{
    private const string GameplaySceneName = "TestScene";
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

        SceneManager.LoadScene(GameplaySceneName);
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