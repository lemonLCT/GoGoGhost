using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuSceneContractTests
{
    private const string BootstrapScenePath =
        "Assets/Scenes/Bootstrap.unity";

    private const string MainMenuScenePath =
        "Assets/Scenes/MainMenuScene.unity";

    private const string MenuPrefabs = "Assets/Res/Prefabs/MainMenu/";

    private const string DemoScenePath =
        "Assets/Scenes/Scene_Demo.unity";

    private const string TestScenePath =
        "Assets/Scenes/TestScene.unity";

    [Test]
    public void Gameplay_DoesNotLookUpThePersistentRoot()
    {
        string[] scripts = Directory.GetFiles("Assets/Scripts/Client/Gameplay", "*.cs", SearchOption.AllDirectories);
        Assert.That(scripts, Is.Not.Empty);
        Assert.That(Array.FindAll(scripts, path => File.ReadAllText(path).Contains("GameRoot.Instance")), Is.Empty);
    }

    [Test]
    public void RuntimeSceneLoads_OnlyUseSceneFlow()
    {
        string[] scripts = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories);
        string[] loaders = Array.FindAll(scripts, path => File.ReadAllText(path).Contains("SceneManager.LoadScene"));
        Assert.That(Array.ConvertAll(loaders, path => path.Replace('\\', '/')),
            Is.EquivalentTo(new[] { "Assets/Scripts/Client/Flow/SceneFlow.cs" }));
    }

    [Test]
    public void Bootstrap_OwnsTheConfiguredGameRootAndStartupView()
    {
        Scene scene = LoadScene(BootstrapScenePath, out bool openedByTest);
        try
        {
            Component entry = FindComponent(scene, ResolveComponentType("Bootstrap"));
            Component gameRoot = FindComponent(scene, ResolveComponentType("GameRoot"));
            Assert.That(entry, Is.Not.Null);
            Assert.That(gameRoot, Is.Not.Null);
            Assert.That(gameRoot.transform.parent, Is.Null);
            Assert.That(entry.transform.root, Is.Not.EqualTo(gameRoot.transform));
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(gameRoot),
                Is.EqualTo("Assets/Resources/Prefabs/GameRootManager.prefab"));
            using var startup = new SerializedObject(entry);
            Assert.That(startup.FindProperty("gameRoot").objectReferenceValue, Is.EqualTo(gameRoot));
            AssertObjectReference(startup, "statusLabel");
            AssertObjectReference(startup, "progressFill");
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(entry.transform.Find("Background")),
                Is.EqualTo(MenuPrefabs + "MainMenuBackground.prefab"));

            using var root = new SerializedObject(gameRoot);
            foreach (string field in new[] { "gameManager", "dataManager", "inventoryManager", "saveManager", "settingsManager", "UIManager" })
            {
                AssertObjectReference(root, field);
                var manager = (Component)root.FindProperty(field).objectReferenceValue;
                Assert.That(manager.transform.root, Is.EqualTo(gameRoot.transform), field);
            }

            using var inventory = new SerializedObject(root.FindProperty("inventoryManager").objectReferenceValue);
            Assert.That(inventory.FindProperty("capacity").intValue, Is.EqualTo(40));
            using var data = new SerializedObject(root.FindProperty("dataManager").objectReferenceValue);
            AssertObjectReference(data, "itemDatabase");
            AssertObjectReference(data, "weaponCardDatabase");
            Assert.That(FindComponent(scene, ResolveComponentType("RunManager")), Is.Null);
        }
        finally
        {
            CloseScene(scene, openedByTest);
        }
    }

    [TestCase("dataManager")]
    [TestCase("itemDatabase")]
    [TestCase("weaponCardDatabase")]
    public void Startup_RejectsIncompleteBindingsBeforePublishingManagers(string field)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Resources/Prefabs/GameRootManager.prefab");
        GameObject instance = UnityEngine.Object.Instantiate(prefab);
        try
        {
            Component root = instance.GetComponent(ResolveComponentType("GameRoot"));
            Component target = field == "dataManager"
                ? root
                : instance.GetComponentInChildren(ResolveComponentType("DataManager"));
            using var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var method = root.GetType().GetMethod("InitManagers",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => method.Invoke(root, null));
            Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(root.GetType().GetProperty("Instance").GetValue(null), Is.Null);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }

    [Test]
    public void MainMenuScene_HasCanvasEventSystemAndBindingsWithoutGameRoot()
    {
        Scene scene = LoadScene(
            MainMenuScenePath,
            out bool openedByTest);

        try
        {
            GameObject canvas =
                FindRoot(scene, "Canvas");

            GameObject eventSystem =
                FindRoot(scene, "EventSystem");

            Assert.That(canvas, Is.Not.Null);
            Assert.That(eventSystem, Is.Not.Null);
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(canvas),
                Is.EqualTo(MenuPrefabs + "MainMenu.prefab"));
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(canvas.transform.Find("Background")),
                Is.EqualTo(MenuPrefabs + "MainMenuBackground.prefab"));
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(canvas.transform.Find("Content")),
                Is.EqualTo(MenuPrefabs + "MainMenuContent.prefab"));

            Type gameRootType =
                ResolveComponentType("GameRoot");

            Type runManagerType =
                ResolveComponentType("RunManager");

            Assert.That(
                FindComponent(scene, gameRootType),
                Is.Null);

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
            AssertObjectReference(serializedController, "versionText");
        }
        finally
        {
            CloseScene(scene, openedByTest);
        }
    }

    [TestCase(1920, 1080)]
    [TestCase(1024, 768)]
    [TestCase(1280, 800)]
    [TestCase(2560, 1080)]
    [TestCase(3840, 1080)]
    [TestCase(1080, 1920)]
    public void MainMenu_CoversScreenAndKeepsControlsAligned(int width, int height)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MenuPrefabs + "MainMenu.prefab");
        Assert.That(prefab, Is.Not.Null);
        var menu = UnityEngine.Object.Instantiate(prefab);
        try
        {
            // 用实际 CanvasScaler 参数还原各分辨率下的 UI 尺寸，避免改动编辑器 Game View。
            var scaler = menu.GetComponent<CanvasScaler>();
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.screenMatchMode, Is.EqualTo(CanvasScaler.ScreenMatchMode.MatchWidthOrHeight));
            var reference = scaler.referenceResolution;
            float scale = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(width / reference.x, 2f),
                Mathf.Log(height / reference.y, 2f), scaler.matchWidthOrHeight));
            menu.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var root = (RectTransform)menu.transform;
            root.localScale = Vector3.one;
            root.sizeDelta = new Vector2(width, height) / scale;
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            Canvas.ForceUpdateCanvases();

            Rect Bounds(string path)
            {
                var rect = (RectTransform)root.Find(path);
                Vector3[] corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                Vector2 min = root.InverseTransformPoint(corners[0]);
                Vector2 max = root.InverseTransformPoint(corners[2]);
                return new Rect(min, max - min);
            }

            var environment = root.Find("Background/Environment").GetComponent<Image>();
            Rect background = Bounds("Background/Environment");
            Assert.That(background.width / background.height,
                Is.EqualTo(environment.sprite.rect.width / environment.sprite.rect.height).Within(0.002f));
            Assert.That(background.xMin, Is.LessThanOrEqualTo(root.rect.xMin + 0.1f));
            Assert.That(background.yMin, Is.LessThanOrEqualTo(root.rect.yMin + 0.1f));
            Assert.That(background.xMax, Is.GreaterThanOrEqualTo(root.rect.xMax - 0.1f));
            Assert.That(background.yMax, Is.GreaterThanOrEqualTo(root.rect.yMax - 0.1f));
            Assert.That(root.Find("Background/Logo").GetComponent<Image>().preserveAspect, Is.True);
            Assert.That(root.Find("VersionText").GetComponent<Graphic>().raycastTarget, Is.False);

            Rect logo = Bounds("Background/Logo");
            Rect start = Bounds("Content/StartButton");
            Rect settings = Bounds("Content/SettingsButton");
            Rect arrow = Bounds("Content/StartButton/Arrow");
            foreach (Rect target in new[] { logo, start, settings, arrow, Bounds("VersionText") })
            {
                Assert.That(root.rect.Contains(target.min) && root.rect.Contains(target.max), Is.True, target.ToString());
            }
            Assert.That(start.center.x, Is.EqualTo(settings.center.x).Within(0.1f));
            Assert.That(start.yMin, Is.GreaterThan(settings.yMax));
            Assert.That(logo.yMin, Is.GreaterThan(start.yMax));
            Assert.That(start.center.y, Is.EqualTo(arrow.center.y).Within(0.1f));
            Assert.That(start.xMin - arrow.center.x, Is.EqualTo(19f).Within(0.1f));

            Type focus = ResolveComponentType("MainMenuButtonFocus");
            var hover = (IPointerEnterHandler)root.Find("Content/SettingsButton").GetComponent(focus);
            hover.OnPointerEnter(null);
            Rect moved = Bounds("Content/SettingsButton/Arrow");
            Assert.That(moved.center.y, Is.EqualTo(settings.center.y).Within(0.1f));
            Assert.That(moved.center.x, Is.EqualTo(arrow.center.x).Within(0.1f));
            var select = (ISelectHandler)root.Find("Content/StartButton").GetComponent(focus);
            select.OnSelect(null);
            Assert.That(Bounds("Content/StartButton/Arrow").center, Is.EqualTo(arrow.center));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(menu);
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
                "GameRoot 应当由 Bootstrap 持久化进入战斗场景。");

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
    public void BuildSettings_StartsAtBootstrapThenMenuDemoAndTestScene()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        string[] expectedPaths = { BootstrapScenePath, MainMenuScenePath, DemoScenePath, TestScenePath };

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

    private static Type ResolveComponentType(string typeName) => RuntimeTestTypes.Require(typeName);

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
