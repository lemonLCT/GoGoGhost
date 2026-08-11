using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class SettingsUiContractTests
{
    private const string SettingsPrefabPath =
        "Assets/Resources/Prefabs/Panel/Settings/SettingsPanel.prefab";

    private string testDirectory;

    [SetUp]
    public void SetUp()
    {
        testDirectory = Path.Combine(
            Path.GetTempPath(),
            "GoGoGhostSettingsUiTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        GameObject[] roots = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] != null && roots[i].name.StartsWith("SettingsUiTest", StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(roots[i]);
            }
        }

        if (Directory.Exists(testDirectory))
        {
            Directory.Delete(testDirectory, true);
        }
    }

    [Test]
    public void SettingsPanel_DeclaresRequiredControls()
    {
        Type panelType = RequireType("SettingsPanel");
        Type basePanelType = RequireType("BasePanel");

        Assert.That(basePanelType.IsAssignableFrom(panelType), Is.True);
        AssertFieldType(panelType, "musicVolumeSlider", typeof(Slider));
        AssertFieldType(panelType, "mouseSensitivitySlider", typeof(Slider));
        AssertFieldType(panelType, "invertYToggle", typeof(Toggle));
        AssertFieldType(panelType, "applyButton", typeof(Button));
        AssertFieldType(panelType, "cancelButton", typeof(Button));
    }

    [Test]
    public void SettingsPanelPrefab_HasScriptAndCompleteBindings()
    {
        Type panelType = RequireType("SettingsPanel");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefabPath);

        Assert.That(prefab, Is.Not.Null, $"缺少设置面板 Prefab：{SettingsPrefabPath}");
        Component panel = prefab.GetComponent(panelType);
        Assert.That(panel, Is.Not.Null, "设置面板 Prefab 缺少 SettingsPanel 组件。");

        AssertFieldAssigned(panel, "musicVolumeSlider");
        AssertFieldAssigned(panel, "mouseSensitivitySlider");
        AssertFieldAssigned(panel, "invertYToggle");
        AssertFieldAssigned(panel, "applyButton");
        AssertFieldAssigned(panel, "cancelButton");
    }

    [Test]
    public void ExistingUiEntrypoints_ExposeSettingsButtons()
    {
        Type mainMenuControllerType = RequireType("MainMenuController");
        Type pausePanelType = RequireType("PausePanel");
        Type uiConstType = RequireType("UIConst");

        AssertFieldType(mainMenuControllerType, "settingsButton", typeof(Button));
        AssertFieldType(pausePanelType, "settingsButton", typeof(Button));

        FieldInfo settingsPanelKey = uiConstType.GetField(
            "SettingsPanel",
            BindingFlags.Static | BindingFlags.Public);

        Assert.That(settingsPanelKey, Is.Not.Null, "UIConst.SettingsPanel 尚未声明。");
        Assert.That(settingsPanelKey.GetRawConstantValue(), Is.EqualTo("SettingsPanel"));
    }

    [Test]
    public void RuntimeSettingsConsumers_ExposeCurrentAppliedValues()
    {
        Type cameraType = RequireType("PlayerCameraFollow");
        Type audioManagerType = RequireType("AudioManager");
        Type settingsManagerType = RequireType("SettingsManager");
        PropertyInfo cameraSensitivity = cameraType.GetProperty("MouseSensitivity");
        PropertyInfo cameraInvertY = cameraType.GetProperty("InvertY");

        Assert.That(cameraSensitivity, Is.Not.Null, "PlayerCameraFollow.MouseSensitivity 尚未公开。");
        Assert.That(cameraInvertY, Is.Not.Null, "PlayerCameraFollow.InvertY 尚未公开。");
        Assert.That(audioManagerType.GetProperty("Volume"), Is.Not.Null);
        AssertPublicInit(audioManagerType, settingsManagerType);
        AssertPublicInit(cameraType, settingsManagerType);
    }

    [Test]
    public void GameRoot_ExposesSettingsManager()
    {
        Type gameRootType = RequireType("GameRoot");
        Type settingsManagerType = RequireType("SettingsManager");

        AssertFieldType(gameRootType, "settingsManager", settingsManagerType);

        PropertyInfo settingsProperty = gameRootType.GetProperty(
            "Settings",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.That(settingsProperty, Is.Not.Null, "GameRoot.Settings 尚未公开。");
        Assert.That(settingsProperty.PropertyType, Is.EqualTo(settingsManagerType));
    }

    [Test]
    public void AudioManager_WhenSettingsApplied_UpdatesSourceVolume()
    {
        Component settingsManager = CreateSettingsManager();
        Type audioManagerType = RequireType("AudioManager");
        GameObject audioObject = new GameObject("SettingsUiTest_AudioManager");
        Component audioManager = audioObject.AddComponent(audioManagerType);

        InvokeInit(audioManager, settingsManager);
        InvokeApply(settingsManager, 0.3f, 3f, false);

        Assert.That(ReadProperty<float>(audioManager, "Volume"), Is.EqualTo(0.3f).Within(0.0001f));
        Assert.That(audioObject.GetComponent<AudioSource>().volume, Is.EqualTo(0.3f).Within(0.0001f));
    }

    [Test]
    public void PlayerCameraFollow_WhenSettingsApplied_UpdatesLookSettings()
    {
        Component settingsManager = CreateSettingsManager();
        Type cameraType = RequireType("PlayerCameraFollow");
        GameObject cameraObject = new GameObject("SettingsUiTest_Camera");
        Component camera = cameraObject.AddComponent(cameraType);

        InvokeInit(camera, settingsManager);
        InvokeApply(settingsManager, 0.5f, 4.25f, true);

        Assert.That(ReadProperty<float>(camera, "MouseSensitivity"), Is.EqualTo(4.25f).Within(0.0001f));
        Assert.That(ReadProperty<bool>(camera, "InvertY"), Is.True);
    }

    private Component CreateSettingsManager()
    {
        Type saveManagerType = RequireType("SaveManager");
        Type dataManagerType = RequireType("DataManager");
        Type inventoryManagerType = RequireType("InventoryManager");
        Type settingsManagerType = RequireType("SettingsManager");

        GameObject saveObject = new GameObject("SettingsUiTest_SaveManager");
        Component saveManager = saveObject.AddComponent(saveManagerType);
        MethodInfo saveInit = saveManagerType.GetMethod(
            "Init",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { dataManagerType, inventoryManagerType, typeof(string) },
            null);
        Assert.That(saveInit, Is.Not.Null);
        saveInit.Invoke(saveManager, new object[] { null, null, testDirectory });

        GameObject settingsObject = new GameObject("SettingsUiTest_SettingsManager");
        Component settingsManager = settingsObject.AddComponent(settingsManagerType);
        MethodInfo settingsInit = settingsManagerType.GetMethod(
            "Init",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { saveManagerType },
            null);
        Assert.That(settingsInit, Is.Not.Null);
        settingsInit.Invoke(settingsManager, new object[] { saveManager });
        return settingsManager;
    }

    private static void InvokeInit(Component consumer, Component settingsManager)
    {
        MethodInfo init = consumer.GetType().GetMethod(
            "Init",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { settingsManager.GetType() },
            null);
        Assert.That(init, Is.Not.Null, $"{consumer.GetType().Name}.Init(SettingsManager) 尚未实现。");
        init.Invoke(consumer, new object[] { settingsManager });
    }

    private static void InvokeApply(
        Component settingsManager,
        float musicVolume,
        float mouseSensitivity,
        bool invertY)
    {
        MethodInfo apply = settingsManager.GetType().GetMethod(
            "Apply",
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(apply, Is.Not.Null);
        apply.Invoke(settingsManager, new object[] { musicVolume, mouseSensitivity, invertY });
    }

    private static T ReadProperty<T>(Component component, string propertyName)
    {
        PropertyInfo property = component.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null);
        return (T)property.GetValue(component);
    }

    private static void AssertPublicInit(Type consumerType, Type settingsManagerType)
    {
        MethodInfo init = consumerType.GetMethod(
            "Init",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { settingsManagerType },
            null);
        Assert.That(init, Is.Not.Null, $"{consumerType.Name}.Init(SettingsManager) 尚未实现。");
    }

    private static void AssertFieldType(Type ownerType, string fieldName, Type expectedType)
    {
        FieldInfo field = ownerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{ownerType.Name}.{fieldName} 尚未声明。");
        Assert.That(field.FieldType, Is.EqualTo(expectedType));
    }

    private static void AssertFieldAssigned(Component component, string fieldName)
    {
        FieldInfo field = component.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(field, Is.Not.Null);
        Assert.That(field.GetValue(component), Is.Not.Null, $"{fieldName} 尚未在 Inspector 中绑定。");
    }

    private static Type RequireType(string typeName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(typeName);
            if (type != null)
            {
                return type;
            }
        }

        Assert.Fail($"{typeName} 尚未实现。");
        return null;
    }
}
