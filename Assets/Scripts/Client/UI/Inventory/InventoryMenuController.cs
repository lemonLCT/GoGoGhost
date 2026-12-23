using UnityEngine;
using UnityEngine.InputSystem;


// 背包菜单控制器，负责处理背包UI的打开和关闭，以及与游戏状态管理器的交互。
[DisallowMultipleComponent]
public sealed class InventoryMenuController : MonoBehaviour
{
  
    // 全局游戏状态管理器，用于打开或关闭背包状态。
    private GameManager gameManager;
    private UIManager uiManager;


    // 记录面板是否由当前控制器成功打开。
    private bool isInventoryOpen;


    private void Awake()
    {
        gameManager = GameRoot.Instance.Game;
        uiManager = GameRoot.Instance.UI;
    }

    private void OnEnable()
    {
        gameManager.OnGameStateChanged += HandleGameStateChanged;
    }

    private void OnDisable()
    {
        gameManager.OnGameStateChanged -= HandleGameStateChanged;
    }

    

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        
        ToggleInventory(keyboard);
    }
    // 根据当前游戏状态打开或关闭背包。
    private void ToggleInventory(Keyboard keyboard = null)
    {
        if(Keyboard.current == null)
        {
            return;
        }
        // 处理esc键的逻辑：如果当前是背包状态，关闭背包
        if (keyboard.escapeKey.wasPressedThisFrame && gameManager.CurrentState == GameState.Inventory)
        {
            gameManager.CloseInventory();
            return;
           
        }
        if (keyboard.tabKey.wasPressedThisFrame)
        {
            if (gameManager.CurrentState == GameState.Playing)
            {
                gameManager.OpenInventory();
            }
            else if (gameManager.CurrentState == GameState.Inventory)
            {
                gameManager.CloseInventory();
            }
        }
        
    }
    

    private void HandleGameStateChanged(GameState newState)
    {
        // 这里可以根据游戏状态的变化来处理背包UI的显示或隐藏逻辑。
        // 例如，当游戏状态变为Inventory时，显示背包UI；当游戏状态变为Playing时，隐藏背包UI。
        if (newState == GameState.Inventory)
        {
            BasePanel inventoryPanel =
                uiManager.OpenPanel(UIConst.InventoryPanel);

            isInventoryOpen = inventoryPanel != null;


            return;
        }
        // 处理背包关闭的情况
        if (newState == GameState.Playing && isInventoryOpen)
        {
            uiManager.ClosePanel(UIConst.InventoryPanel);
            isInventoryOpen = false;
        }
        
        
    }   


}
