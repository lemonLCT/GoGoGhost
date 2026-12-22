using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class PowerUiTests
{
    [Test]
    public void PowerProgressHud_UsesEventDrivenBindingsWithoutUpdatePolling()
    {
        Type hudType = ResolveType("PowerProgressHud");

        Assert.That(FindField(hudType, "power"), Is.Not.Null);
        Assert.That(FindField(hudType, "levelText"), Is.Not.Null);
        Assert.That(FindField(hudType, "experienceSlider"), Is.Not.Null);
        Assert.That(
            hudType.GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly),
            Is.Null);
    }

    [Test]
    public void PowerUpgradePanel_CanResolveTestSceneBindingsWithoutUpdatePolling()
    {
        Type panelType = ResolveType("PowerUpgradePanel");

        Assert.That(
            panelType.GetMethod("ResolveBindings", BindingFlags.Instance | BindingFlags.NonPublic),
            Is.Not.Null);
        Assert.That(
            panelType.GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly),
            Is.Null);
    }

    [Test]
    public void PowerUpgradePanel_IsManagedByBasePanel()
    {
        Type panelType = ResolveType("PowerUpgradePanel");
        Type basePanelType = ResolveType("BasePanel");

        Assert.That(basePanelType.IsAssignableFrom(panelType), Is.True);
        Assert.That(
            panelType.GetMethod("ClosePanel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly),
            Is.Not.Null);
    }

    [Test]
    public void PowerUpgradeMenuController_UsesGameStateEventsWithoutUpdatePolling()
    {
        Type controllerType = ResolveType("PowerUpgradeMenuController");

        Assert.That(FindField(controllerType, "gameManager"), Is.Not.Null);
        Assert.That(FindField(controllerType, "uiManager"), Is.Not.Null);
        Assert.That(
            controllerType.GetMethod("HandleGameStateChanged", BindingFlags.Instance | BindingFlags.NonPublic),
            Is.Not.Null);
        Assert.That(
            controllerType.GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly),
            Is.Null);
    }

    [Test]
    public void UIManager_RegistersPowerUpgradePanelRoute()
    {
        Type uiManagerType = ResolveType("UIManager");
        Type uiConstType = ResolveType("UIConst");
        FieldInfo panelKeyField = uiConstType.GetField("PowerUpgradePanel", BindingFlags.Public | BindingFlags.Static);
        Assert.That(panelKeyField, Is.Not.Null);

        GameObject canvasObject = new GameObject(
            "PowerUiTestsCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        GameObject managerObject = new GameObject("PowerUiTestsManager");

        try
        {
            Component uiManager = managerObject.AddComponent(uiManagerType);
            FindField(uiManagerType, "uiRoot").SetValue(uiManager, canvasObject.transform);
            uiManagerType.GetMethod("Init", BindingFlags.Instance | BindingFlags.Public).Invoke(uiManager, new[] { RuntimeTestTypes.CreatePanelPaths() });

            IDictionary panelPaths = (IDictionary)FindField(uiManagerType, "panelPathDict").GetValue(uiManager);
            string panelKey = (string)panelKeyField.GetValue(null);

            Assert.That(panelPaths.Contains(panelKey), Is.True);
            Assert.That(panelPaths[panelKey], Is.EqualTo("PowerUpgrade/PowerUpgradePanel"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(managerObject);
            UnityEngine.Object.DestroyImmediate(canvasObject);
        }
    }

    private static FieldInfo FindField(Type ownerType, string fieldName)
    {
        return ownerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
    }

    private static Type ResolveType(string typeName)
    {
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            Type type = assemblies[i].GetType(typeName, false);
            if (type != null)
            {
                return type;
            }
        }

        Assert.Fail($"找不到类型 {typeName}。");
        return null;
    }
}
