using UnityEngine;
using System;
using System.Reflection;
using NUnit.Framework;
public class GameManagerStateTests : MonoBehaviour
{
    
    private GameObject gameManagerObject;


    [TearDown]
    public void TearDown()
    {
        
        if(gameManagerObject != null)
        {
            DestroyImmediate(gameManagerObject);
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
}
