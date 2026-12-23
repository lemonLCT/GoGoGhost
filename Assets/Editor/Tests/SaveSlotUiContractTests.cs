using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class SaveSlotUiContractTests
{
    private const string PrefabPath =
        "Assets/Resources/Prefabs/Panel/SaveSlot/SaveSlotPanel.prefab";

    [Test]
    public void SaveSlotPanel_DeclaresRequiredControls()
    {
        Type panelType = RequireType("SaveSlotPanel");
        Type entryType = RequireType("SaveSlotEntry");
        Type basePanelType = RequireType("BasePanel");
        Type textType = RequireType("TMPro.TMP_Text");

        Assert.That(basePanelType.IsAssignableFrom(panelType), Is.True);
        AssertFieldType(panelType, "slotEntries", entryType.MakeArrayType());
        AssertFieldType(panelType, "deleteConfirmation", typeof(GameObject));
        AssertFieldType(panelType, "deleteConfirmationText", textType);
        AssertFieldType(panelType, "confirmDeleteButton", typeof(Button));
        AssertFieldType(panelType, "cancelDeleteButton", typeof(Button));
        AssertFieldType(panelType, "closeButton", typeof(Button));
        AssertFieldType(panelType, "backButton", typeof(Button));

        AssertFieldType(entryType, "selectButton", typeof(Button));
        AssertFieldType(entryType, "deleteButton", typeof(Button));
        AssertFieldType(entryType, "slotTitleText", textType);
        AssertFieldType(entryType, "summaryText", textType);
    }

    [Test]
    public void SaveSlotPanelPrefab_HasThreeEntriesAndCompleteBindings()
    {
        Type panelType = RequireType("SaveSlotPanel");
        Type entryType = RequireType("SaveSlotEntry");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        Assert.That(prefab, Is.Not.Null, $"缺少选档面板 Prefab：{PrefabPath}");
        Component panel = prefab.GetComponent(panelType);
        Assert.That(panel, Is.Not.Null, "选档面板 Prefab 缺少 SaveSlotPanel 组件。");

        Array entries = ReadField<Array>(panel, "slotEntries");
        Assert.That(entries.Length, Is.EqualTo(3));
        for (int i = 0; i < entries.Length; i++)
        {
            Component entry = entries.GetValue(i) as Component;
            Assert.That(entry, Is.Not.Null);
            Assert.That(entryType.IsInstanceOfType(entry), Is.True);
            AssertFieldAssigned(entry, "selectButton");
            AssertFieldAssigned(entry, "deleteButton");
            AssertFieldAssigned(entry, "slotTitleText");
            AssertFieldAssigned(entry, "summaryText");
        }

        AssertFieldAssigned(panel, "deleteConfirmation");
        AssertFieldAssigned(panel, "deleteConfirmationText");
        AssertFieldAssigned(panel, "confirmDeleteButton");
        AssertFieldAssigned(panel, "cancelDeleteButton");
        AssertFieldAssigned(panel, "closeButton");
        AssertFieldAssigned(panel, "backButton");
    }

    [Test]
    public void SaveSlotPanel_RebindingReplacesPreviousSelectionHandler()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GameObject instance = UnityEngine.Object.Instantiate(prefab);
        try
        {
            Type panelType = RequireType("SaveSlotPanel");
            Component panel = instance.GetComponent(panelType);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            MethodInfo bind = panelType.GetMethod("BindSlotSelected", flags);
            Assert.That(bind, Is.Not.Null);
            int calls = 0;
            int selected = 0;
            Action<int> first = slot => calls++;
            Action<int> second = slot =>
            {
                calls++;
                selected = slot;
            };
            bind.Invoke(panel, new object[] { first });
            bind.Invoke(panel, new object[] { second });
            panelType.GetMethod("HandleSlotSelected", flags).Invoke(panel, new object[] { 2 });
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(selected, Is.EqualTo(2));
            panelType.GetMethod("OnDisable", flags).Invoke(panel, null);
            Assert.That(ReadField<Action<int>>(panel, "slotSelected"), Is.Null);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }

    [Test]
    public void UiRouting_DeclaresSaveSlotPanelAndMainMenuSlotEntry()
    {
        Type uiConstType = RequireType("UIConst");
        Type mainMenuType = RequireType("MainMenuController");

        FieldInfo key = uiConstType.GetField(
            "SaveSlotPanel",
            BindingFlags.Static | BindingFlags.Public);
        Assert.That(key, Is.Not.Null, "UIConst.SaveSlotPanel 尚未声明。");
        Assert.That(key.GetRawConstantValue(), Is.EqualTo("SaveSlotPanel"));

        MethodInfo beginGame = mainMenuType.GetMethod(
            "BeginGameFromSlot",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { typeof(int) },
            null);
        Assert.That(beginGame, Is.Not.Null, "MainMenuController.BeginGameFromSlot 尚未实现。");
    }

    private static void AssertFieldType(Type ownerType, string fieldName, Type expectedType)
    {
        FieldInfo field = ownerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{ownerType.Name}.{fieldName} 尚未声明。");
        Assert.That(field.FieldType, Is.EqualTo(expectedType));
    }

    private static void AssertFieldAssigned(Component component, string fieldName)
    {
        object value = ReadField<object>(component, fieldName);
        Assert.That(value, Is.Not.Null, $"{fieldName} 尚未在 Inspector 中绑定。");
    }

    private static T ReadField<T>(Component component, string fieldName)
    {
        FieldInfo field = component.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null);
        return (T)field.GetValue(component);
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
