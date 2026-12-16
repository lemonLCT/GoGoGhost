using UnityEngine;
using System;
public enum GameState
{
    MainMenu,           // 主菜单状态，显示游戏标题、开始按钮等UI元素。
    Loading,            // 加载状态，显示加载进度条或动画，准备游戏资源。   
    Playing,            // 游戏进行中状态，玩家可以控制角色、进行游戏活动。
    Paused,             // 暂停状态，游戏暂停，显示暂停菜单，玩家可以选择继续、重新开始或退出。
    Inventory,          // 背包状态，玩家可以查看和管理背包中的物品。
    ChoosingUpgrade,    // 升级三选一状态，冻结战斗直到选择完成。
    GameOver            // 游戏结束状态，显示游戏结束界面，玩家可以选择重新开始或返回主菜单。
}

public enum GameResult
{
    Victory,        // 游戏胜利，玩家完成了游戏目标。
    Defeat          // 游戏失败，玩家未能完成游戏目标或角色死亡。
}


// 游戏状态管理器，负责管理游戏的整体状态、流程和核心系统的协调。
public class GameManager : MonoBehaviour
{
    public GameState CurrentState { get; private set; }    // 当前游戏状态

    public event Action<GameState> OnGameStateChanged;     // 游戏状态改变事件响应
    public event Action<GameResult> OnGameEnded;           // 游戏结束事件响应，传递游戏结果（胜利或失败）




    public void Init()
    {
        Time.timeScale = 1f; // 确保游戏时间正常运行
        ChangeState(GameState.MainMenu);
    }

    // 切换游戏状态的方法，负责处理状态转换逻辑和触发事件
    private void ChangeState(GameState newState)
    {        
        if (CurrentState == newState) return;               // 如果新状态与当前状态相
        CurrentState = newState;                            // 更新当前状态
        OnGameStateChanged?.Invoke(CurrentState);           // 触发状态改变事件，通知其他系统
        Debug.Log($"游戏状态改变为: {CurrentState}");        // 输出当前状态到控制台
    }
    // 进入加载中状态
    public void BeginLoading()
    {
        Time.timeScale = 1f;
        ChangeState(GameState.Loading);
    }

    public void StartPlaying()
    {
        Time.timeScale = 1f; // 先暂停时间再广播状态，保证状态改变时时间正常

        ChangeState(GameState.Playing);
    }

    // 从游戏进行状态打开背包。
    public void OpenInventory()
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        Time.timeScale = 0f;
        ChangeState(GameState.Inventory);
    }

    // 从背包状态返回游戏。
    public void CloseInventory()
    {
        if (CurrentState != GameState.Inventory)
        {
            return;
        }

        Time.timeScale = 1f;
        ChangeState(GameState.Playing);
    }

    public void BeginUpgradeSelection()
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        Time.timeScale = 0f;
        ChangeState(GameState.ChoosingUpgrade);
    }

    public void CompleteUpgradeSelection()
    {
        if (CurrentState != GameState.ChoosingUpgrade)
        {
            return;
        }

        Time.timeScale = 1f;
        ChangeState(GameState.Playing);
    }

    // 停止游戏
    public void Pause()
    {
        if (CurrentState == GameState.Playing)
        {
            Time.timeScale = 0f; // 暂停游戏时间，同上
            
            ChangeState(GameState.Paused);
        }
        else
        {
            return;
        }
    }
    // 继续游戏
    public void Resume()
    {
        if (CurrentState == GameState.Paused)
        {
            Time.timeScale = 1f; // 恢复游戏时间
            ChangeState(GameState.Playing);
        }
        else
        {
            return;
        }
    }
    // 结束游戏
    public void EndGame(GameResult result)
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        Time.timeScale = 0f;
        ChangeState(GameState.GameOver);
        OnGameEnded?.Invoke(result);
    }
    // 进入主菜单状态，并恢复正常游戏时间。
    public void EnterMainMenu()
    {
        Time.timeScale = 1f;
        ChangeState(GameState.MainMenu);
    }
}
