using UnityEngine;

public class GameResultUIController : MonoBehaviour
{
    private GameManager gameManager;
    private UIManager uiManager;

    private void Awake()
    {
        gameManager = GameRoot.Instance.Game;
        uiManager = GameRoot.Instance.UI;
    }

    private void OnEnable()
    {
        gameManager.OnGameEnded += HandleGameEnded;
    }

    private void OnDisable()
    {
        gameManager.OnGameEnded -= HandleGameEnded;
    }

    private void HandleGameEnded(GameResult result)
    {
        string panelName = GetPanelName(result);
        uiManager.OpenPanel(panelName);
    }

    private string GetPanelName(GameResult result)
    {
        return result == GameResult.Victory
            ? UIConst.VictoryPanel
            : UIConst.DefeatPanel;
    }
}