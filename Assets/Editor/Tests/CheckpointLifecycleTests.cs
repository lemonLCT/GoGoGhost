using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class CheckpointLifecycleTests
{
    private const string PausePrefabPath =
        "Assets/Resources/Prefabs/Panel/Pause/PausePanel.prefab";

    [Test]
    public void EnemySpawner_UsesExplicitRunAndWaveBoundaries()
    {
        Type spawnerType = RequireType("EnemySpawner");

        Assert.That(
            spawnerType.GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic),
            Is.Null,
            "EnemySpawner 不应在 Start 中自动生成敌人。");
        AssertMethod(spawnerType, "BeginRun", typeof(int));
        AssertMethod(spawnerType, "BeginNextWave");
        Assert.That(spawnerType.GetEvent("WaveCompleted"), Is.Not.Null);
        Assert.That(spawnerType.GetProperty("CurrentWave"), Is.Not.Null);
        Assert.That(spawnerType.GetProperty("TotalWaves"), Is.Not.Null);
    }

    [Test]
    public void RunManager_DeclaresCheckpointOrchestrationState()
    {
        Type runManagerType = RequireType("RunManager");

        AssertFieldType(runManagerType, "saveManager", RequireType("SaveManager"));
        AssertFieldType(runManagerType, "checkpoints", RequireType("RunCheckpointService"));
        AssertFieldType(runManagerType, "power", RequireType("Power"));
        AssertFieldType(runManagerType, "pendingNextWave", typeof(int));
    }

    [Test]
    public void CheckpointService_IsIndependentOfFlowAndSlotStorage()
    {
        Type service = RequireType("RunCheckpointService");
        Assert.That(service.IsSubclassOf(typeof(UnityEngine.Object)), Is.False);
        string[] flowAndStorage = { "GameManager", "SaveManager", "ISaveStore", "EnemySpawner", "GameRoot" };
        foreach (FieldInfo field in service.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
        {
            Assert.That(flowAndStorage, Does.Not.Contain(field.FieldType.Name));
        }
    }

    [Test]
    public void PausePanelPrefab_HasSaveAndReturnButtonBinding()
    {
        Type pausePanelType = RequireType("PausePanel");
        AssertFieldType(pausePanelType, "saveAndReturnButton", typeof(Button));

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PausePrefabPath);
        Assert.That(prefab, Is.Not.Null);
        Component panel = prefab.GetComponent(pausePanelType);
        Assert.That(panel, Is.Not.Null);

        FieldInfo field = pausePanelType.GetField(
            "saveAndReturnButton",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field.GetValue(panel), Is.Not.Null, "暂停面板尚未绑定保存并返回按钮。");
    }

    private static void AssertMethod(Type type, string methodName, params Type[] parameterTypes)
    {
        MethodInfo method = type.GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public,
            null,
            parameterTypes,
            null);
        Assert.That(method, Is.Not.Null, $"{type.Name}.{methodName} 尚未实现。");
    }

    private static void AssertFieldType(Type ownerType, string fieldName, Type expectedType)
    {
        FieldInfo field = ownerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{ownerType.Name}.{fieldName} 尚未声明。");
        Assert.That(field.FieldType, Is.EqualTo(expectedType));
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
