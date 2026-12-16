using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Stopwatch = System.Diagnostics.Stopwatch;
using NUnit.Framework;
using UnityEngine;

public sealed class SaveSlotTests
{
    private string testDirectory;

    [SetUp]
    public void SetUp()
    {
        testDirectory = Path.Combine(
            Path.GetTempPath(),
            "GoGoGhostSaveSlotTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        GameObject[] roots = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] != null && roots[i].name.StartsWith("SaveSlotTest", StringComparison.Ordinal))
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
    public void SaveData_JsonRoundTrip_PreservesSlotMetadataAndRunSummary()
    {
        object run = CreateRunData(7, 4);
        object source = CreateSaveData(
            2,
            "2026-08-10T01:02:03.0000000Z",
            "2026-08-10T04:05:06.0000000Z",
            run);

        string json = JsonUtility.ToJson(source);
        object restored = JsonUtility.FromJson(json, RequireType("SaveData"));

        Assert.That(ReadProperty<int>(restored, "Version"), Is.EqualTo(1));
        Assert.That(ReadProperty<int>(restored, "SlotNumber"), Is.EqualTo(2));
        Assert.That(
            ReadProperty<string>(restored, "CreatedAtUtc"),
            Is.EqualTo("2026-08-10T01:02:03.0000000Z"));
        Assert.That(
            ReadProperty<string>(restored, "UpdatedAtUtc"),
            Is.EqualTo("2026-08-10T04:05:06.0000000Z"));
        AssertRun(ReadProperty<object>(restored, "ActiveRun"), 7, 4);
    }

    [Test]
    public void SaveManager_GetSlotSummariesWithoutFiles_ReturnsThreeEmptySlots()
    {
        Component saveManager = CreateSaveManager("SaveSlotTest_Empty");

        IList summaries = GetSlotSummaries(saveManager);

        Assert.That(summaries.Count, Is.EqualTo(3));
        for (int i = 0; i < summaries.Count; i++)
        {
            AssertSummary(summaries[i], i + 1, "Empty", 0, 0);
        }
    }

    [Test]
    public void SaveManager_SaveCheckpoint_KeepsThreeSlotsIndependent()
    {
        Component saveManager = CreateSaveManager("SaveSlotTest_Independent");
        SaveCheckpoint(saveManager, 1, 2, 1);
        SaveCheckpoint(saveManager, 2, 5, 3);
        SaveCheckpoint(saveManager, 3, 9, 6);

        IList summaries = GetSlotSummaries(saveManager);

        AssertSummary(summaries[0], 1, "ActiveRun", 2, 1);
        AssertSummary(summaries[1], 2, "ActiveRun", 5, 3);
        AssertSummary(summaries[2], 3, "ActiveRun", 9, 6);

        for (int slotNumber = 1; slotNumber <= 3; slotNumber++)
        {
            Invoke(saveManager, "SelectSlot", slotNumber);
            Assert.That(TryLoadActiveRun(saveManager, out object run), Is.True);
            AssertRun(run, ReadProperty<int>(summaries[slotNumber - 1], "NextWave"),
                ReadProperty<int>(summaries[slotNumber - 1], "PlayerLevel"));
        }
    }

    [Test]
    public void SaveManager_SaveCheckpointTwice_PreservesCreatedTime()
    {
        Component saveManager = CreateSaveManager("SaveSlotTest_CreatedTime");
        SaveCheckpoint(saveManager, 1, 2, 1);
        SaveCheckpoint(saveManager, 1, 3, 2);

        object primary = ReadSaveFile(GetSlotPath(1));
        object backup = ReadSaveFile(GetSlotPath(1) + ".bak");

        Assert.That(
            ReadProperty<string>(primary, "CreatedAtUtc"),
            Is.EqualTo(ReadProperty<string>(backup, "CreatedAtUtc")));
    }

    [Test]
    public void SaveManager_WithBrokenPrimary_LoadsPreviousBackup()
    {
        Component saveManager = CreateSaveManager("SaveSlotTest_BackupWriter");
        SaveCheckpoint(saveManager, 1, 3, 2);
        SaveCheckpoint(saveManager, 1, 4, 3);
        File.WriteAllText(GetSlotPath(1), "{broken json");

        Component reloaded = CreateSaveManager("SaveSlotTest_BackupReader");
        IList summaries = GetSlotSummaries(reloaded);
        Invoke(reloaded, "SelectSlot", 1);

        AssertSummary(summaries[0], 1, "ActiveRun", 3, 2);
        Assert.That(TryLoadActiveRun(reloaded, out object run), Is.True);
        AssertRun(run, 3, 2);
    }

    [Test]
    public void SaveManager_SaveAfterBackupRecovery_KeepsRecoveredSaveAsBackup()
    {
        Component saveManager = CreateSaveManager("SaveSlotTest_RecoveryWriter");
        SaveCheckpoint(saveManager, 1, 3, 2);
        SaveCheckpoint(saveManager, 1, 4, 3);
        File.WriteAllText(GetSlotPath(1), "{broken json");

        Component recovered = CreateSaveManager("SaveSlotTest_RecoverySaver");
        SaveCheckpoint(recovered, 1, 5, 4);
        File.WriteAllText(GetSlotPath(1), "{broken again");

        Component reloaded = CreateSaveManager("SaveSlotTest_RecoveryReader");
        AssertSummary(GetSlotSummaries(reloaded)[0], 1, "ActiveRun", 3, 2);
    }

    [Test]
    public void SaveManager_WithBrokenPrimaryAndBackup_MarksSlotCorrupted()
    {
        Component saveManager = CreateSaveManager("SaveSlotTest_CorruptedWriter");
        SaveCheckpoint(saveManager, 2, 3, 2);
        SaveCheckpoint(saveManager, 2, 4, 3);
        File.WriteAllText(GetSlotPath(2), "{broken primary");
        File.WriteAllText(GetSlotPath(2) + ".bak", "{broken backup");

        Component reloaded = CreateSaveManager("SaveSlotTest_CorruptedReader");
        IList summaries = GetSlotSummaries(reloaded);
        Invoke(reloaded, "SelectSlot", 2);

        AssertSummary(summaries[1], 2, "Corrupted", 0, 0);
        Assert.That(TryLoadActiveRun(reloaded, out object run), Is.False);
        Assert.That(run, Is.Null);
    }

    [Test]
    public void SaveManager_ClearActiveRun_KeepsSlotSummary()
    {
        Component saveManager = CreateSaveManager("SaveSlotTest_Clear");
        SaveCheckpoint(saveManager, 3, 8, 5);

        Invoke(saveManager, "ClearActiveRun");

        IList summaries = GetSlotSummaries(saveManager);
        AssertSummary(summaries[2], 3, "NoActiveRun", 0, 0);
        Assert.That(ReadProperty<string>(summaries[2], "UpdatedAtUtc"), Is.Not.Empty);
        Assert.That(TryLoadActiveRun(saveManager, out object run), Is.False);
        Assert.That(run, Is.Null);
    }

    [Test]
    public void SaveManager_DeleteSlot_RemovesPrimaryBackupAndTemporaryFiles()
    {
        Component saveManager = CreateSaveManager("SaveSlotTest_Delete");
        SaveCheckpoint(saveManager, 1, 2, 1);
        SaveCheckpoint(saveManager, 1, 3, 2);
        File.WriteAllText(GetSlotPath(1) + ".tmp", "temporary");

        Invoke(saveManager, "DeleteSlot", 1);

        Assert.That(File.Exists(GetSlotPath(1)), Is.False);
        Assert.That(File.Exists(GetSlotPath(1) + ".bak"), Is.False);
        Assert.That(File.Exists(GetSlotPath(1) + ".tmp"), Is.False);
        AssertSummary(GetSlotSummaries(saveManager)[0], 1, "Empty", 0, 0);
    }

    [Test]
    public void SaveManager_ThreeSlotsTwentyCycles_PreserveAllFieldsWithinTargets()
    {
        Component saveManager = CreateSaveManager("SaveSlotTest_Stress");
        long slowestSaveMilliseconds = 0;

        for (int slotNumber = 1; slotNumber <= 3; slotNumber++)
        {
            Invoke(saveManager, "SelectSlot", slotNumber);
            for (int cycle = 0; cycle < 20; cycle++)
            {
                object expected = CreateCompleteRunData(slotNumber, cycle);
                Stopwatch stopwatch = Stopwatch.StartNew();
                Invoke(saveManager, "SaveCheckpoint", expected);
                stopwatch.Stop();
                slowestSaveMilliseconds = Math.Max(
                    slowestSaveMilliseconds,
                    stopwatch.ElapsedMilliseconds);

                Assert.That(TryLoadActiveRun(saveManager, out object restored), Is.True);
                AssertCompleteRun(restored, slotNumber, cycle);
            }

            Assert.That(new FileInfo(GetSlotPath(slotNumber)).Length,
                Is.LessThan(100 * 1024));
        }

        IList summaries = GetSlotSummaries(saveManager);
        for (int slotNumber = 1; slotNumber <= 3; slotNumber++)
        {
            AssertSummary(
                summaries[slotNumber - 1],
                slotNumber,
                "ActiveRun",
                slotNumber * 100 + 19,
                slotNumber + 19);
        }

        Assert.That(slowestSaveMilliseconds, Is.LessThan(100));
    }

    private Component CreateSaveManager(string objectName)
    {
        Type saveManagerType = RequireType("SaveManager");
        Type dataManagerType = RequireType("DataManager");
        Type inventoryManagerType = RequireType("InventoryManager");
        GameObject gameObject = new GameObject(objectName);
        Component saveManager = gameObject.AddComponent(saveManagerType);
        MethodInfo init = saveManagerType.GetMethod(
            "Init",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { dataManagerType, inventoryManagerType, typeof(string) },
            null);

        Assert.That(init, Is.Not.Null, "SaveManager.Init 需要支持注入存档目录。");
        init.Invoke(saveManager, new object[] { null, null, testDirectory });
        return saveManager;
    }

    private static object CreateRunData(int nextWave, int playerLevel)
    {
        Type runType = RequireType("RunSaveData");
        ConstructorInfo constructor = runType.GetConstructor(new[] { typeof(int), typeof(int) });
        Assert.That(constructor, Is.Not.Null, "RunSaveData 需要 (nextWave, playerLevel) 构造函数。");
        return constructor.Invoke(new object[] { nextWave, playerLevel });
    }

    private static object CreateCompleteRunData(int slotNumber, int cycle)
    {
        object inventorySlot = CreateObject(
            "InventorySlotSave",
            new[] { typeof(int), typeof(string), typeof(int), typeof(string) },
            2,
            "weapon_gun_automaticrifle",
            1,
            $"instance-{slotNumber}-{cycle}");
        IList inventorySlots = CreateTypedList("InventorySlotSave", inventorySlot);
        object inventory = CreateObject(
            "InventorySave",
            new[] { typeof(int), inventorySlots.GetType() },
            6,
            inventorySlots);
        object player = CreateObject(
            "PlayerSaveData",
            new[] { typeof(float) },
            40f + slotNumber);
        object rank = CreateObject(
            "PowerUpgradeRankSave",
            new[] { typeof(string), typeof(int) },
            "damage",
            slotNumber);
        IList ranks = CreateTypedList("PowerUpgradeRankSave", rank);
        object power = CreateObject(
            "PowerSaveData",
            new[] { typeof(int), typeof(float), ranks.GetType() },
            slotNumber + cycle,
            cycle + 0.5f,
            ranks);
        object equippedCard = CreateObject(
            "WeaponCardSlotSave",
            new[] { typeof(int), typeof(string) },
            1,
            "power");
        IList equippedCards = CreateTypedList("WeaponCardSlotSave", equippedCard);
        var storedCardIds = new System.Collections.Generic.List<string> { "urgency" };
        object weapon = CreateObject(
            "WeaponSaveData",
            new[]
            {
                typeof(string),
                typeof(int),
                equippedCards.GetType(),
                storedCardIds.GetType()
            },
            "weapon_gun_automaticrifle",
            10 + cycle,
            equippedCards,
            storedCardIds);

        Type runType = RequireType("RunSaveData");
        ConstructorInfo constructor = runType.GetConstructor(new[]
        {
            typeof(int),
            typeof(int),
            inventory.GetType(),
            player.GetType(),
            power.GetType(),
            weapon.GetType()
        });
        Assert.That(constructor, Is.Not.Null);
        return constructor.Invoke(new[]
        {
            (object)(slotNumber * 100 + cycle),
            slotNumber + cycle,
            inventory,
            player,
            power,
            weapon
        });
    }

    private static object CreateObject(
        string typeName,
        Type[] parameterTypes,
        params object[] arguments)
    {
        Type type = RequireType(typeName);
        ConstructorInfo constructor = type.GetConstructor(parameterTypes);
        Assert.That(constructor, Is.Not.Null, $"{typeName} 构造函数不存在。");
        return constructor.Invoke(arguments);
    }

    private static IList CreateTypedList(string itemTypeName, params object[] items)
    {
        Type listType = typeof(System.Collections.Generic.List<>).MakeGenericType(
            RequireType(itemTypeName));
        IList list = (IList)Activator.CreateInstance(listType);
        for (int i = 0; i < items.Length; i++)
        {
            list.Add(items[i]);
        }

        return list;
    }

    private static void AssertCompleteRun(object run, int slotNumber, int cycle)
    {
        Assert.That(ReadProperty<int>(run, "NextWave"),
            Is.EqualTo(slotNumber * 100 + cycle));
        Assert.That(ReadProperty<int>(run, "PlayerLevel"),
            Is.EqualTo(slotNumber + cycle));

        object inventory = ReadProperty<object>(run, "Inventory");
        IList inventorySlots = ReadProperty<IList>(inventory, "Slots");
        Assert.That(ReadProperty<int>(inventory, "Capacity"), Is.EqualTo(6));
        Assert.That(ReadProperty<string>(inventorySlots[0], "InstanceId"),
            Is.EqualTo($"instance-{slotNumber}-{cycle}"));

        object player = ReadProperty<object>(run, "Player");
        Assert.That(ReadProperty<float>(player, "CurrentHealth"),
            Is.EqualTo(40f + slotNumber));

        object power = ReadProperty<object>(run, "Power");
        Assert.That(ReadProperty<int>(power, "Level"), Is.EqualTo(slotNumber + cycle));
        Assert.That(ReadProperty<float>(power, "CurrentExperience"),
            Is.EqualTo(cycle + 0.5f));
        Assert.That(ReadProperty<int>(ReadProperty<IList>(power, "UpgradeRanks")[0], "Rank"),
            Is.EqualTo(slotNumber));

        object weapon = ReadProperty<object>(run, "Weapon");
        Assert.That(ReadProperty<string>(weapon, "WeaponId"),
            Is.EqualTo("weapon_gun_automaticrifle"));
        Assert.That(ReadProperty<int>(weapon, "CurrentAmmo"), Is.EqualTo(10 + cycle));
        Assert.That(ReadProperty<int>(ReadProperty<IList>(weapon, "EquippedCards")[0], "SlotIndex"),
            Is.EqualTo(1));
        IList storedCardIds = ReadProperty<IList>(weapon, "StoredCardIds");
        Assert.That(storedCardIds.Count, Is.EqualTo(1));
        Assert.That(storedCardIds[0], Is.EqualTo("urgency"));
    }

    private static object CreateSaveData(
        int slotNumber,
        string createdAtUtc,
        string updatedAtUtc,
        object activeRun)
    {
        Type saveType = RequireType("SaveData");
        Type runType = RequireType("RunSaveData");
        ConstructorInfo constructor = saveType.GetConstructor(
            new[] { typeof(int), typeof(string), typeof(string), runType });
        Assert.That(
            constructor,
            Is.Not.Null,
            "SaveData 需要 (slotNumber, createdAtUtc, updatedAtUtc, activeRun) 构造函数。");
        return constructor.Invoke(new[] { (object)slotNumber, createdAtUtc, updatedAtUtc, activeRun });
    }

    private static void SaveCheckpoint(
        Component saveManager,
        int slotNumber,
        int nextWave,
        int playerLevel)
    {
        Invoke(saveManager, "SelectSlot", slotNumber);
        Invoke(saveManager, "SaveCheckpoint", CreateRunData(nextWave, playerLevel));
    }

    private static IList GetSlotSummaries(Component saveManager)
    {
        object result = Invoke(saveManager, "GetSlotSummaries");
        Assert.That(result, Is.InstanceOf<IList>(), "GetSlotSummaries 需要返回槽位摘要数组。");
        return (IList)result;
    }

    private static bool TryLoadActiveRun(Component saveManager, out object run)
    {
        MethodInfo method = saveManager.GetType().GetMethod(
            "TryLoadActiveRun",
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, "SaveManager.TryLoadActiveRun 尚未实现。");

        object[] arguments = { null };
        bool loaded = (bool)method.Invoke(saveManager, arguments);
        run = arguments[0];
        return loaded;
    }

    private string GetSlotPath(int slotNumber)
    {
        return Path.Combine(testDirectory, $"slot_{slotNumber}.json");
    }

    private static object ReadSaveFile(string path)
    {
        string json = File.ReadAllText(path);
        return JsonUtility.FromJson(json, RequireType("SaveData"));
    }

    private static void AssertSummary(
        object summary,
        int slotNumber,
        string state,
        int nextWave,
        int playerLevel)
    {
        Assert.That(ReadProperty<int>(summary, "SlotNumber"), Is.EqualTo(slotNumber));
        Assert.That(ReadProperty<object>(summary, "State").ToString(), Is.EqualTo(state));
        Assert.That(ReadProperty<int>(summary, "NextWave"), Is.EqualTo(nextWave));
        Assert.That(ReadProperty<int>(summary, "PlayerLevel"), Is.EqualTo(playerLevel));

        if (state == "ActiveRun")
        {
            Assert.That(ReadProperty<string>(summary, "UpdatedAtUtc"), Is.Not.Empty);
        }
    }

    private static void AssertRun(object run, int nextWave, int playerLevel)
    {
        Assert.That(run, Is.Not.Null);
        Assert.That(ReadProperty<int>(run, "NextWave"), Is.EqualTo(nextWave));
        Assert.That(ReadProperty<int>(run, "PlayerLevel"), Is.EqualTo(playerLevel));
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        Assert.That(target, Is.Not.Null);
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
