using UnityEngine;
using System;
public enum GameState
{
    MainMenu,           // 主菜单状态，显示游戏标题、开始按钮等UI元素。
    Loading,            // 加载状态，显示加载进度条或动画，准备游戏资源。   
    Playing,            // 游戏进行中状态，玩家可以控制角色、进行游戏活动。
    Paused,             // 暂停状态，游戏暂停，显示暂停菜单，玩家可以选择继续、重新开始或退出。
    GameOver            // 游戏结束状态，显示游戏结束界面，玩家可以选择重新开始或返回主菜单。
}



// 游戏状态管理器，负责管理游戏的整体状态、流程和核心系统的协调。
public class GameManager : MonoBehaviour
{
    public GameState CurrentState { get; private set; }    // 当前游戏状态

    public event Action<GameState> OnGameStateChanged;     // 游戏状态改变事件响应

    public void Init()
    {
        ChangeState(GameState.MainMenu);
    }

    // 切换游戏状态的方法，负责处理状态转换逻辑和触发事件
    public void ChangeState(GameState newState)
    {        
        if (CurrentState == newState) return;               // 如果新状态与当前状态相
        CurrentState = newState;                            // 更新当前状态
        OnGameStateChanged?.Invoke(CurrentState);           // 触发状态改变事件，通知其他系统
        Debug.Log($"游戏状态改变为: {CurrentState}");        // 输出当前状态到控制台
    }
    // 停止游戏
    public void Pause()
    {
        if (CurrentState == GameState.Playing)
        {
            ChangeState(GameState.Paused);
            Time.timeScale = 0f; // 暂停游戏时间
        }
    }
    // 继续游戏
    public void Resume()
    {
        if (CurrentState == GameState.Paused)
        {
            ChangeState(GameState.Playing);
            Time.timeScale = 1f; // 恢复游戏时间
        }
    }
    // 结束游戏
    public void GameOver()
    {
        
    }
}
