using System;
using System.Collections;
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
    public void SettingsPanel_DeclaresModalCloseContract()
    {
        Type panelType = RequireType("SettingsPanel");

        EventInfo closedEvent = panelType.GetEvent(
            "Closed",
            BindingFlags.Instance | BindingFlags.Public);
        MethodInfo update = panelType.GetMethod(
            "Update",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        MethodInfo closeSettingsPanel = panelType.GetMethod(
            "CloseSettingsPanel",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(closedEvent, Is.Not.Null, "SettingsPanel 必须在关闭时通知来源面板。");
        Assert.That(closedEvent.EventHandlerType, Is.EqualTo(typeof(Action)));
        Assert.That(update, Is.Not.Null, "SettingsPanel 必须自行处理 Esc。");
        Assert.That(closeSettingsPanel, Is.Not.Null, "应用、取消和 Esc 必须共用同一关闭入口。");
    }

    [Test]
    public void ModalInputBoundary_TracksCloseFrameAndBlocksPauseToggle()
    {
        Type uiManagerType = RequireType("UIManager");
        Type pauseMenuControllerType = RequireType("PauseMenuController");
        Type playerPanelType = RequireType("PlayerPanel");

        MethodInfo isPanelOpen = uiManagerType.GetMethod(
            "IsPanelOpen",
            BindingFlags.Instance | BindingFlags.Public);
        MethodInfo wasPanelClosedThisFrame = uiManagerType.GetMethod(
            "WasPanelClosedThisFrame",
            BindingFlags.Instance | BindingFlags.Public);
        MethodInfo isSettingsInputCaptured = pauseMenuControllerType.GetMethod(
            "IsSettingsInputCaptured",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(isPanelOpen, Is.Not.Null, "UIManager 必须能判断设置面板是否正在显示。");
        Assert.That(wasPanelClosedThisFrame, Is.Not.Null, "UIManager 必须记录面板关闭帧，避免 Esc 穿透。");
        Assert.That(isSettingsInputCaptured, Is.Not.Null, "PauseMenuController 必须让设置面板优先处理 Esc。");

        GameObject canvasObject = new GameObject(
            "SettingsUiTest_Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        GameObject managerObject = new GameObject("SettingsUiTest_UIManager");
        Component uiManager = managerObject.AddComponent(uiManagerType);
        FieldInfo uiRootField = uiManagerType.GetField(
            "uiRoot",
            BindingFlags.Instance | BindingFlags.NonPublic);
        uiRootField.SetValue(uiManager, canvasObject.transform);
        uiManagerType.GetMethod("Init", BindingFlags.Instance | BindingFlags.Public)
            .Invoke(uiManager, new[] { RuntimeTestTypes.CreatePanelPaths() });

        GameObject settingsObject = new GameObject("SettingsUiTest_SettingsPanelProxy");
        Component settingsPanelProxy = settingsObject.AddComponent(playerPanelType);
        IDictionary panels = (IDictionary)uiManagerType.GetField(
                "panelDict",
                BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(uiManager);
        panels.Add("SettingsPanel", settingsPanelProxy);

        GameObject controllerObject = new GameObject("SettingsUiTest_PauseMenuController");
        controllerObject.SetActive(false);
        Component pauseMenuController = controllerObject.AddComponent(pauseMenuControllerType);
        pauseMenuControllerType.GetField(
                "uiManager",
                BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(pauseMenuController, uiManager);

        Assert.That(isPanelOpen.Invoke(uiManager, new object[] { "SettingsPanel" }), Is.True);
        Assert.That(wasPanelClosedThisFrame.Invoke(uiManager, new object[] { "SettingsPanel" }), Is.False);
        Assert.That(isSettingsInputCaptured.Invoke(pauseMenuController, null), Is.True);

        bool closeSucceeded = (bool)uiManagerType.GetMethod(
                "ClosePanel",
                BindingFlags.Instance | BindingFlags.Public)
            .Invoke(uiManager, new object[] { "SettingsPanel" });

        Assert.That(closeSucceeded, Is.True);
        Assert.That(isPanelOpen.Invoke(uiManager, new object[] { "SettingsPanel" }), Is.False);
        Assert.That(wasPanelClosedThisFrame.Invoke(uiManager, new object[] { "SettingsPanel" }), Is.True);
        Assert.That(isSettingsInputCaptured.Invoke(pauseMenuController, null), Is.True);
    }

    [Test]
    public void PausePanel_CanDisableAndRestoreUnderlyingActions()
    {
        Type pausePanelType = RequireType("PausePanel");
        GameObject prefab = Resources.Load<GameObject>("Prefabs/Panel/Pause/PausePanel");
        Assert.That(prefab, Is.Not.Null);

        GameObject instance = UnityEngine.Object.Instantiate(prefab);
        instance.name = "SettingsUiTest_PausePanel";
        Component pausePanel = instance.GetComponent(pausePanelType);
        MethodInfo setInteractionEnabled = pausePanelType.GetMethod(
            "SetInteractionEnabled",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(setInteractionEnabled, Is.Not.Null, "设置面板打开时必须锁定暂停页的全部操作。");

        Button continueButton = ReadPrivateField<Button>(pausePanel, "continueButton");
        Button settingsButton = ReadPrivateField<Button>(pausePanel, "settingsButton");
        Button saveAndReturnButton = ReadPrivateField<Button>(pausePanel, "saveAndReturnButton");

        setInteractionEnabled.Invoke(pausePanel, new object[] { false });
        Assert.That(continueButton.interactable, Is.False);
        Assert.That(settingsButton.interactable, Is.False);
        Assert.That(saveAndReturnButton.interactable, Is.False);

        setInteractionEnabled.Invoke(pausePanel, new object[] { true });
        Assert.That(continueButton.interactable, Is.True);
        Assert.That(settingsButton.interactable, Is.True);
        Assert.That(saveAndReturnButton.interactable, Is.True);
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
        Type musicSettings = RequireType("IMusicSettings");
        Assert.That(musicSettings.IsInterface && musicSettings.IsAssignableFrom(settingsManagerType), Is.True);
        AssertPublicInit(audioManagerType, musicSettings);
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

        InvokeInit(audioManager, settingsManager, RequireType("IMusicSettings"));
        InvokeApply(settingsManager, 0.3f, 3f, false);

        Assert.That(ReadProperty<float>(audioManager, "Volume"), Is.EqualTo(0.3f).Within(0.0001f));
        Assert.That(audioObject.GetComponent<AudioSource>().volume, Is.EqualTo(0.3f).Within(0.0001f));
    }

    [Test]
    public void AudioManager_RebindOnlyListensToCurrentSettings()
    {
        Component first = CreateSettingsManager();
        Component second = CreateSettingsManager();
        InvokeApply(second, 0.4f, 2f, false);
        Type contract = RequireType("IMusicSettings");
        Component audio = new GameObject("SettingsUiTest_Rebind").AddComponent(RequireType("AudioManager"));

        InvokeInit(audio, first, contract);
        InvokeInit(audio, second, contract);
        InvokeApply(first, 0.8f, 2f, false);
        Assert.That(ReadProperty<float>(audio, "Volume"), Is.EqualTo(0.4f).Within(0.0001f));

        InvokeApply(second, 0.2f, 2f, false);
        Assert.That(ReadProperty<AudioSource>(audio, "MusicSource").volume, Is.EqualTo(0.2f).Within(0.0001f));
    }

    [Test]
    public void PlayerCameraFollow_RebindOnlyListensToCurrentSettings()
    {
        Component first = CreateSettingsManager();
        Component second = CreateSettingsManager();
        InvokeApply(second, 0.5f, 2f, false);
        Component camera = new GameObject("SettingsUiTest_RebindCamera").AddComponent(RequireType("PlayerCameraFollow"));

        InvokeInit(camera, first, first.GetType());
        InvokeInit(camera, second, second.GetType());
        InvokeApply(first, 0.8f, 4f, true);
        Assert.That(ReadProperty<float>(camera, "MouseSensitivity"), Is.EqualTo(2f));
        Assert.That(ReadProperty<bool>(camera, "InvertY"), Is.False);
        InvokeApply(second, 0.3f, 3f, true);
        Assert.That(ReadProperty<float>(camera, "MouseSensitivity"), Is.EqualTo(3f));
        Assert.That(ReadProperty<bool>(camera, "InvertY"), Is.True);
    }

    [Test]
    public void PlayerCameraFollow_WhenSettingsApplied_UpdatesLookSettings()
    {
        Component settingsManager = CreateSettingsManager();
        Type cameraType = RequireType("PlayerCameraFollow");
        GameObject cameraObject = new GameObject("SettingsUiTest_Camera");
        Component camera = cameraObject.AddComponent(cameraType);

        InvokeInit(camera, settingsManager, settingsManager.GetType());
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

    private static void InvokeInit(Component consumer, Component settingsManager, Type contract)
    {
        MethodInfo init = consumer.GetType().GetMethod(
            "Init",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { contract },
            null);
        Assert.That(init, Is.Not.Null, $"{consumer.GetType().Name}.Init({contract.Name}) 尚未实现。");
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

    private static T ReadPrivateField<T>(Component component, string fieldName) where T : class
    {
        FieldInfo field = component.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null);
        T value = field.GetValue(component) as T;
        Assert.That(value, Is.Not.Null, $"{fieldName} 尚未在 Inspector 中绑定。");
        return value;
    }

    private static void AssertPublicInit(Type consumerType, Type settingsManagerType)
    {
        MethodInfo init = consumerType.GetMethod(
            "Init",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { settingsManagerType },
            null);
        Assert.That(init, Is.Not.Null, $"{consumerType.Name}.Init({settingsManagerType.Name}) 尚未实现。");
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
