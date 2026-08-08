using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class PowerLevelingTests
{
    private readonly List<GameObject> createdObjects = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        for (int i = createdObjects.Count - 1; i >= 0; i--)
        {
            if (createdObjects[i] != null)
            {
                UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
        }

        createdObjects.Clear();
        Time.timeScale = 1f;
    }

    [Test]
    public void Power_UsesTwentyTimesCurrentLevelAndPreservesOverflow()
    {
        Component power = CreateComponent("Power", "PowerExperienceTest");
        Type powerType = power.GetType();

        Invoke(powerType, power, "AddExperience", 25f);

        Assert.That(ReadProperty<int>(powerType, power, "Level"), Is.EqualTo(2));
        Assert.That(ReadProperty<float>(powerType, power, "CurrentExperience"), Is.EqualTo(5f));
        Assert.That(ReadProperty<float>(powerType, power, "ExperienceToNextLevel"), Is.EqualTo(40f));
    }

    [Test]
    public void Power_LargeExperienceGainQueuesOneSelectionPerLevel()
    {
        Component power = CreateComponent("Power", "PowerMultiLevelTest");
        Type powerType = power.GetType();

        Invoke(powerType, power, "AddExperience", 120f);

        Assert.That(ReadProperty<int>(powerType, power, "Level"), Is.EqualTo(4));
        Assert.That(ReadProperty<float>(powerType, power, "CurrentExperience"), Is.EqualTo(0f));
        Assert.That(ReadPrivateField<int>(powerType, power, "pendingUpgradeSelections"), Is.EqualTo(3));
        Assert.That(ReadProperty<bool>(powerType, power, "IsChoosingUpgrade"), Is.True);
    }

    [Test]
    public void Power_DefaultCatalogContainsOnlyFourRequiredEffects()
    {
        Component power = CreateComponent("Power", "PowerCatalogTest");
        Type powerType = power.GetType();
        IList definitions = ReadPrivateField<IList>(powerType, power, "upgradeDefinitions");

        HashSet<string> actualEffects = new HashSet<string>();
        for (int i = 0; i < definitions.Count; i++)
        {
            object definition = definitions[i];
            object effectType = definition.GetType().GetProperty("EffectType").GetValue(definition);
            actualEffects.Add(effectType.ToString());
        }

        CollectionAssert.AreEquivalent(
            new[]
            {
                "MaxHealth",
                "OutgoingDamageMultiplier",
                "WeaponFireRateMultiplier",
                "MoveSpeedMultiplier"
            },
            actualEffects);
    }

    [Test]
    public void Power_UpgradeDefinitionsRemainAvailableAtAnyRank()
    {
        Component power = CreateComponent("Power", "PowerInfiniteUpgradeTest");
        Type powerType = power.GetType();
        IList definitions = ReadPrivateField<IList>(powerType, power, "upgradeDefinitions");

        for (int i = 0; i < definitions.Count; i++)
        {
            object definition = definitions[i];
            MethodInfo canOffer = definition.GetType().GetMethod("CanOfferNextLevel");
            Assert.That(canOffer, Is.Not.Null);
            Assert.That(canOffer.Invoke(definition, new object[] { 999 }), Is.EqualTo(true));
        }
    }

    [Test]
    public void Power_EachOfferContainsThreeDistinctOptions()
    {
        Component power = CreateComponent("Power", "PowerOptionsTest");
        Type powerType = power.GetType();

        UnityEngine.Random.InitState(20260807);
        Invoke(powerType, power, "AddExperience", 20f);

        IEnumerable options = ReadProperty<IEnumerable>(powerType, power, "CurrentOptions");
        HashSet<string> optionKeys = new HashSet<string>();
        int optionCount = 0;
        foreach (object option in options)
        {
            optionCount++;
            optionKeys.Add((string)option.GetType().GetProperty("Key").GetValue(option));
        }

        Assert.That(optionCount, Is.EqualTo(3));
        Assert.That(optionKeys.Count, Is.EqualTo(3));
    }

    [Test]
    public void GameManager_ChoosingUpgradePausesAndReturnsToPlaying()
    {
        Component gameManager = CreateComponent("GameManager", "UpgradeStateTest");
        Type gameManagerType = gameManager.GetType();

        Invoke(gameManagerType, gameManager, "StartPlaying");
        Invoke(gameManagerType, gameManager, "BeginUpgradeSelection");

        Assert.That(ReadProperty<object>(gameManagerType, gameManager, "CurrentState").ToString(),
            Is.EqualTo("ChoosingUpgrade"));
        Assert.That(Time.timeScale, Is.EqualTo(0f));

        Invoke(gameManagerType, gameManager, "CompleteUpgradeSelection");

        Assert.That(ReadProperty<object>(gameManagerType, gameManager, "CurrentState").ToString(),
            Is.EqualTo("Playing"));
        Assert.That(Time.timeScale, Is.EqualTo(1f));
    }

    [Test]
    public void Power_ContinuousSelectionsKeepGamePausedUntilQueueIsEmpty()
    {
        Component gameManager = CreateComponent("GameManager", "QueuedUpgradeGameManager");
        Type gameManagerType = gameManager.GetType();
        Component power = CreateComponent("Power", "QueuedUpgradePower");
        Type powerType = power.GetType();

        SetPrivateField(powerType, power, "gameManager", gameManager);
        Invoke(gameManagerType, gameManager, "StartPlaying");
        Invoke(powerType, power, "AddExperience", 120f);

        for (int i = 0; i < 2; i++)
        {
            Assert.That(Invoke(powerType, power, "SelectUpgrade", 0), Is.EqualTo(true));
            Assert.That(ReadProperty<object>(gameManagerType, gameManager, "CurrentState").ToString(),
                Is.EqualTo("ChoosingUpgrade"));
            Assert.That(Time.timeScale, Is.EqualTo(0f));
        }

        Assert.That(Invoke(powerType, power, "SelectUpgrade", 0), Is.EqualTo(true));
        Assert.That(ReadProperty<object>(gameManagerType, gameManager, "CurrentState").ToString(),
            Is.EqualTo("Playing"));
        Assert.That(Time.timeScale, Is.EqualTo(1f));
    }

    [Test]
    public void Power_DefaultUpgradesApplyAllFourRuntimeStatEffects()
    {
        Component power = CreateComponent("Power", "PowerEffectTest");
        Type powerType = power.GetType();
        Type playerType = ResolveType("PlayerController");
        Component player = power.GetComponent(playerType);
        IList definitions = ReadPrivateField<IList>(powerType, power, "upgradeDefinitions");
        MethodInfo applyUpgrade = powerType.GetMethod("ApplyUpgrade", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(applyUpgrade, Is.Not.Null);

        for (int i = 0; i < definitions.Count; i++)
        {
            object definition = definitions[i];
            object option = definition.GetType().GetMethod("CreateOption").Invoke(definition, new object[] { 0 });
            applyUpgrade.Invoke(power, new[] { option });
        }

        Assert.That(ReadProperty<float>(playerType, player, "MaxHealth"), Is.EqualTo(120f));
        Assert.That(ReadProperty<float>(playerType, player, "CurrentHealth"), Is.EqualTo(120f));
        Assert.That(ReadProperty<float>(playerType, player, "OutgoingDamageMultiplier"), Is.EqualTo(1.10f).Within(0.0001f));
        Assert.That(ReadProperty<float>(playerType, player, "WeaponFireRateMultiplier"), Is.EqualTo(1.10f).Within(0.0001f));
        Assert.That(ReadProperty<float>(playerType, player, "MoveSpeedMultiplier"), Is.EqualTo(1.08f).Within(0.0001f));
    }

    private Component CreateComponent(string typeName, string objectName)
    {
        Type componentType = ResolveType(typeName);
        GameObject gameObject = new GameObject(objectName);
        createdObjects.Add(gameObject);
        return gameObject.AddComponent(componentType);
    }

    private static object Invoke(Type ownerType, object target, string methodName, params object[] arguments)
    {
        MethodInfo method = ownerType.GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public,
            null,
            GetArgumentTypes(arguments),
            null);

        Assert.That(method, Is.Not.Null, $"{ownerType.Name}.{methodName} 方法不存在或参数不匹配。");
        return method.Invoke(target, arguments);
    }

    private static Type[] GetArgumentTypes(object[] arguments)
    {
        Type[] argumentTypes = new Type[arguments.Length];
        for (int i = 0; i < arguments.Length; i++)
        {
            argumentTypes[i] = arguments[i].GetType();
        }

        return argumentTypes;
    }

    private static T ReadProperty<T>(Type ownerType, object target, string propertyName)
    {
        PropertyInfo property = ownerType.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"{ownerType.Name}.{propertyName} 属性不存在。");
        return (T)property.GetValue(target);
    }

    private static T ReadPrivateField<T>(Type ownerType, object target, string fieldName)
    {
        FieldInfo field = ownerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{ownerType.Name}.{fieldName} 字段不存在。");
        return (T)field.GetValue(target);
    }

    private static void SetPrivateField(Type ownerType, object target, string fieldName, object value)
    {
        FieldInfo field = ownerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{ownerType.Name}.{fieldName} 字段不存在。");
        field.SetValue(target, value);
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
