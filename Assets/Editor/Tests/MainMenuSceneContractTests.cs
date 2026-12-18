using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuSceneContractTests
{
    private const string MainMenuScenePath =
        "Assets/Scenes/MainMenuScene.unity";

    private const string DemoScenePath =
        "Assets/Scenes/Scene_Demo.unity";

    private const string TestScenePath =
        "Assets/Scenes/TestScene.unity";

    [Test]
    public void MainMenuScene_HasGameRootCanvasEventSystemAndBindings()
    {
        Scene scene = LoadScene(
            MainMenuScenePath,
            out bool openedByTest);

        try
        {
            GameObject gameRoot =
                FindRoot(scene, "GameRootManager");

            GameObject canvas =
                FindRoot(scene, "Canvas");

            GameObject eventSystem =
                FindRoot(scene, "EventSystem");

            Assert.That(gameRoot, Is.Not.Null);
            Assert.That(canvas, Is.Not.Null);
            Assert.That(eventSystem, Is.Not.Null);

            Type gameRootType =
                ResolveComponentType("GameRoot");

            Type runManagerType =
                ResolveComponentType("RunManager");

            Assert.That(
                gameRoot.GetComponent(gameRootType),
                Is.Not.Null);

            Assert.That(
                FindComponent(scene, runManagerType),
                Is.Null);

            Assert.That(
                canvas.transform.Find("Background"),
                Is.Not.Null);

            Assert.That(
                canvas.transform.Find("Content/StartButton"),
                Is.Not.Null);

            Assert.That(
                canvas.transform.Find("Content/SettingsButton"),
                Is.Not.Null);

            Transform fadeOverlay =
                canvas.transform.Find("FadeOverlay");

            Assert.That(fadeOverlay, Is.Not.Null);

            Assert.That(
                fadeOverlay.GetSiblingIndex(),
                Is.EqualTo(canvas.transform.childCount - 1));

            Component controller = canvas.GetComponent(
                ResolveComponentType("MainMenuController"));

            Assert.That(controller, Is.Not.Null);

            using SerializedObject serializedController =
                new SerializedObject(controller);

            AssertObjectReference(
                serializedController,
                "startButton");

            AssertObjectReference(
                serializedController,
                "settingsButton");

            AssertObjectReference(
                serializedController,
                "fadeCanvasGroup");
        }
        finally
        {
            CloseScene(scene, openedByTest);
        }
    }

    [Test]
    public void TestScene_HasRootRunManagerAndNoGameRoot()
    {
        Scene scene = LoadScene(
            TestScenePath,
            out bool openedByTest);

        try
        {
            GameObject runManagerRoot =
                FindRoot(scene, "RunManager");

            Assert.That(
                runManagerRoot,
                Is.Not.Null,
                "TestScene 中没有找到 RunManager 根对象。");

            Type runManagerType =
                ResolveComponentType("RunManager");

            Type pauseControllerType =
                ResolveComponentType("PauseMenuController");

            Type gameplayInputControllerType =
                ResolveComponentType("GameplayInputController");

            Type gameResultUIControllerType =
                ResolveComponentType("GameResultUIController");

            Type gameRootType =
                ResolveComponentType("GameRoot");

            Component runManager =
                runManagerRoot.GetComponent(runManagerType);

            Assert.That(
                runManager,
                Is.Not.Null,
                "RunManager 根对象没有挂载 RunManager。");

            using SerializedObject serializedRunManager =
                new SerializedObject(runManager);

            AssertObjectReference(
                serializedRunManager,
                "playerController");

            AssertObjectReference(
                serializedRunManager,
                "enemySpawner");

            Assert.That(
                FindComponent(scene, pauseControllerType),
                Is.Not.Null,
                "TestScene 中没有 PauseMenuController。");

            Component gameplayInputController =
                FindComponent(
                    scene,
                    gameplayInputControllerType);

            Assert.That(
                gameplayInputController,
                Is.Not.Null,
                "TestScene 中没有 GameplayInputController。");

            Assert.That(
                FindComponent(scene, gameResultUIControllerType),
                Is.Not.Null,
                "TestScene 中没有 GameResultUIController。");

            Assert.That(
                FindComponent(scene, gameRootType),
                Is.Null,
                "GameRoot 应当由 MainMenuScene 持久化进入战斗场景。");

            using SerializedObject serializedInputController =
                new SerializedObject(gameplayInputController);

            AssertObjectReference(
                serializedInputController,
                "playerController");

            AssertObjectReference(
                serializedInputController,
                "playerWeaponController");

            AssertObjectReference(
                serializedInputController,
                "playerCameraFollow");
        }
        finally
        {
            CloseScene(scene, openedByTest);
        }
    }

    [Test]
    public void TestScene_HasNoMissingScripts()
    {
        Scene scene = LoadScene(
            TestScenePath,
            out bool openedByTest);

        try
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject);
                    if (missing > 0)
                    {
                        string path = AnimationUtility.CalculateTransformPath(node, null);
                        Assert.Fail($"TestScene 中的 {path} 有 {missing} 个缺失脚本。");
                    }
                }
            }
        }
        finally
        {
            CloseScene(scene, openedByTest);
        }
    }

    [Test]
    public void BuildSettings_HasMainMenuThenSceneDemoThenTestScene()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        string[] expectedPaths = { MainMenuScenePath, DemoScenePath, TestScenePath };

        Assert.That(scenes.Length, Is.EqualTo(expectedPaths.Length));

        for (int i = 0; i < expectedPaths.Length; i++)
        {
            Assert.That(
                scenes[i].path,
                Is.EqualTo(expectedPaths[i]),
                $"构建索引 {i} 的场景不符合预期。");
            Assert.That(
                scenes[i].enabled,
                Is.True,
                $"构建场景 {expectedPaths[i]} 未启用。");
        }
    }

    private static Scene LoadScene(
        string scenePath,
        out bool openedByTest)
    {
        Scene scene =
            SceneManager.GetSceneByPath(scenePath);

        openedByTest = !scene.isLoaded;

        return openedByTest
            ? EditorSceneManager.OpenScene(
                scenePath,
                OpenSceneMode.Additive)
            : scene;
    }

    private static GameObject FindRoot(
        Scene scene,
        string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == objectName)
            {
                return root;
            }
        }

        return null;
    }

    private static Component FindComponent(
        Scene scene,
        Type componentType)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Component[] components =
                root.GetComponentsInChildren<Component>(true);

            foreach (Component component in components)
            {
                if (componentType.IsInstanceOfType(component))
                {
                    return component;
                }
            }
        }

        return null;
    }

    private static Type ResolveComponentType(string typeName)
    {
        foreach (System.Reflection.Assembly assembly
                 in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name != "Assembly-CSharp")
            {
                continue;
            }

            Type type = assembly.GetType(typeName);

            Assert.That(
                type,
                Is.Not.Null,
                $"{typeName} 未成功编译。");

            return type;
        }

        Assert.Fail("Assembly-CSharp 尚未加载。");
        return null;
    }

    private static void AssertObjectReference(
        SerializedObject serializedObject,
        string propertyName)
    {
        SerializedProperty property =
            serializedObject.FindProperty(propertyName);

        Assert.That(
            property,
            Is.Not.Null,
            $"找不到字段：{propertyName}");

        Assert.That(
            property.objectReferenceValue,
            Is.Not.Null,
            $"{propertyName} 尚未绑定。");
    }

    private static void CloseScene(
        Scene scene,
        bool openedByTest)
    {
        if (openedByTest && scene.isLoaded)
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
