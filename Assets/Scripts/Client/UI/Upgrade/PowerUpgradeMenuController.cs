using UnityEngine;

[DisallowMultipleComponent]
public sealed class PowerUpgradeMenuController : MonoBehaviour
{
    private GameManager gameManager;
    private UIManager uiManager;
    private bool isUpgradePanelOpen;

    private void Awake()
    {
        gameManager = GameRoot.Instance.Game;
        uiManager = GameRoot.Instance.UI;
    }

    private void OnEnable()
    {
        gameManager.OnGameStateChanged += HandleGameStateChanged;
        HandleGameStateChanged(gameManager.CurrentState);
    }

    private void OnDisable()
    {
        gameManager.OnGameStateChanged -= HandleGameStateChanged;
    }

    private void HandleGameStateChanged(GameState newState)
    {
        if (newState == GameState.ChoosingUpgrade)
        {
            BasePanel upgradePanel = uiManager.OpenPanel(UIConst.PowerUpgradePanel);
            isUpgradePanelOpen = upgradePanel != null;
            return;
        }

        if (!isUpgradePanelOpen)
        {
            return;
        }

        uiManager.ClosePanel(UIConst.PowerUpgradePanel);
        isUpgradePanelOpen = false;
    }
}
