using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class SaveLifecyclePlayModeTests
{
    private string saveDirectory;
    private Component gameRoot;
    private Component saveManager;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
        yield return SceneManager.LoadSceneAsync("MainMenuScene", LoadSceneMode.Single);
        yield return null;

        gameRoot = FindActiveComponent(ResolveType("GameRoot"));
        Assert.That(gameRoot, Is.Not.Null);
        saveManager = ReadProperty<Component>(gameRoot, "Save");
        Component dataManager = ReadProperty<Component>(gameRoot, "Data");
        Component inventoryManager = ReadProperty<Component>(gameRoot, "Inventory");

        saveDirectory = Path.Combine(
            Application.temporaryCachePath,
            nameof(SaveLifecyclePlayModeTests),
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(saveDirectory);
        InvokeExact(
            saveManager,
            "Init",
            new[]
            {
                ResolveType("DataManager"),
                ResolveType("InventoryManager"),
                typeof(string)
            },
            dataManager,
            inventoryManager,
            saveDirectory);
        InvokePublic(saveManager, "SelectSlot", 1);
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(saveDirectory) && Directory.Exists(saveDirectory))
        {
            Directory.Delete(saveDirectory, true);
        }
    }

    [UnityTest]
    public IEnumerator CheckpointReload_RestoresWaveWeaponAmmoAndCards_ThenVictoryClearsRun()
    {
        yield return LoadCombatSceneAndWaitForCheckpoint(1);

        Type cardInventoryType = ResolveType("WeaponCardInventory");
        Type cardSlotsType = ResolveType("WeaponCardSlots");
        Component weaponController = FindActiveComponent(ResolveType("PlayerWeaponController"));
        Component cardInventory = weaponController.GetComponent(cardInventoryType);
        Component currentWeapon = ReadProperty<Component>(weaponController, "CurrentWeapon");
        Component slots = currentWeapon.GetComponent(cardSlotsType);
        ScriptableObject powerCard = Resources.Load<ScriptableObject>(
            "GameData/WeaponCards/PowerCard");
        ScriptableObject urgencyCard = Resources.Load<ScriptableObject>(
            "GameData/WeaponCards/UrgencyCard");

        Assert.That(powerCard, Is.Not.Null);
        Assert.That(urgencyCard, Is.Not.Null);
        Assert.That((bool)InvokePublic(slots, "TrySetCardAt", 1, powerCard, null), Is.True);
        InvokePublic(cardInventory, "AddCard", urgencyCard);
        InvokePublic(currentWeapon, "RestoreAmmo", 7);

        Component spawner = FindActiveComponent(ResolveType("EnemySpawner"));
        SetPrivateField(spawner, "nextWaveDelay", 0f);
        yield return WaitForActiveEnemies();

        Type enemyType = ResolveType("EnemyBase");
        Component player = FindActiveComponent(ResolveType("PlayerController"));
        Assert.That(ReadProperty<int>(player, "KillCount"), Is.Zero);
        Component victim = FindActiveComponent(enemyType);
        Type damageType = ResolveType("DamageInfo");
        object fatal = Activator.CreateInstance(damageType, 10000f, player.gameObject);
        enemyType.GetMethod("TakeDamage", new[] { damageType }).Invoke(victim, new[] { fatal });
        Assert.That(ReadProperty<int>(player, "KillCount"), Is.EqualTo(1));
        GameObject[] sceneObjects = UnityEngine.Object.FindObjectsByType<GameObject>();
        for (int i = 0; i < sceneObjects.Length; i++)
        {
            if (sceneObjects[i].GetComponent(enemyType) != null)
            {
                sceneObjects[i].SetActive(false);
            }
        }

        for (int frame = 0; frame < 180; frame++)
        {
            if (TryLoadActiveRun(out object checkpoint)
                && ReadProperty<int>(checkpoint, "NextWave") == 2
                && ReadProperty<int>(spawner, "CurrentWave") == 2)
            {
                break;
            }

            yield return null;
        }

        Assert.That(TryLoadActiveRun(out object waveTwoSave), Is.True);
        Assert.That(ReadProperty<int>(waveTwoSave, "NextWave"), Is.EqualTo(2));
        Assert.That(ReadProperty<int>(ReadProperty<object>(waveTwoSave, "Player"), "KillCount"), Is.EqualTo(1));
        object weaponSave = ReadProperty<object>(waveTwoSave, "Weapon");
        Assert.That(ReadProperty<int>(weaponSave, "CurrentAmmo"), Is.EqualTo(7));
        Assert.That(ReadListProperty(weaponSave, "EquippedCards").Count, Is.EqualTo(1));
        Assert.That(ReadListProperty(weaponSave, "StoredCardIds"),
            Is.EqualTo(new[] { "urgency" }));

        yield return LoadCombatSceneAndWaitForCheckpoint(2);
        player = FindActiveComponent(ResolveType("PlayerController"));
        Assert.That(ReadProperty<int>(player, "KillCount"), Is.EqualTo(1));

        weaponController = FindActiveComponent(ResolveType("PlayerWeaponController"));
        cardInventory = weaponController.GetComponent(cardInventoryType);
        currentWeapon = ReadProperty<Component>(weaponController, "CurrentWeapon");
        slots = currentWeapon.GetComponent(cardSlotsType);
        spawner = FindActiveComponent(ResolveType("EnemySpawner"));

        object weaponInfo = ReadProperty<object>(currentWeapon, "WeaponInfo");
        Assert.That(ReadProperty<int>(spawner, "CurrentWave"), Is.EqualTo(2));
        Assert.That(ReadProperty<string>(weaponInfo, "ItemID"),
            Is.EqualTo("weapon_gun_automaticrifle"));
        Assert.That(ReadProperty<int>(currentWeapon, "CurrentAmmoCount"), Is.EqualTo(7));
        Assert.That(ReadProperty<string>(InvokePublic(slots, "GetCardAt", 1), "Id"),
            Is.EqualTo("power"));
        Assert.That(ReadProperty<string>(InvokePublic(cardInventory, "GetCardAt", 0), "Id"),
            Is.EqualTo("urgency"));

        Component runManager = FindActiveComponent(ResolveType("RunManager"));
        int totalWaves = ReadProperty<int>(spawner, "TotalWaves");
        InvokePrivate(runManager, "HandleWaveCompleted", totalWaves);
        yield return null;

        Component gameManager = ReadProperty<Component>(gameRoot, "Game");
        Assert.That(ReadProperty<object>(gameManager, "CurrentState").ToString(),
            Is.EqualTo("GameOver"));
        Assert.That(TryLoadActiveRun(out _), Is.False);
        AssertFirstSlotState("NoActiveRun");
    }

    [UnityTest]
    public IEnumerator PlayerHud_RefreshesOnKillReopenAndReset()
    {
        yield return SceneManager.LoadSceneAsync("Scene_Demo", LoadSceneMode.Single);
        yield return WaitForActiveEnemies();
        yield return null;

        var player = FindActiveComponent(ResolveType("PlayerController"));
        var textType = ResolveType("TMPro.TMP_Text");
        var label = Array.Find(UnityEngine.Object.FindObjectsByType(textType), item => item.name == "KillNums") as Component;
        Assert.That(label, Is.Not.Null);
        var panel = label.GetComponentInParent(ResolveType("Panel"));
        string Text() => ReadProperty<string>(label, "text");
        Assert.That(Text(), Is.EqualTo("击杀 0"));

        var enemyType = ResolveType("EnemyBase");
        var damageType = ResolveType("DamageInfo");
        var enemies = UnityEngine.Object.FindObjectsByType(enemyType);
        Assert.That(enemies.Length, Is.GreaterThanOrEqualTo(2));
        void Kill(UnityEngine.Object enemy) => enemyType.GetMethod("TakeDamage", new[] { damageType })
            .Invoke(enemy, new[] { Activator.CreateInstance(damageType, 10000f, player.gameObject) });

        Kill(enemies[0]);
        Assert.That(Text(), Is.EqualTo("击杀 1"));
        panel.gameObject.SetActive(false);
        Kill(enemies[1]);
        Assert.That(Text(), Is.EqualTo("击杀 1"));
        panel.gameObject.SetActive(true);
        Assert.That(Text(), Is.EqualTo("击杀 2"));
        InvokePublic(player, "ResetRunStats");
        Assert.That(Text(), Is.EqualTo("击杀 0"));
    }

    [UnityTest]
    public IEnumerator NewRun_PlayerDefeat_ClearsActiveRun()
    {
        yield return LoadCombatSceneAndWaitForCheckpoint(1);

        Component player = FindActiveComponent(ResolveType("PlayerController"));
        InvokeExact(player, "TakeDamage", new[] { typeof(float) }, 100000f);
        yield return null;

        Component gameManager = ReadProperty<Component>(gameRoot, "Game");
        Assert.That(ReadProperty<object>(gameManager, "CurrentState").ToString(),
            Is.EqualTo("GameOver"));
        Assert.That(TryLoadActiveRun(out _), Is.False);
        AssertFirstSlotState("NoActiveRun");
    }

    private IEnumerator LoadCombatSceneAndWaitForCheckpoint(int expectedWave)
    {
        Time.timeScale = 1f;
        yield return SceneManager.LoadSceneAsync("TestScene", LoadSceneMode.Single);

        for (int frame = 0; frame < 180; frame++)
        {
            Component spawner = FindActiveComponent(ResolveType("EnemySpawner"));
            if (spawner != null
                && ReadProperty<int>(spawner, "CurrentWave") == expectedWave
                && TryLoadActiveRun(out object runData)
                && ReadProperty<int>(runData, "NextWave") == expectedWave)
            {
                yield break;
            }

            yield return null;
        }

        Assert.Fail($"战斗场景未在预期时间内进入第 {expectedWave} 波检查点。");
    }

    private static IEnumerator WaitForActiveEnemies()
    {
        Type enemyType = ResolveType("EnemyBase");
        for (int frame = 0; frame < 180; frame++)
        {
            if (FindActiveComponent(enemyType) != null)
            {
                yield break;
            }

            yield return null;
        }

        Assert.Fail("第 1 波没有生成可用于完成波次的敌人。");
    }

    private bool TryLoadActiveRun(out object runData)
    {
        MethodInfo method = saveManager.GetType().GetMethod(
            "TryLoadActiveRun",
            BindingFlags.Instance | BindingFlags.Public);
        object[] arguments = { null };
        bool loaded = (bool)method.Invoke(saveManager, arguments);
        runData = arguments[0];
        return loaded;
    }

    private void AssertFirstSlotState(string expectedState)
    {
        Array summaries = (Array)InvokePublic(saveManager, "GetSlotSummaries");
        object summary = summaries.GetValue(0);
        Assert.That(ReadProperty<object>(summary, "State").ToString(),
            Is.EqualTo(expectedState));
    }

    private static Component FindActiveComponent(Type componentType)
    {
        GameObject[] gameObjects = UnityEngine.Object.FindObjectsByType<GameObject>();
        for (int i = 0; i < gameObjects.Length; i++)
        {
            Component component = gameObjects[i].GetComponent(componentType);
            if (component != null)
            {
                return component;
            }
        }

        return null;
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
        Assert.That(property, Is.Not.Null, $"{target.GetType().Name}.{propertyName} 不存在。");
        return (T)property.GetValue(target);
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null);
        field.SetValue(target, value);
    }

    private static object InvokePublic(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"{target.GetType().Name}.{methodName} 不存在。");
        return method.Invoke(target, arguments);
    }

    private static object InvokeExact(
        object target,
        string methodName,
        Type[] parameterTypes,
        params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public,
            null,
            parameterTypes,
            null);
        Assert.That(method, Is.Not.Null, $"{target.GetType().Name}.{methodName} 不存在。");
        return method.Invoke(target, arguments);
    }

    private static object InvokePrivate(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        return method.Invoke(target, arguments);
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
