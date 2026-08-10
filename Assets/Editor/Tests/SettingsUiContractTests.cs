using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class SettingsUiContractTests
{
    private const string SettingsPrefabPath =
        "Assets/Resources/Prefabs/Panel/Settings/SettingsPanel.prefab";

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
        PropertyInfo cameraSensitivity = cameraType.GetProperty("MouseSensitivity");
        PropertyInfo cameraInvertY = cameraType.GetProperty("InvertY");

        Assert.That(cameraSensitivity, Is.Not.Null, "PlayerCameraFollow.MouseSensitivity 尚未公开。");
        Assert.That(cameraInvertY, Is.Not.Null, "PlayerCameraFollow.InvertY 尚未公开。");
        Assert.That(audioManagerType.GetProperty("Volume"), Is.Not.Null);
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
