using System;
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class PlayerPowerSaveTests
{
    [TearDown]
    public void TearDown()
    {
        GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < objects.Length; i++)
        {
            if (objects[i] != null
                && objects[i].name.StartsWith("PlayerPowerSaveTest", StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(objects[i]);
            }
        }
    }

    [Test]
    public void PlayerAndPowerSave_JsonRoundTrip_PreservesAllFields()
    {
        object player = CreatePlayerSave(47.5f);
        object power = CreatePowerSave(
            4,
            12.5f,
            CreateUpgradeRank("max_health", 2),
            CreateUpgradeRank("damage", 3));

        object restoredPlayer = JsonUtility.FromJson(
            JsonUtility.ToJson(player),
            RequireType("PlayerSaveData"));
        object restoredPower = JsonUtility.FromJson(
            JsonUtility.ToJson(power),
            RequireType("PowerSaveData"));
        IList ranks = ReadListProperty(restoredPower, "UpgradeRanks");

        Assert.That(ReadProperty<float>(restoredPlayer, "CurrentHealth"), Is.EqualTo(47.5f));
        Assert.That(ReadProperty<int>(restoredPower, "Level"), Is.EqualTo(4));
        Assert.That(ReadProperty<float>(restoredPower, "CurrentExperience"), Is.EqualTo(12.5f));
        Assert.That(ranks.Count, Is.EqualTo(2));
        Assert.That(ReadProperty<string>(ranks[0], "UpgradeId"), Is.EqualTo("max_health"));
        Assert.That(ReadProperty<int>(ranks[0], "Rank"), Is.EqualTo(2));
    }

    [Test]
    public void PowerRestore_Twice_IsIdempotentAndPlayerHealthRestoresLast()
    {
        CreatePlayerAndPower(out Component player, out Component power);
        object powerSave = CreatePowerSave(
            3,
            7f,
            CreateUpgradeRank("max_health", 2),
            CreateUpgradeRank("damage", 3));
        object playerSave = CreatePlayerSave(50f);

        RestorePlayerAndPower(player, power, playerSave, powerSave);
        RestorePlayerAndPower(player, power, playerSave, powerSave);

        Assert.That(ReadProperty<float>(player, "MaxHealth"), Is.EqualTo(140f).Within(0.0001f));
        Assert.That(ReadProperty<float>(player, "CurrentHealth"), Is.EqualTo(50f).Within(0.0001f));
        Assert.That(ReadProperty<float>(player, "OutgoingDamageMultiplier"), Is.EqualTo(1.3f).Within(0.0001f));
        Assert.That(ReadProperty<int>(power, "Level"), Is.EqualTo(3));
        Assert.That(ReadProperty<float>(power, "CurrentExperience"), Is.EqualTo(7f));
        Assert.That((int)Invoke(power, "GetUpgradeRank", "max_health"), Is.EqualTo(2));
        Assert.That((int)Invoke(power, "GetUpgradeRank", "damage"), Is.EqualTo(3));
    }

    [Test]
    public void PowerRestore_WithUnknownUpgrade_SkipsItAndRestoresKnownUpgrade()
    {
        CreatePlayerAndPower(out Component player, out Component power);
        object powerSave = CreatePowerSave(
            2,
            1f,
            CreateUpgradeRank("missing_upgrade", 4),
            CreateUpgradeRank("damage", 1));
        LogAssert.Expect(LogType.Warning, new Regex("missing_upgrade"));

        Invoke(power, "RestoreSaveData", powerSave);

        Assert.That(ReadProperty<float>(player, "OutgoingDamageMultiplier"), Is.EqualTo(1.1f).Within(0.0001f));
        Assert.That((int)Invoke(power, "GetUpgradeRank", "damage"), Is.EqualTo(1));
    }

    [Test]
    public void PowerResetRunProgress_ClearsProgressAndRuntimeBonuses()
    {
        CreatePlayerAndPower(out Component player, out Component power);
        object powerSave = CreatePowerSave(
            5,
            9f,
            CreateUpgradeRank("max_health", 2),
            CreateUpgradeRank("damage", 2));
        Invoke(power, "RestoreSaveData", powerSave);

        Invoke(power, "ResetRunProgress");

        Assert.That(ReadProperty<int>(power, "Level"), Is.EqualTo(1));
        Assert.That(ReadProperty<float>(power, "CurrentExperience"), Is.Zero);
        Assert.That(ReadProperty<float>(player, "MaxHealth"), Is.EqualTo(100f).Within(0.0001f));
        Assert.That(ReadProperty<float>(player, "CurrentHealth"), Is.EqualTo(100f).Within(0.0001f));
        Assert.That(ReadProperty<float>(player, "OutgoingDamageMultiplier"), Is.EqualTo(1f).Within(0.0001f));
    }

    [Test]
    public void Checkpoint_CapturesDetachedSnapshotWithoutWritingASlot()
    {
        object service = CreateCheckpointService(out Component player, out Component power);
        Invoke(power, "RestoreSaveData", CreatePowerSave(3, 7f, CreateUpgradeRank("max_health", 2)));
        Invoke(player, "RestoreSaveData", CreatePlayerSave(117f));

        object run = Invoke(service, "Capture", 2, 3);
        Invoke(power, "ResetRunProgress");
        Assert.That(ReadProperty<int>(run, "NextWave"), Is.EqualTo(2));
        Assert.That(ReadProperty<int>(run, "PlayerLevel"), Is.EqualTo(3));
        Assert.That(ReadProperty<float>(ReadProperty<object>(run, "Player"), "CurrentHealth"), Is.EqualTo(117f));
        Assert.That(ReadProperty<float>(ReadProperty<object>(run, "Power"), "CurrentExperience"), Is.EqualTo(7f));
        Assert.That(ReadProperty<int>(ReadProperty<object>(run, "Inventory"), "Capacity"), Is.EqualTo(20));
        Assert.That(ReadProperty<string>(ReadProperty<object>(run, "Weapon"), "WeaponId"), Is.Empty);
    }

    [Test]
    public void Checkpoint_RestoresBonusesBeforeHealthAndResetsNewRun()
    {
        object service = CreateCheckpointService(out Component player, out Component power);
        Invoke(power, "RestoreSaveData", CreatePowerSave(3, 7f, CreateUpgradeRank("max_health", 2)));
        Invoke(player, "RestoreSaveData", CreatePlayerSave(117f));
        object run = Invoke(service, "Capture", 2, 3);

        Invoke(service, "ResetForNewRun");
        Assert.That(ReadProperty<int>(power, "Level"), Is.EqualTo(1));
        Assert.That(ReadProperty<float>(player, "MaxHealth"), Is.EqualTo(100f));
        Invoke(service, "Restore", run);
        Invoke(service, "Restore", run);
        Assert.That(ReadProperty<float>(player, "MaxHealth"), Is.EqualTo(140f));
        Assert.That(ReadProperty<float>(player, "CurrentHealth"), Is.EqualTo(117f));
        Assert.That(ReadProperty<int>(power, "Level"), Is.EqualTo(3));
        Assert.That(ReadProperty<float>(power, "CurrentExperience"), Is.EqualTo(7f));
    }

    private static object CreateCheckpointService(out Component player, out Component power)
    {
        Type service = RequireType("RunCheckpointService");
        Assert.That(typeof(UnityEngine.Object).IsAssignableFrom(service), Is.False);
        CreatePlayerAndPower(out player, out power);
        GameObject owner = player.gameObject;
        Component data = owner.AddComponent(RequireType("DataManager"));
        Component inventory = owner.AddComponent(RequireType("InventoryManager"));
        Invoke(inventory, "Init", data);
        Component weapons = owner.AddComponent(RequireType("PlayerWeaponController"));
        weapons.GetType().GetField("weaponCardInventory", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(weapons, owner.GetComponent(RequireType("WeaponCardInventory")));
        return Activator.CreateInstance(service, inventory, player, power, weapons, data);
    }

    private static void CreatePlayerAndPower(out Component player, out Component power)
    {
        GameObject gameObject = new GameObject("PlayerPowerSaveTest_Player");
        gameObject.AddComponent<CharacterController>();
        player = gameObject.AddComponent(RequireType("PlayerController"));
        power = gameObject.AddComponent(RequireType("Power"));
    }

    private static void RestorePlayerAndPower(
        Component player,
        Component power,
        object playerSave,
        object powerSave)
    {
        Invoke(power, "RestoreSaveData", powerSave);
        Invoke(player, "RestoreSaveData", playerSave);
    }

    private static object CreatePlayerSave(float currentHealth)
    {
        Type type = RequireType("PlayerSaveData");
        ConstructorInfo constructor = type.GetConstructor(new[] { typeof(float) });
        Assert.That(constructor, Is.Not.Null, "PlayerSaveData 需要当前生命构造函数。");
        return constructor.Invoke(new object[] { currentHealth });
    }

    private static object CreatePowerSave(int level, float experience, params object[] upgradeRanks)
    {
        Type type = RequireType("PowerSaveData");
        Type rankType = RequireType("PowerUpgradeRankSave");
        Type listType = typeof(System.Collections.Generic.List<>).MakeGenericType(rankType);
        IList ranks = (IList)Activator.CreateInstance(listType);
        for (int i = 0; i < upgradeRanks.Length; i++)
        {
            ranks.Add(upgradeRanks[i]);
        }

        ConstructorInfo constructor = type.GetConstructor(
            new[] { typeof(int), typeof(float), listType });
        Assert.That(constructor, Is.Not.Null, "PowerSaveData 需要等级、经验和强化列表构造函数。");
        return constructor.Invoke(new object[] { level, experience, ranks });
    }

    private static object CreateUpgradeRank(string upgradeId, int rank)
    {
        Type type = RequireType("PowerUpgradeRankSave");
        ConstructorInfo constructor = type.GetConstructor(new[] { typeof(string), typeof(int) });
        Assert.That(constructor, Is.Not.Null, "PowerUpgradeRankSave 需要稳定 ID 和层数构造函数。");
        return constructor.Invoke(new object[] { upgradeId, rank });
    }

    private static IList ReadListProperty(object target, string propertyName)
    {
        return (IList)ReadProperty<object>(target, propertyName);
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"{target.GetType().Name}.{propertyName} 尚未实现。");
        return (T)property.GetValue(target);
    }

    private static object Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"{target.GetType().Name}.{methodName} 尚未实现。");
        return method.Invoke(target, arguments);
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
