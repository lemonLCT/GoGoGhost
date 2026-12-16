using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PowerTestSceneContractTests
{
    private const string TestScenePath = "Assets/Scenes/TestScene.unity";
    private const string UpgradePanelPrefabPath = "Assets/Resources/Prefabs/Panel/PowerUpgrade/PowerUpgradePanel.prefab";

    [Test]
    public void TestScene_ConfiguresPlayerProgressionAndEnemyExperience()
    {
        Scene testScene = LoadTestScene(out bool openedByTest);

        try
        {
            GameObject player = FindRoot(testScene, "Player");
            GameObject enemySpawner = FindRoot(testScene, "EnemySpawner");

            Assert.That(player, Is.Not.Null);
            Assert.That(player.GetComponent(ResolveComponentType("Power")), Is.Not.Null);
            Assert.That(enemySpawner, Is.Not.Null);

            Component spawner = enemySpawner.GetComponent(ResolveComponentType("EnemySpawner"));
            using SerializedObject serializedSpawner = new SerializedObject(spawner);
            SerializedProperty experiencePerEnemy = serializedSpawner.FindProperty("experiencePerEnemy");
            Assert.That(experiencePerEnemy, Is.Not.Null);
            Assert.That(experiencePerEnemy.floatValue, Is.EqualTo(10f));
        }
        finally
        {
            CloseTestScene(testScene, openedByTest);
        }
    }

    [Test]
    public void TestScene_HasBoundProgressHudAndUiManagedThreeChoiceView()
    {
        Scene testScene = LoadTestScene(out bool openedByTest);

        try
        {
            GameObject canvas = FindRoot(testScene, "Canvas");
            Assert.That(canvas, Is.Not.Null, "TestScene 缺少 Canvas。\n");

            Component hud = canvas.GetComponentInChildren(
                ResolveComponentType("PowerProgressHud"),
                true);
            Assert.That(hud, Is.Not.Null, "TestScene 缺少 PowerProgressHud 组件。\n");
            AssertBoundReferences(hud, "power", "levelText", "experienceSlider");

            Assert.That(FindDescendant(canvas.transform, "PowerUpgradeController"), Is.Null);

            GameObject runManager = FindRoot(testScene, "RunManager");
            Assert.That(runManager, Is.Not.Null, "TestScene 缺少 RunManager。\n");
            Assert.That(
                runManager.GetComponent(ResolveComponentType("PowerUpgradeMenuController")),
                Is.Not.Null,
                "RunManager 缺少 PowerUpgradeMenuController。\n");

            GameObject panelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UpgradePanelPrefabPath);
            Assert.That(panelPrefab, Is.Not.Null, $"缺少升级面板 Prefab：{UpgradePanelPrefabPath}\n");

            Type panelType = ResolveComponentType("PowerUpgradePanel");
            Type basePanelType = ResolveComponentType("BasePanel");
            Component panel = panelPrefab.GetComponent(panelType);
            Assert.That(panel, Is.Not.Null, "升级面板 Prefab 根对象缺少 PowerUpgradePanel。\n");
            Assert.That(basePanelType.IsAssignableFrom(panelType), Is.True);
            AssertBoundReferences(panel, "panelRoot");

            using SerializedObject serializedPanel = new SerializedObject(panel);
            SerializedProperty findPowerOnAwake = serializedPanel.FindProperty("findPowerOnAwake");
            Assert.That(findPowerOnAwake, Is.Not.Null, "PowerUpgradePanel 缺少 findPowerOnAwake 字段。\n");
            Assert.That(findPowerOnAwake.boolValue, Is.True);

            SerializedProperty bindings = serializedPanel.FindProperty("optionBindings");
            Assert.That(bindings, Is.Not.Null, "PowerUpgradePanel 缺少 optionBindings 字段。\n");
            Assert.That(bindings.arraySize, Is.EqualTo(3));
            for (int i = 0; i < bindings.arraySize; i++)
            {
                SerializedProperty binding = bindings.GetArrayElementAtIndex(i);
                Assert.That(binding.FindPropertyRelative("root").objectReferenceValue, Is.Not.Null);
                Assert.That(binding.FindPropertyRelative("button").objectReferenceValue, Is.Not.Null);
                Assert.That(binding.FindPropertyRelative("titleText").objectReferenceValue, Is.Not.Null);
                Assert.That(binding.FindPropertyRelative("descriptionText").objectReferenceValue, Is.Not.Null);
            }
        }
        finally
        {
            CloseTestScene(testScene, openedByTest);
        }
    }

    private static void AssertBoundReferences(Component component, params string[] propertyNames)
    {
        using SerializedObject serializedObject = new SerializedObject(component);
        for (int i = 0; i < propertyNames.Length; i++)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyNames[i]);
            Assert.That(property, Is.Not.Null, $"{propertyNames[i]} 字段不存在。");
            Assert.That(property.objectReferenceValue, Is.Not.Null, $"{propertyNames[i]} 尚未绑定。");
        }
    }

    private static Scene LoadTestScene(out bool openedByTest)
    {
        Scene testScene = SceneManager.GetSceneByPath(TestScenePath);
        openedByTest = !testScene.isLoaded;
        return openedByTest
            ? EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Additive)
            : testScene;
    }

    private static GameObject FindRoot(Scene scene, string objectName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == objectName)
            {
                return roots[i];
            }
        }

        return null;
    }

    private static Transform FindDescendant(Transform root, string objectName)
    {
        Transform[] descendants = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            if (descendants[i].name == objectName)
            {
                return descendants[i];
            }
        }

        return null;
    }

    private static Type ResolveComponentType(string typeName)
    {
        foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name != "Assembly-CSharp")
            {
                continue;
            }

            Type type = assembly.GetType(typeName);
            Assert.That(type, Is.Not.Null, $"Assembly-CSharp 中缺少 {typeName}。");
            return type;
        }

        Assert.Fail("Assembly-CSharp 未加载。");
        return null;
    }

    private static void CloseTestScene(Scene scene, bool openedByTest)
    {
        if (openedByTest && scene.isLoaded)
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
