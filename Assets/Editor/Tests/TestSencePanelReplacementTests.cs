using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TestSencePanelReplacementTests
{
    private const string TestScenePath = "Assets/Scenes/TestSence.unity";

    [Test]
    public void PlayerPanelRoot_UsesNewPanelOnly()
    {
        Scene testScene = LoadTestScene(out bool openedByTest);

        try
        {
            GameObject panelRoot = FindPlayerPanel(testScene);

            Assert.That(panelRoot, Is.Not.Null);
            Assert.That(panelRoot.GetComponent(ResolveComponentType("Panel")), Is.Not.Null);
            Assert.That(panelRoot.GetComponent(ResolveComponentType("PlayerPanel")), Is.Null);
            Assert.That(panelRoot.GetComponent(ResolveComponentType("PlayerHealthHudController")), Is.Null);
        }
        finally
        {
            CloseTestScene(testScene, openedByTest);
        }
    }

    [Test]
    public void NewPanel_HasRequiredHealthAndWeaponBindings()
    {
        Scene testScene = LoadTestScene(out bool openedByTest);

        try
        {
            GameObject panelRoot = FindPlayerPanel(testScene);
            Component panel = panelRoot != null
                ? panelRoot.GetComponent(ResolveComponentType("Panel"))
                : null;

            Assert.That(panel, Is.Not.Null);

            using SerializedObject serializedPanel = new SerializedObject(panel);
            AssertObjectReference(serializedPanel, "weaponIcon");
            AssertObjectReference(serializedPanel, "currentAmmoText");
            AssertObjectReference(serializedPanel, "maxAmmoText");
            AssertObjectReference(serializedPanel, "healthSlider");
            AssertObjectReference(serializedPanel, "healthText");

            SerializedProperty ammoPips = serializedPanel.FindProperty("ammoPips");
            Assert.That(ammoPips, Is.Not.Null);
            Assert.That(ammoPips.arraySize, Is.EqualTo(5));
            for (int i = 0; i < ammoPips.arraySize; i++)
            {
                Assert.That(ammoPips.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null);
            }
        }
        finally
        {
            CloseTestScene(testScene, openedByTest);
        }
    }

    private static void AssertObjectReference(SerializedObject serializedPanel, string propertyName)
    {
        SerializedProperty property = serializedPanel.FindProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"{propertyName} serialized property is missing.");
        Assert.That(property.objectReferenceValue, Is.Not.Null, $"{propertyName} is not bound.");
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
            Assert.That(type, Is.Not.Null, $"{typeName} is missing from Assembly-CSharp.");
            return type;
        }

        Assert.Fail("Assembly-CSharp is not loaded.");
        return null;
    }

    private static Scene LoadTestScene(out bool openedByTest)
    {
        Scene testScene = SceneManager.GetSceneByPath(TestScenePath);
        openedByTest = !testScene.isLoaded;
        return openedByTest
            ? EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Additive)
            : testScene;
    }

    private static GameObject FindPlayerPanel(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Canvas")
            {
                Transform panelTransform = root.transform.Find("PlayerPanel");
                return panelTransform != null ? panelTransform.gameObject : null;
            }
        }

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
