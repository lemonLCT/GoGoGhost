using UnityEngine;
using UnityEngine.InputSystem;
public class PauseMenuController : MonoBehaviour
{
    // 用于暂停阻断相关的操作
    // [Header("玩家控制器引用")]
    // [SerializeField] private PlayerController playerController;
    // [SerializeField] private PlayerWeaponController playerWeaponController;
    // [SerializeField] private PlayerCameraFollow playerCameraFollow;

    private GameManager gameManager;
    private UIManager uiManager;

    private bool isPaused = false;

    private void Awake()
    {
        gameManager = GameRoot.Instance.Game;
        uiManager = GameRoot.Instance.UI;
    }

    // 订阅/取消订阅游戏状态改变事件
    private void OnEnable()
    {
        gameManager.OnGameStateChanged += HandleGameStateChanged;

    }
    private void OnDisable()
    {
        gameManager.OnGameStateChanged -= HandleGameStateChanged;
    }
    // 检测是否 按下了暂停键（例如 Escape 键），并切换游戏状态
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        if (IsSettingsInputCaptured())
        {
            return;
        }

        TogglePause();
    }

    private bool IsSettingsInputCaptured()
    {
        // 设置面板关闭的同一帧仍由它持有 Esc，避免暂停控制器继续恢复游戏。
        return uiManager.IsPanelOpen(UIConst.SettingsPanel)
            || uiManager.WasPanelClosedThisFrame(UIConst.SettingsPanel);
    }

    // 暂不处理处于什么状态。暂停逻辑：只要按ecs就会改变暂停状态
    // 切换全局管理器的游戏状态，用事件响应来处理暂停
    private void TogglePause()
    {
        // 处理esc键的逻辑：如果是游戏进行中，暂停游戏；如果是暂停状态，恢复游戏。
        

        if (gameManager.CurrentState == GameState.Playing)
        {
            gameManager.Pause();
        }
        else if (gameManager.CurrentState == GameState.Paused)
        {
            gameManager.Resume();
        }
    }

    // 暂停状态事件响应。处理esc，可以将这个处理提出去
    private void HandleGameStateChanged(GameState newState)
    {
        
        if (newState == GameState.Paused)
        {
            BasePanel pausePanel = uiManager.OpenPanel(UIConst.PausePanel);
            isPaused = pausePanel != null;

            // 禁用玩家控制器、武器控制器和相机跟随脚本
            // SetGameplayInputEnabled(false);
            return ;

        }
        else if (newState == GameState.Playing)
        {
            if(isPaused)
            {
                uiManager.ClosePanel(UIConst.PausePanel);
                isPaused = false;
            }
            // 启用玩家控制器、武器控制器和相机跟随脚本
            // SetGameplayInputEnabled(true);
        }
    }

    // 设置其他组件的启用状态
    // private void SetGameplayInputEnabled(bool isEnabled)
    // {
    //     if (playerController != null)
    //     {
    //         playerController.enabled = isEnabled;
    //     }

    //     if (playerWeaponController != null)
    //     {
    //         playerWeaponController.enabled = isEnabled;
    //     }

    //     if (playerCameraFollow != null)
    //     {
    //         playerCameraFollow.enabled = isEnabled;
    //     }
    //     Cursor.lockState = isEnabled ? CursorLockMode.Locked : CursorLockMode.None;
    //     Cursor.visible = !isEnabled;
    // }



}
