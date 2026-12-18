using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class  GameResultPanel: BasePanel
{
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
        SceneManager.LoadScene(Bootstrap.GameplayScene);
    }

    private void OnMainMenuButtonClicked()
    {
        CloseCurrentPanel();

        GameRoot.Instance.Game.EnterMainMenu();

        SceneManager.LoadScene(Bootstrap.MenuScene);
    }

    private void CloseCurrentPanel()
    {
        GameRoot.Instance.UI.ClosePanel(PanelName);
    }
}
