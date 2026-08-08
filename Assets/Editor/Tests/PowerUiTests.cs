using System;
using System.Reflection;
using NUnit.Framework;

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
