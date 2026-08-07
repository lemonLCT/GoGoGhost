using UnityEngine;

// 监听游戏状态，统一管理玩家移动、武器、相机与鼠标输入
public class GameplayInputController: MonoBehaviour
{
    [Header("玩家输入引用")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerWeaponController playerWeaponController;
    [SerializeField] private PlayerCameraFollow playerCameraFollow;

    private GameManager gameManager;

    private void Awake()
    {
        gameManager = GameRoot.Instance.Game;
    }

    private void OnEnable()
    {
        gameManager.OnGameStateChanged += HandleGameStateChanged;
    }

    private void OnDisable()
    {
        gameManager.OnGameStateChanged -= HandleGameStateChanged;
    }

    private void HandleGameStateChanged(GameState newState)
    {
        if (newState == GameState.Playing)
        {
            SetGameplayInputEnabled(true);
        }
        else if (newState == GameState.Paused || newState == GameState.Inventory ||
                 newState == GameState.GameOver)
        {
            SetGameplayInputEnabled(false);
        }
    }

    private void SetGameplayInputEnabled(bool isEnabled)
    {
        playerController.enabled = isEnabled;
        playerWeaponController.enabled = isEnabled;
        playerCameraFollow.enabled = isEnabled;

        Cursor.lockState =
            isEnabled
                ? CursorLockMode.Locked
                : CursorLockMode.None;

        Cursor.visible = !isEnabled;
    }
}
