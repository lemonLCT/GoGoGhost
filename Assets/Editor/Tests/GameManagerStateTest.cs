using UnityEngine;
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
public class GameManagerStateTests : MonoBehaviour
{
    
    private GameObject gameManagerObject;
    private string saveTestDirectory;


    [TearDown]
    public void TearDown()
    {
        
        if(gameManagerObject != null)
        {
            DestroyImmediate(gameManagerObject);
        }
        if (!string.IsNullOrEmpty(saveTestDirectory) && Directory.Exists(saveTestDirectory))
        {
            Directory.Delete(saveTestDirectory, true);
        }
        Time.timeScale = 1f; // 确保在测试结束后恢复时间缩放
    }
    [Test]
    public void StartPlaying_ChangesStateToPlaying()
    {
        Type gameManagerType = ResolveComponentType("GameManager");
        gameManagerObject = new GameObject("GameManagerTest");
        Component gameManager = gameManagerObject.AddComponent(gameManagerType);

        MethodInfo startPlaying = gameManagerType.GetMethod(
            "StartPlaying",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            startPlaying,
            Is.Not.Null,
            "GameManager.StartPlaying() 尚未实现。");

        startPlaying.Invoke(gameManager, null);

        PropertyInfo currentState = gameManagerType.GetProperty("CurrentState");

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("Playing"));
    }
    // 通过反射从程序集获取 GameManager 类型，以便在测试中使用
    private static Type ResolveComponentType(string typeName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name == "Assembly-CSharp")
            {
                return assembly.GetType(typeName);
            }
        }

        return null;
    }
    [Test]
    public void StartPlaying_RestoresTimeScale()
    {
        Type gameManagerType = ResolveComponentType("GameManager");
        gameManagerObject = new GameObject("GameManagerTest");
        Component gameManager = gameManagerObject.AddComponent(gameManagerType);

        MethodInfo startPlaying = gameManagerType.GetMethod(
            "StartPlaying",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            startPlaying,
            Is.Not.Null,
            "GameManager.StartPlaying() 尚未实现。");

        Time.timeScale = 0f;

        startPlaying.Invoke(gameManager, null);

        Assert.That(Time.timeScale, Is.EqualTo(1f));
    }

    [Test]
    public void PauseMenuController_TogglesPlayingAndPaused()
    {
        Type gameManagerType = ResolveComponentType("GameManager");
        Type pauseControllerType = ResolveComponentType("PauseMenuController");

        Assert.That(
            pauseControllerType,
            Is.Not.Null,
            "PauseMenuController 尚未实现。");

        gameManagerObject = new GameObject("PauseMenuControllerTest");
        gameManagerObject.SetActive(false);

        Component gameManager =
            gameManagerObject.AddComponent(gameManagerType);

        Component pauseController =
            gameManagerObject.AddComponent(pauseControllerType);

        FieldInfo gameManagerField = pauseControllerType.GetField(
            "gameManager",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(gameManagerField, Is.Not.Null);

        gameManagerField.SetValue(pauseController, gameManager);

        MethodInfo startPlaying = gameManagerType.GetMethod(
            "StartPlaying",
            BindingFlags.Instance | BindingFlags.Public);

        MethodInfo togglePause = pauseControllerType.GetMethod(
            "TogglePause",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(togglePause, Is.Not.Null);

        PropertyInfo currentState =
            gameManagerType.GetProperty("CurrentState");

        startPlaying.Invoke(gameManager, null);

        togglePause.Invoke(pauseController, null);

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("Paused"));

        Assert.That(Time.timeScale, Is.EqualTo(0f));

        togglePause.Invoke(pauseController, null);

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("Playing"));

        Assert.That(Time.timeScale, Is.EqualTo(1f));
    }


    [Test]
    public void BeginLoading_ChangesStateToLoading()
    {
        Type gameManagerType = ResolveComponentType("GameManager");

        gameManagerObject = new GameObject("GameManagerTest");
        Component gameManager =
            gameManagerObject.AddComponent(gameManagerType);

        MethodInfo beginLoading = gameManagerType.GetMethod(
            "BeginLoading",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            beginLoading,
            Is.Not.Null,
            "GameManager.BeginLoading() 尚未实现。");

        beginLoading.Invoke(gameManager, null);

        PropertyInfo currentState =
            gameManagerType.GetProperty("CurrentState");

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("Loading"));
    }

    [Test]
    public void BeginLoading_RestoresTimeScale()
    {
        Type gameManagerType = ResolveComponentType("GameManager");

        gameManagerObject = new GameObject("GameManagerTest");
        Component gameManager =
            gameManagerObject.AddComponent(gameManagerType);

        MethodInfo beginLoading = gameManagerType.GetMethod(
            "BeginLoading",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            beginLoading,
            Is.Not.Null,
            "GameManager.BeginLoading() 尚未实现。");

        Time.timeScale = 0f;

        beginLoading.Invoke(gameManager, null);

        Assert.That(Time.timeScale, Is.EqualTo(1f));
    }


    [Test]
    public void OpenAndCloseInventory_ChangesStateAndTimeScale()
    {
        Type gameManagerType = ResolveComponentType("GameManager");

        gameManagerObject = new GameObject("GameManagerTest");
        Component gameManager =
            gameManagerObject.AddComponent(gameManagerType);

        MethodInfo startPlaying = gameManagerType.GetMethod(
            "StartPlaying",
            BindingFlags.Instance | BindingFlags.Public);

        MethodInfo openInventory = gameManagerType.GetMethod(
            "OpenInventory",
            BindingFlags.Instance | BindingFlags.Public);

        MethodInfo closeInventory = gameManagerType.GetMethod(
            "CloseInventory",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            openInventory,
            Is.Not.Null,
            "GameManager.OpenInventory() 尚未实现。");

        Assert.That(
            closeInventory,
            Is.Not.Null,
            "GameManager.CloseInventory() 尚未实现。");

        PropertyInfo currentState =
            gameManagerType.GetProperty("CurrentState");

        startPlaying.Invoke(gameManager, null);
        openInventory.Invoke(gameManager, null);

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("Inventory"));

        Assert.That(Time.timeScale, Is.EqualTo(0f));

        closeInventory.Invoke(gameManager, null);

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("Playing"));

        Assert.That(Time.timeScale, Is.EqualTo(1f));
    }
    
    
    [Test]
    public void TakeDamage_WhenHealthReachesZero_RaisesDiedOnce()
    {
        Type playerControllerType =
            ResolveComponentType("PlayerController");

        Assert.That(
            playerControllerType,
            Is.Not.Null,
            "未能从 Assembly-CSharp 找到 PlayerController。");

        gameManagerObject = new GameObject("PlayerDeathTest");

        Component playerController =
            gameManagerObject.AddComponent(playerControllerType);

        EventInfo diedEvent = playerControllerType.GetEvent(
            "Died",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            diedEvent,
            Is.Not.Null,
            "PlayerController.Died 事件尚未实现。");

        int diedCount = 0;
        object reportedPlayer = null;

        Action<object> callback = deadPlayer =>
        {
            diedCount++;
            reportedPlayer = deadPlayer;
        };

        Delegate handler = Delegate.CreateDelegate(
            diedEvent.EventHandlerType,
            callback.Target,
            callback.Method);

        diedEvent.AddEventHandler(playerController, handler);

        MethodInfo takeDamage = playerControllerType.GetMethod(
            "TakeDamage",
            new[] { typeof(float) });

        Assert.That(
            takeDamage,
            Is.Not.Null,
            "PlayerController.TakeDamage(float) 不存在。");

        takeDamage.Invoke(playerController, new object[] { 10000f });
        takeDamage.Invoke(playerController, new object[] { 10000f });

        Assert.That(diedCount, Is.EqualTo(1));
        Assert.That(reportedPlayer, Is.SameAs(playerController));

        PropertyInfo isAlive =
            playerControllerType.GetProperty("IsAlive");

        Assert.That(
            isAlive.GetValue(playerController),
            Is.EqualTo(false));
    }

    
    // 测试结束游戏时，GameManager 是否进入 GameOver 状态，并且只触发一次 OnGameEnded 事件
    // 根据运行时得到的参数类型，创建完全匹配的 Action<T>。
    // GameResult 是值类型枚举，不能直接把 Action<object> 强制转换过去。
    private static Delegate CreateActionHandler(
        Type argumentType,
        Action<object> callback)
    {
        MethodInfo factoryMethod =
            typeof(GameManagerStateTests).GetMethod(
                nameof(CreateActionHandlerGeneric),
                BindingFlags.Static | BindingFlags.NonPublic);

        MethodInfo typedFactoryMethod =
            factoryMethod.MakeGenericMethod(argumentType);

        return (Delegate)typedFactoryMethod.Invoke(
            null,
            new object[] { callback });
    }

    // 运行时的 T 会变成 GameResult。
    // 在这个类型完全匹配的委托内部，再把结果安全地传给 object 回调。
    private static Action<T> CreateActionHandlerGeneric<T>(
        Action<object> callback)
    {
        return value => callback(value);
    }

    [Test]
    public void EndGame_FromPlaying_EntersGameOverAndRaisesDefeatOnce()
    {
        Type gameManagerType =
            ResolveComponentType("GameManager");

        Assert.That(
            gameManagerType,
            Is.Not.Null,
            "未能从 Assembly-CSharp 找到 GameManager。");

        Type gameResultType =
            ResolveComponentType("GameResult");

        Assert.That(
            gameResultType,
            Is.Not.Null,
            "GameResult 枚举尚未实现。");

        gameManagerObject =
            new GameObject("GameEndTest");

        Component gameManager =
            gameManagerObject.AddComponent(gameManagerType);

        MethodInfo startPlaying =
            gameManagerType.GetMethod(
                "StartPlaying",
                BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            startPlaying,
            Is.Not.Null,
            "GameManager.StartPlaying() 尚未实现。");

        MethodInfo endGame =
            gameManagerType.GetMethod(
                "EndGame",
                new[] { gameResultType });

        Assert.That(
            endGame,
            Is.Not.Null,
            "GameManager.EndGame(GameResult) 尚未实现。");

        EventInfo gameEndedEvent =
            gameManagerType.GetEvent(
                "OnGameEnded",
                BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            gameEndedEvent,
            Is.Not.Null,
            "GameManager.OnGameEnded 事件尚未实现。");

        object defeatResult =
            Enum.Parse(gameResultType, "Defeat");

        int eventCount = 0;
        object reportedResult = null;

        Action<object> callback = result =>
        {
            eventCount++;
            reportedResult = result;
        };

        Delegate handler =
            CreateActionHandler(
                gameResultType,
                callback);

        gameEndedEvent.AddEventHandler(
            gameManager,
            handler);

        startPlaying.Invoke(
            gameManager,
            null);

        endGame.Invoke(
            gameManager,
            new[] { defeatResult });

        // 第二次调用发生在 GameOver 状态，应该被 EndGame 拒绝。
        endGame.Invoke(
            gameManager,
            new[] { defeatResult });

        PropertyInfo currentState =
            gameManagerType.GetProperty("CurrentState");

        Assert.That(
            currentState,
            Is.Not.Null,
            "GameManager.CurrentState 属性不存在。");

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("GameOver"));

        Assert.That(
            Time.timeScale,
            Is.EqualTo(0f));

        Assert.That(
            eventCount,
            Is.EqualTo(1));

        Assert.That(
            reportedResult,
            Is.Not.Null);

        Assert.That(
            reportedResult.ToString(),
            Is.EqualTo("Defeat"));
    }

    // 测试从 GameOver 状态返回主菜单时，GameManager 是否进入 MainMenu 状态，并且恢复 Time.timeScale。
    [Test]
    public void EnterMainMenu_FromGameOver_RestoresTimeAndState()
    {
        Type gameManagerType =
            ResolveComponentType("GameManager");

        Assert.That(
            gameManagerType,
            Is.Not.Null,
            "未能从 Assembly-CSharp 找到 GameManager。");

        Type gameResultType =
            ResolveComponentType("GameResult");

        Assert.That(
            gameResultType,
            Is.Not.Null,
            "GameResult 枚举尚未实现。");

        gameManagerObject =
            new GameObject("EnterMainMenuTest");

        Component gameManager =
            gameManagerObject.AddComponent(gameManagerType);

        MethodInfo startPlaying =
            gameManagerType.GetMethod(
                "StartPlaying",
                BindingFlags.Instance | BindingFlags.Public);

        MethodInfo endGame =
            gameManagerType.GetMethod(
                "EndGame",
                new[] { gameResultType });

        MethodInfo enterMainMenu =
            gameManagerType.GetMethod(
                "EnterMainMenu",
                BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            enterMainMenu,
            Is.Not.Null,
            "GameManager.EnterMainMenu() 尚未实现。");

        object defeatResult =
            Enum.Parse(gameResultType, "Defeat");

        startPlaying.Invoke(
            gameManager,
            null);

        endGame.Invoke(
            gameManager,
            new[] { defeatResult });

        Assert.That(
            Time.timeScale,
            Is.EqualTo(0f),
            "进入 GameOver 后游戏时间应该暂停。");

        enterMainMenu.Invoke(
            gameManager,
            null);

        PropertyInfo currentState =
            gameManagerType.GetProperty("CurrentState");

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("MainMenu"));

        Assert.That(
            Time.timeScale,
            Is.EqualTo(1f));
    }

    // 测试 RunManager 在玩家死亡时，是否正确结束游戏并防止重复结束。
    [Test]
    public void RunManager_WhenPlayerDies_EndsGameAndRejectsSecondFinish()
    {
        Type enemySpawnerType =
            ResolveComponentType("EnemySpawner");
        Type gameManagerType =
            ResolveComponentType("GameManager");

        Type gameResultType =
            ResolveComponentType("GameResult");

        Type playerControllerType =
            ResolveComponentType("PlayerController");

        Type runManagerType =
            ResolveComponentType("RunManager");

        Assert.That(enemySpawnerType, Is.Not.Null);
        Assert.That(gameManagerType, Is.Not.Null);
        Assert.That(gameResultType, Is.Not.Null);
        Assert.That(playerControllerType, Is.Not.Null);
        Assert.That(runManagerType, Is.Not.Null);

        // 所有测试对象都放到一个根对象下，
        // TearDown 销毁根对象时会一起清理。
        gameManagerObject =
            new GameObject("RunManagerDeathTestRoot");

        GameObject managerObject =
            new GameObject("GameManager");

        managerObject.transform.SetParent(
            gameManagerObject.transform);

        Component gameManager =
            managerObject.AddComponent(gameManagerType);

        GameObject playerObject =
            new GameObject("Player");

        playerObject.transform.SetParent(
            gameManagerObject.transform);

        Component playerController =
            playerObject.AddComponent(playerControllerType);

        // 保持非激活，防止测试准备好引用之前，
        // Unity 自动执行 RunManager 的生命周期方法。
        GameObject runManagerObject =
            new GameObject("RunManager");

        runManagerObject.SetActive(false);

        
        
        runManagerObject.transform.SetParent(
            gameManagerObject.transform);

        Component enemySpawner =
            runManagerObject.AddComponent(enemySpawnerType);

        FieldInfo enemySpawnerField =
            runManagerType.GetField(
                "enemySpawner",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            enemySpawnerField,
            Is.Not.Null,
            "RunManager.enemySpawner 字段尚未实现。");


        


        Component runManager =
            runManagerObject.AddComponent(runManagerType);

        FieldInfo playerControllerField =
            runManagerType.GetField(
                "playerController",
                BindingFlags.Instance | BindingFlags.NonPublic);

        enemySpawnerField.SetValue(
            runManager,
            enemySpawner);

        Assert.That(
            playerControllerField,
            Is.Not.Null,
            "RunManager.playerController 字段尚未实现。");

        FieldInfo gameManagerField =
            runManagerType.GetField(
                "gameManager",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            gameManagerField,
            Is.Not.Null,
            "RunManager.gameManager 字段尚未实现。");

        playerControllerField.SetValue(
            runManager,
            playerController);

        gameManagerField.SetValue(
            runManager,
            gameManager);

        ConfigureSaveManager(runManagerType, runManager, gameManagerObject.transform);

        MethodInfo onEnable =
            runManagerType.GetMethod(
                "OnEnable",
                BindingFlags.Instance | BindingFlags.NonPublic);

        MethodInfo onDisable =
            runManagerType.GetMethod(
                "OnDisable",
                BindingFlags.Instance | BindingFlags.NonPublic);

        MethodInfo finishRun =
            runManagerType.GetMethod(
                "FinishRun",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            onEnable,
            Is.Not.Null,
            "RunManager.OnEnable() 尚未实现。");

        Assert.That(
            onDisable,
            Is.Not.Null,
            "RunManager.OnDisable() 尚未实现。");

        Assert.That(
            finishRun,
            Is.Not.Null,
            "RunManager.FinishRun(GameResult) 尚未实现。");

        // 手动执行 OnEnable，模拟 RunManager 开始监听玩家事件。
        onEnable.Invoke(
            runManager,
            null);

        MethodInfo startPlaying =
            gameManagerType.GetMethod("StartPlaying");

        startPlaying.Invoke(
            gameManager,
            null);

        MethodInfo takeDamage =
            playerControllerType.GetMethod(
                "TakeDamage",
                new[] { typeof(float) });

        // 玩家死亡后，RunManager 应把游戏结束为 Defeat。
        takeDamage.Invoke(
            playerController,
            new object[] { 10000f });

        PropertyInfo currentState =
            gameManagerType.GetProperty("CurrentState");

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("GameOver"));

        Assert.That(
            Time.timeScale,
            Is.EqualTo(0f));

        // 人为恢复到 Playing，用来检查 RunManager 自己的防重复标记。
        startPlaying.Invoke(
            gameManager,
            null);

        object defeatResult =
            Enum.Parse(gameResultType, "Defeat");

        finishRun.Invoke(
            runManager,
            new[] { defeatResult });

        // 如果 isRunEnded 生效，第二次 FinishRun 不会再次结束游戏。
        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("Playing"));

        Assert.That(
            Time.timeScale,
            Is.EqualTo(1f));

        // 测试结束前取消事件订阅。
        onDisable.Invoke(
            runManager,
            null);
    }
    // 测试 GameplayInputController 在游戏状态变化时，是否正确启用或禁用玩家输入。
    [Test]
    public void GameplayInputController_WhenStateChanges_UpdatesGameplayInput()
    {
        Type gameplayInputControllerType =
            ResolveComponentType("GameplayInputController");

        Type playerControllerType =
            ResolveComponentType("PlayerController");

        Type weaponControllerType =
            ResolveComponentType("PlayerWeaponController");

        Type cameraFollowType =
            ResolveComponentType("PlayerCameraFollow");

        Type gameStateType =
            ResolveComponentType("GameState");

        Assert.That(
            gameplayInputControllerType,
            Is.Not.Null,
            "尚未创建 GameplayInputController。");

        Assert.That(playerControllerType, Is.Not.Null);
        Assert.That(weaponControllerType, Is.Not.Null);
        Assert.That(cameraFollowType, Is.Not.Null);
        Assert.That(gameStateType, Is.Not.Null);

        gameManagerObject =
            new GameObject("GameplayInputTestRoot");

        // 避免组件自动执行依赖 GameRoot 的生命周期方法。
        gameManagerObject.SetActive(false);

        Component playerController =
            gameManagerObject.AddComponent(playerControllerType);

        Component weaponController =
            gameManagerObject.AddComponent(weaponControllerType);

        Component cameraFollow =
            gameManagerObject.AddComponent(cameraFollowType);

        Component gameplayInputController =
            gameManagerObject.AddComponent(gameplayInputControllerType);

        FieldInfo playerControllerField =
            gameplayInputControllerType.GetField(
                "playerController",
                BindingFlags.Instance | BindingFlags.NonPublic);

        FieldInfo weaponControllerField =
            gameplayInputControllerType.GetField(
                "playerWeaponController",
                BindingFlags.Instance | BindingFlags.NonPublic);

        FieldInfo cameraFollowField =
            gameplayInputControllerType.GetField(
                "playerCameraFollow",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(playerControllerField, Is.Not.Null);
        Assert.That(weaponControllerField, Is.Not.Null);
        Assert.That(cameraFollowField, Is.Not.Null);

        playerControllerField.SetValue(
            gameplayInputController,
            playerController);

        weaponControllerField.SetValue(
            gameplayInputController,
            weaponController);

        cameraFollowField.SetValue(
            gameplayInputController,
            cameraFollow);

        MethodInfo handleGameStateChanged =
            gameplayInputControllerType.GetMethod(
                "HandleGameStateChanged",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(handleGameStateChanged, Is.Not.Null);

        object gameOverState =
            Enum.Parse(gameStateType, "GameOver");

        object playingState =
            Enum.Parse(gameStateType, "Playing");

        object pausedState =
            Enum.Parse(gameStateType, "Paused");

        handleGameStateChanged.Invoke(
            gameplayInputController,
            new[] { gameOverState });

        AssertGameplayInputEnabled(
            playerController,
            weaponController,
            cameraFollow,
            false);

        handleGameStateChanged.Invoke(
            gameplayInputController,
            new[] { playingState });

        AssertGameplayInputEnabled(
            playerController,
            weaponController,
            cameraFollow,
            true);

        handleGameStateChanged.Invoke(
            gameplayInputController,
            new[] { pausedState });

        AssertGameplayInputEnabled(
            playerController,
            weaponController,
            cameraFollow,
            false);
    }

    private static void AssertGameplayInputEnabled(
        Component playerController,
        Component weaponController,
        Component cameraFollow,
        bool expected)
    {
        Assert.That(
            ((Behaviour)playerController).enabled,
            Is.EqualTo(expected));

        Assert.That(
            ((Behaviour)weaponController).enabled,
            Is.EqualTo(expected));

        Assert.That(
            ((Behaviour)cameraFollow).enabled,
            Is.EqualTo(expected));
    }

    // 测试 GameResultUIController 是否正确映射游戏结果到对应的 UI 面板名称。
    [Test]
    public void GameResultUIController_MapsResultsToCorrectPanels()
    {
        Type controllerType =
            ResolveComponentType("GameResultUIController");

        Type gameResultType =
            ResolveComponentType("GameResult");

        Assert.That(
            controllerType,
            Is.Not.Null,
            "尚未创建 GameResultUIController。");

        Assert.That(gameResultType, Is.Not.Null);

        gameManagerObject =
            new GameObject("GameResultUIControllerTest");

        gameManagerObject.SetActive(false);

        Component controller =
            gameManagerObject.AddComponent(controllerType);

        MethodInfo getPanelName =
            controllerType.GetMethod(
                "GetPanelName",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            getPanelName,
            Is.Not.Null,
            "尚未实现 GetPanelName(GameResult)。");

        object defeatResult =
            Enum.Parse(gameResultType, "Defeat");

        object victoryResult =
            Enum.Parse(gameResultType, "Victory");

        object defeatPanelName =
            getPanelName.Invoke(
                controller,
                new[] { defeatResult });

        object victoryPanelName =
            getPanelName.Invoke(
                controller,
                new[] { victoryResult });

        Assert.That(
            defeatPanelName,
            Is.EqualTo("DefeatPanel"));

        Assert.That(
            victoryPanelName,
            Is.EqualTo("VictoryPanel"));
    }
    // 测试 GameResultPanel 是否继承自 BasePanel，并且包含必要的按钮字段和处理方法。
    [Test]
    public void GameResultPanel_HasRequiredButtonContract()
    {
        Type gameResultPanelType =
            ResolveComponentType("GameResultPanel");

        Type basePanelType =
            ResolveComponentType("BasePanel");

        Assert.That(
            gameResultPanelType,
            Is.Not.Null,
            "尚未创建 GameResultPanel。");

        Assert.That(basePanelType, Is.Not.Null);

        Assert.That(
            basePanelType.IsAssignableFrom(gameResultPanelType),
            Is.True,
            "GameResultPanel 必须继承 BasePanel。");

        FieldInfo restartButtonField =
            gameResultPanelType.GetField(
                "restartButton",
                BindingFlags.Instance | BindingFlags.NonPublic);

        FieldInfo mainMenuButtonField =
            gameResultPanelType.GetField(
                "mainMenuButton",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            restartButtonField,
            Is.Not.Null,
            "缺少 restartButton 字段。");

        Assert.That(
            mainMenuButtonField,
            Is.Not.Null,
            "缺少 mainMenuButton 字段。");

        Assert.That(
            restartButtonField.FieldType.FullName,
            Is.EqualTo("UnityEngine.UI.Button"));

        Assert.That(
            mainMenuButtonField.FieldType.FullName,
            Is.EqualTo("UnityEngine.UI.Button"));

        MethodInfo restartHandler =
            gameResultPanelType.GetMethod(
                "OnRestartButtonClicked",
                BindingFlags.Instance | BindingFlags.NonPublic);

        MethodInfo mainMenuHandler =
            gameResultPanelType.GetMethod(
                "OnMainMenuButtonClicked",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            restartHandler,
            Is.Not.Null,
            "缺少重新开始按钮处理方法。");

        Assert.That(
            mainMenuHandler,
            Is.Not.Null,
            "缺少返回主菜单按钮处理方法。");
    }

    [Test]
    public void UIManager_RegistersGameResultPanelPaths()
    {
        Type uiManagerType =
            ResolveComponentType("UIManager");

        Assert.That(uiManagerType, Is.Not.Null);

        gameManagerObject =
            new GameObject(
                "UIManagerResultPathTest",
                typeof(RectTransform),
                typeof(Canvas));

        Component uiManager =
            gameManagerObject.AddComponent(uiManagerType);

        FieldInfo uiRootField =
            uiManagerType.GetField(
                "uiRoot",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(uiRootField, Is.Not.Null);

        uiRootField.SetValue(
            uiManager,
            gameManagerObject.transform);

        MethodInfo initMethod =
            uiManagerType.GetMethod(
                "Init",
                BindingFlags.Instance | BindingFlags.Public);

        Assert.That(initMethod, Is.Not.Null);

        initMethod.Invoke(uiManager, null);

        FieldInfo panelPathDictField =
            uiManagerType.GetField(
                "panelPathDict",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(panelPathDictField, Is.Not.Null);

        System.Collections.IDictionary panelPathDict =
            (System.Collections.IDictionary)
            panelPathDictField.GetValue(uiManager);

        Assert.That(
            panelPathDict.Contains("DefeatPanel"),
            Is.True,
            "UIManager 尚未注册 DefeatPanel。");

        Assert.That(
            panelPathDict["DefeatPanel"],
            Is.EqualTo("GameResult/DefeatPanel"));

        Assert.That(
            panelPathDict.Contains("VictoryPanel"),
            Is.True,
            "UIManager 尚未注册 VictoryPanel。");

        Assert.That(
            panelPathDict["VictoryPanel"],
            Is.EqualTo("GameResult/VictoryPanel"));
    }
    // 测试 DefeatPanel 预制件是否存在，并且挂载了 GameResultPanel 脚本，同时绑定了重新开始和返回主菜单按钮。
    [Test]
    public void DefeatPanelPrefab_HasScriptAndButtonReferences()
    {
        const string prefabPath =
            "Assets/Resources/Prefabs/Panel/GameResult/DefeatPanel.prefab";

        GameObject prefab =
            UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                prefabPath);

        Assert.That(
            prefab,
            Is.Not.Null,
            "没有找到 DefeatPanel Prefab。");

        Type gameResultPanelType =
            ResolveComponentType("GameResultPanel");

        Assert.That(gameResultPanelType, Is.Not.Null);

        Component gameResultPanel =
            prefab.GetComponent(gameResultPanelType);

        Assert.That(
            gameResultPanel,
            Is.Not.Null,
            "DefeatPanel 根对象没有挂载 GameResultPanel。");

        UnityEditor.SerializedObject serializedPanel =
            new UnityEditor.SerializedObject(gameResultPanel);

        UnityEditor.SerializedProperty restartButton =
            serializedPanel.FindProperty("restartButton");

        UnityEditor.SerializedProperty mainMenuButton =
            serializedPanel.FindProperty("mainMenuButton");

        Assert.That(
            restartButton,
            Is.Not.Null,
            "没有找到 restartButton 字段。");

        Assert.That(
            mainMenuButton,
            Is.Not.Null,
            "没有找到 mainMenuButton 字段。");

        Assert.That(
            restartButton.objectReferenceValue,
            Is.Not.Null,
            "DefeatPanel 没有绑定重新开始按钮。");

        Assert.That(
            mainMenuButton.objectReferenceValue,
            Is.Not.Null,
            "DefeatPanel 没有绑定返回主菜单按钮。");
    }
    // 测试 EnemySpawner 是否默认设置为三波敌人，并且在完成所有波次后只触发一次 AllWavesCompleted 事件。
    [Test]
    public void EnemySpawner_DefaultsToThreeWavesAndCompletesOnlyOnce()
    {
        Type enemySpawnerType =
            ResolveComponentType("EnemySpawner");

        Assert.That(enemySpawnerType, Is.Not.Null);

        gameManagerObject =
            new GameObject("EnemySpawnerWaveTest");

        gameManagerObject.SetActive(false);

        Component enemySpawner =
            gameManagerObject.AddComponent(enemySpawnerType);

        FieldInfo totalWavesField =
            enemySpawnerType.GetField(
                "totalWaves",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            totalWavesField,
            Is.Not.Null,
            "EnemySpawner 尚未添加 totalWaves。");

        Assert.That(
            totalWavesField.GetValue(enemySpawner),
            Is.EqualTo(3),
            "totalWaves 默认值应当为 3。");

        EventInfo completedEvent =
            enemySpawnerType.GetEvent(
                "AllWavesCompleted",
                BindingFlags.Instance | BindingFlags.Public);

        Assert.That(
            completedEvent,
            Is.Not.Null,
            "尚未添加 AllWavesCompleted 事件。");

        MethodInfo completeAllWaves =
            enemySpawnerType.GetMethod(
                "CompleteAllWaves",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            completeAllWaves,
            Is.Not.Null,
            "尚未实现 CompleteAllWaves()。");

        int completedCount = 0;

        Action completionHandler =
            () => completedCount++;

        completedEvent.AddEventHandler(
            enemySpawner,
            completionHandler);

        completeAllWaves.Invoke(enemySpawner, null);
        completeAllWaves.Invoke(enemySpawner, null);

        completedEvent.RemoveEventHandler(
            enemySpawner,
            completionHandler);

        Assert.That(
            completedCount,
            Is.EqualTo(1),
            "波次完成事件只能广播一次。");
    }
    [Test]
    public void RunManager_WhenAllWavesComplete_EndsGameWithVictoryOnce()
    {
        Type gameManagerType =
            ResolveComponentType("GameManager");

        Type gameResultType =
            ResolveComponentType("GameResult");

        Type playerControllerType =
            ResolveComponentType("PlayerController");

        Type enemySpawnerType =
            ResolveComponentType("EnemySpawner");

        Type runManagerType =
            ResolveComponentType("RunManager");

        Assert.That(gameManagerType, Is.Not.Null);
        Assert.That(gameResultType, Is.Not.Null);
        Assert.That(playerControllerType, Is.Not.Null);
        Assert.That(enemySpawnerType, Is.Not.Null);
        Assert.That(runManagerType, Is.Not.Null);

        gameManagerObject =
            new GameObject("RunManagerVictoryTestRoot");

        GameObject managerObject =
            new GameObject("GameManager");

        managerObject.transform.SetParent(
            gameManagerObject.transform);

        Component gameManager =
            managerObject.AddComponent(gameManagerType);

        GameObject playerObject =
            new GameObject("Player");

        playerObject.transform.SetParent(
            gameManagerObject.transform);

        Component playerController =
            playerObject.AddComponent(playerControllerType);

        GameObject runManagerObject =
            new GameObject("RunManager");

        runManagerObject.SetActive(false);

        runManagerObject.transform.SetParent(
            gameManagerObject.transform);

        Component enemySpawner =
            runManagerObject.AddComponent(enemySpawnerType);

        Component runManager =
            runManagerObject.AddComponent(runManagerType);

        FieldInfo playerControllerField =
            runManagerType.GetField(
                "playerController",
                BindingFlags.Instance | BindingFlags.NonPublic);

        FieldInfo enemySpawnerField =
            runManagerType.GetField(
                "enemySpawner",
                BindingFlags.Instance | BindingFlags.NonPublic);

        FieldInfo gameManagerField =
            runManagerType.GetField(
                "gameManager",
                BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(playerControllerField, Is.Not.Null);
        Assert.That(enemySpawnerField, Is.Not.Null);
        Assert.That(gameManagerField, Is.Not.Null);

        playerControllerField.SetValue(
            runManager,
            playerController);

        enemySpawnerField.SetValue(
            runManager,
            enemySpawner);

        gameManagerField.SetValue(
            runManager,
            gameManager);

        ConfigureSaveManager(runManagerType, runManager, gameManagerObject.transform);

        MethodInfo onEnable =
            runManagerType.GetMethod(
                "OnEnable",
                BindingFlags.Instance | BindingFlags.NonPublic);

        MethodInfo onDisable =
            runManagerType.GetMethod(
                "OnDisable",
                BindingFlags.Instance | BindingFlags.NonPublic);

        MethodInfo handleWaveCompleted =
            runManagerType.GetMethod(
                "HandleWaveCompleted",
                BindingFlags.Instance | BindingFlags.NonPublic);

        MethodInfo startPlaying =
            gameManagerType.GetMethod("StartPlaying");

        Assert.That(onEnable, Is.Not.Null);
        Assert.That(onDisable, Is.Not.Null);
        Assert.That(handleWaveCompleted, Is.Not.Null);
        Assert.That(startPlaying, Is.Not.Null);

        EventInfo gameEndedEvent =
            gameManagerType.GetEvent(
                "OnGameEnded",
                BindingFlags.Instance | BindingFlags.Public);

        Assert.That(gameEndedEvent, Is.Not.Null);

        int resultCount = 0;
        object reportedResult = null;

        Delegate resultHandler =
            CreateActionHandler(
                gameResultType,
                result =>
                {
                    resultCount++;
                    reportedResult = result;
                });

        gameEndedEvent.AddEventHandler(
            gameManager,
            resultHandler);

        onEnable.Invoke(runManager, null);
        startPlaying.Invoke(gameManager, null);

        handleWaveCompleted.Invoke(
            runManager,
            new object[] { int.MaxValue });

        PropertyInfo currentState =
            gameManagerType.GetProperty("CurrentState");

        Assert.That(
            currentState.GetValue(gameManager).ToString(),
            Is.EqualTo("GameOver"));

        Assert.That(
            reportedResult.ToString(),
            Is.EqualTo("Victory"));

        Assert.That(resultCount, Is.EqualTo(1));
        Assert.That(Time.timeScale, Is.EqualTo(0f));

        // 波次再次完成也不能重复结算。
        handleWaveCompleted.Invoke(
            runManager,
            new object[] { int.MaxValue });

        MethodInfo takeDamage =
            playerControllerType.GetMethod(
                "TakeDamage",
                new[] { typeof(float) });

        // 胜利后玩家再死亡，也不能把结果覆盖成失败。
        takeDamage.Invoke(
            playerController,
            new object[] { 10000f });

        Assert.That(resultCount, Is.EqualTo(1));

        Assert.That(
            reportedResult.ToString(),
            Is.EqualTo("Victory"));

        onDisable.Invoke(runManager, null);

        gameEndedEvent.RemoveEventHandler(
            gameManager,
            resultHandler);
    }

    private void ConfigureSaveManager(
        Type runManagerType,
        Component runManager,
        Transform parent)
    {
        Type saveManagerType = ResolveComponentType("SaveManager");
        GameObject saveObject = new GameObject("SaveManager");
        saveObject.transform.SetParent(parent);
        Component saveManager = saveObject.AddComponent(saveManagerType);

        saveTestDirectory = Path.Combine(
            Application.temporaryCachePath,
            "GameManagerStateTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(saveTestDirectory);

        MethodInfo init = saveManagerType.GetMethod(
            "Init",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[]
            {
                ResolveComponentType("DataManager"),
                ResolveComponentType("InventoryManager"),
                typeof(string)
            },
            null);
        init.Invoke(saveManager, new object[] { null, null, saveTestDirectory });

        FieldInfo saveManagerField = runManagerType.GetField(
            "saveManager",
            BindingFlags.Instance | BindingFlags.NonPublic);
        saveManagerField.SetValue(runManager, saveManager);
    }

    [Test]
    public void VictoryPanelPrefab_HasScriptAndButtonReferences()
    {
        const string prefabPath =
            "Assets/Resources/Prefabs/Panel/GameResult/VictoryPanel.prefab";

        GameObject prefab =
            UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                prefabPath);

        Assert.That(
            prefab,
            Is.Not.Null,
            "没有找到 VictoryPanel Prefab。");

        Type gameResultPanelType =
            ResolveComponentType("GameResultPanel");

        Assert.That(gameResultPanelType, Is.Not.Null);

        Component gameResultPanel =
            prefab.GetComponent(gameResultPanelType);

        Assert.That(
            gameResultPanel,
            Is.Not.Null,
            "VictoryPanel 根对象没有挂载 GameResultPanel。");

        UnityEditor.SerializedObject serializedPanel =
            new UnityEditor.SerializedObject(gameResultPanel);

        UnityEditor.SerializedProperty restartButton =
            serializedPanel.FindProperty("restartButton");

        UnityEditor.SerializedProperty mainMenuButton =
            serializedPanel.FindProperty("mainMenuButton");

        Assert.That(
            restartButton,
            Is.Not.Null,
            "没有找到 restartButton 字段。");

        Assert.That(
            mainMenuButton,
            Is.Not.Null,
            "没有找到 mainMenuButton 字段。");

        Assert.That(
            restartButton.objectReferenceValue,
            Is.Not.Null,
            "VictoryPanel 没有绑定重新开始按钮。");

        Assert.That(
            mainMenuButton.objectReferenceValue,
            Is.Not.Null,
            "VictoryPanel 没有绑定返回主菜单按钮。");
    }
}
