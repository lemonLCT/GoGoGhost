using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class PausePanelPrefabTests
{
    [Test]
    public void PausePanelPrefab_HasRequiredComponentsAndReferences()
    {
        GameObject prefab = Resources.Load<GameObject>(
            "Prefabs/Panel/Pause/PausePanel");
        
        Assert.That(
            prefab,
            Is.Not.Null,
            "PausePanel Prefab 尚未创建，或者资源路径不正确。");

        Type pausePanelType = ResolveComponentType("PausePanel");

        Assert.That(
            pausePanelType,
            Is.Not.Null,
            "PausePanel.cs 尚未创建或没有编译成功。");
        
        Type basePanelType = ResolveComponentType("BasePanel");

        Assert.That(
            basePanelType.IsAssignableFrom(pausePanelType),
            Is.True,
            "PausePanel 必须继承 BasePanel，才能被 UIManager 管理。");

        Component pausePanel = prefab.GetComponent(pausePanelType);

        Assert.That(
            pausePanel,
            Is.Not.Null,
            "PausePanel Prefab 根对象没有挂载 PausePanel 组件。");

        FieldInfo continueButtonField = pausePanelType.GetField(
            "continueButton",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            continueButtonField,
            Is.Not.Null,
            "PausePanel 中缺少 continueButton 字段。");

        Button continueButton =
            continueButtonField.GetValue(pausePanel) as Button;

        Assert.That(
            continueButton,
            Is.Not.Null,
            "PausePanel 的 Continue Button 引用尚未绑定。");

        FieldInfo settingsButtonField = pausePanelType.GetField(
            "settingsButton",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(
            settingsButtonField,
            Is.Not.Null,
            "PausePanel 中缺少 settingsButton 字段。");

        Button settingsButton =
            settingsButtonField.GetValue(pausePanel) as Button;

        Assert.That(
            settingsButton,
            Is.Not.Null,
            "PausePanel 的 Settings Button 引用尚未绑定。");
    }

    private static Type ResolveComponentType(string typeName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name == "Assembly-CSharp")
            {
                return assembly.GetType(typeName);
            }
        }

        return null;
    }
}
