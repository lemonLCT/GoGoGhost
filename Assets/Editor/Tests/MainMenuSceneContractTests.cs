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
                canvas.transform.Find("Content/GameTitle"),
                Is.Not.Null);

            Assert.That(
                canvas.transform.Find("Content/StartButton"),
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

            Assert.That(runManagerRoot, Is.Not.Null);

            Type runManagerType =
                ResolveComponentType("RunManager");

            Type pauseControllerType =
                ResolveComponentType("PauseMenuController");

            Type gameRootType =
                ResolveComponentType("GameRoot");

            Assert.That(
                runManagerRoot.GetComponent(runManagerType),
                Is.Not.Null);

            Component pauseController =
                runManagerRoot.GetComponent(pauseControllerType);

            Assert.That(pauseController, Is.Not.Null);

            Assert.That(
                FindComponent(scene, gameRootType),
                Is.Null);

            using SerializedObject serializedPauseController =
                new SerializedObject(pauseController);

            AssertObjectReference(
                serializedPauseController,
                "playerController");

            AssertObjectReference(
                serializedPauseController,
                "playerWeaponController");

            AssertObjectReference(
                serializedPauseController,
                "playerCameraFollow");
        }
        finally
        {
            CloseScene(scene, openedByTest);
        }
    }

    [Test]
    public void BuildSettings_HasMainMenuThenTestScene()
    {
        EditorBuildSettingsScene[] scenes =
            EditorBuildSettings.scenes;

        Assert.That(scenes.Length, Is.EqualTo(2));

        Assert.That(scenes[0].enabled, Is.True);
        Assert.That(
            scenes[0].path,
            Is.EqualTo(MainMenuScenePath));

        Assert.That(scenes[1].enabled, Is.True);
        Assert.That(
            scenes[1].path,
            Is.EqualTo(TestScenePath));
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