using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PowerUpgradePlayModeTests
{
    private string saveDirectory;

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(saveDirectory) && Directory.Exists(saveDirectory))
            Directory.Delete(saveDirectory, true);
    }

    [UnityTest]
    public IEnumerator TestScene_KillUpgradeChoiceAndDeferredVictoryFlowWorksEndToEnd()
    {
        yield return SceneManager.LoadSceneAsync("MainMenuScene", LoadSceneMode.Single);
        yield return null;
        // RunManager.Start 会读写首个检查点，必须在进入战斗前切换到本次测试目录。
        Component root = GameObject.Find("GameRootManager").GetComponent(ResolveType("GameRoot"));
        Component save = ReadProperty<Component>(root.GetType(), root, "Save");
        saveDirectory = Path.Combine(Application.temporaryCachePath, nameof(PowerUpgradePlayModeTests), Guid.NewGuid().ToString("N"));
        InvokePublic(save.GetType(), save, "Init",
            ReadProperty<Component>(root.GetType(), root, "Data"),
            ReadProperty<Component>(root.GetType(), root, "Inventory"),
            saveDirectory);

        yield return SceneManager.LoadSceneAsync("TestScene", LoadSceneMode.Single);
        yield return null;
        yield return null;

        Type powerType = ResolveType("Power");
        Type enemyType = ResolveType("EnemyBase");
        Type damageInfoType = ResolveType("DamageInfo");
        Type gameManagerType = ResolveType("GameManager");
        Type spawnerType = ResolveType("EnemySpawner");
        Type rewardType = ResolveType("PowerExperienceReward");
        Type upgradePanelType = ResolveType("PowerUpgradePanel");

        GameObject player = GameObject.Find("Player");
        GameObject spawnerObject = GameObject.Find("EnemySpawner");
        GameObject gameRoot = GameObject.Find("GameRootManager");
        Assert.That(player, Is.Not.Null);
        Assert.That(spawnerObject, Is.Not.Null);
        Assert.That(gameRoot, Is.Not.Null);

        Component power = player.GetComponent(powerType);
        Component spawner = spawnerObject.GetComponent(spawnerType);
        Component gameManager = gameRoot.GetComponentInChildren(gameManagerType, true);
        Assert.That(power, Is.Not.Null);
        Assert.That(spawner, Is.Not.Null);
        Assert.That(gameManager, Is.Not.Null);

        SetPrivateField(spawnerType, spawner, "nextWaveDelay", 0f);

        float maxHealthBefore = ReadProperty<float>(ResolveType("PlayerController"), player.GetComponent(ResolveType("PlayerController")), "MaxHealth");
        float damageBefore = ReadProperty<float>(ResolveType("PlayerController"), player.GetComponent(ResolveType("PlayerController")), "OutgoingDamageMultiplier");
        float fireRateBefore = ReadProperty<float>(ResolveType("PlayerController"), player.GetComponent(ResolveType("PlayerController")), "WeaponFireRateMultiplier");
        float moveSpeedBefore = ReadProperty<float>(ResolveType("PlayerController"), player.GetComponent(ResolveType("PlayerController")), "MoveSpeedMultiplier");

        Component firstEnemy = null;
        for (int frame = 0; frame < 60 && firstEnemy == null; frame++)
        {
            firstEnemy = FindActiveEnemy(enemyType);
            if (firstEnemy == null)
            {
                yield return null;
            }
        }

        Assert.That(firstEnemy, Is.Not.Null);
        KillEnemy(firstEnemy, enemyType, damageInfoType, player);

        Assert.That(ReadProperty<int>(powerType, power, "Level"), Is.EqualTo(1));
        Assert.That(ReadProperty<float>(powerType, power, "CurrentExperience"), Is.EqualTo(10f));
        Assert.That(ReadProperty<float>(powerType, power, "ExperienceToNextLevel"), Is.EqualTo(20f));

        Component secondEnemy = null;
        for (int frame = 0; frame < 60 && secondEnemy == null; frame++)
        {
            yield return null;
            secondEnemy = FindActiveEnemy(enemyType);
        }

        Assert.That(secondEnemy, Is.Not.Null);
        KillEnemy(secondEnemy, enemyType, damageInfoType, player);

        Assert.That(ReadProperty<int>(powerType, power, "Level"), Is.EqualTo(2));
        Assert.That(ReadProperty<bool>(powerType, power, "IsChoosingUpgrade"), Is.True);
        Assert.That(ReadProperty<object>(gameManagerType, gameManager, "CurrentState").ToString(), Is.EqualTo("ChoosingUpgrade"));
        Assert.That(Time.timeScale, Is.EqualTo(0f));

        GameObject upgradePanel = FindActiveObjectWithComponent(upgradePanelType);
        Assert.That(upgradePanel, Is.Not.Null);
        Transform upgradeRoot = FindDescendant(upgradePanel.transform, "PowerUpgradeRoot");
        Transform firstOption = FindDescendant(upgradePanel.transform, "PowerOption1");
        Assert.That(upgradeRoot.gameObject.activeSelf, Is.True);
        Assert.That(firstOption, Is.Not.Null);

        firstOption.GetComponent<Button>().onClick.Invoke();
        yield return null;

        Assert.That(ReadProperty<bool>(powerType, power, "IsChoosingUpgrade"), Is.False);
        Assert.That(ReadProperty<object>(gameManagerType, gameManager, "CurrentState").ToString(), Is.EqualTo("Playing"));
        Assert.That(Time.timeScale, Is.EqualTo(1f));
        Assert.That(upgradePanel.activeSelf, Is.False);

        Component playerController = player.GetComponent(ResolveType("PlayerController"));
        bool anyUpgradeApplied =
            ReadProperty<float>(playerController.GetType(), playerController, "MaxHealth") > maxHealthBefore ||
            ReadProperty<float>(playerController.GetType(), playerController, "OutgoingDamageMultiplier") > damageBefore ||
            ReadProperty<float>(playerController.GetType(), playerController, "WeaponFireRateMultiplier") > fireRateBefore ||
            ReadProperty<float>(playerController.GetType(), playerController, "MoveSpeedMultiplier") > moveSpeedBefore;
        Assert.That(anyUpgradeApplied, Is.True);

        InvokePublic(powerType, power, "AddExperience", 30f);
        Assert.That(ReadProperty<float>(powerType, power, "CurrentExperience"), Is.EqualTo(30f));

        Component finalEnemy = null;
        for (int frame = 0; frame < 60 && finalEnemy == null; frame++)
        {
            yield return null;
            finalEnemy = FindActiveEnemy(enemyType);
        }

        Assert.That(finalEnemy, Is.Not.Null);
        Component finalReward = finalEnemy.GetComponent(rewardType);
        Assert.That(finalReward, Is.Not.Null);
        InvokePublic(rewardType, finalReward, "SetExperience", 70f);
        KillEnemy(finalEnemy, enemyType, damageInfoType, player);
        yield return null;

        Assert.That(ReadProperty<int>(powerType, power, "Level"), Is.EqualTo(4));
        Assert.That(ReadProperty<object>(gameManagerType, gameManager, "CurrentState").ToString(), Is.EqualTo("ChoosingUpgrade"));
        Assert.That(upgradePanel.activeSelf, Is.True);
        Assert.That(upgradeRoot.gameObject.activeSelf, Is.True);

        firstOption.GetComponent<Button>().onClick.Invoke();
        yield return null;

        Assert.That(ReadProperty<bool>(powerType, power, "IsChoosingUpgrade"), Is.True);
        Assert.That(ReadProperty<object>(gameManagerType, gameManager, "CurrentState").ToString(), Is.EqualTo("ChoosingUpgrade"));
        Assert.That(upgradePanel.activeSelf, Is.True);

        firstOption.GetComponent<Button>().onClick.Invoke();
        yield return null;

        Assert.That(ReadProperty<object>(gameManagerType, gameManager, "CurrentState").ToString(), Is.EqualTo("GameOver"));
        Assert.That(Time.timeScale, Is.EqualTo(0f));
        Assert.That(upgradePanel.activeSelf, Is.False);
    }

    private static void KillEnemy(Component enemy, Type enemyType, Type damageInfoType, GameObject player)
    {
        object damageInfo = damageInfoType
            .GetConstructor(new[] { typeof(float), typeof(GameObject) })
            .Invoke(new object[] { 100000f, player });
        MethodInfo takeDamage = enemyType.GetMethod(
            "TakeDamage",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { damageInfoType },
            null);
        takeDamage.Invoke(enemy, new[] { damageInfo });
    }

    private static Component FindActiveEnemy(Type enemyType)
    {
        GameObject[] gameObjects = UnityEngine.Object.FindObjectsByType<GameObject>();
        for (int i = 0; i < gameObjects.Length; i++)
        {
            Component enemy = gameObjects[i].GetComponent(enemyType);
            if (enemy != null && ReadProperty<bool>(enemyType, enemy, "IsAlive"))
            {
                return enemy;
            }
        }

        return null;
    }

    private static GameObject FindActiveObjectWithComponent(Type componentType)
    {
        GameObject[] gameObjects = UnityEngine.Object.FindObjectsByType<GameObject>();
        for (int i = 0; i < gameObjects.Length; i++)
        {
            if (gameObjects[i].GetComponent(componentType) != null)
            {
                return gameObjects[i];
            }
        }

        return null;
    }

    private static Transform FindDescendant(Transform root, string objectName)
    {
        Transform[] descendants = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            if (descendants[i].name == objectName)
            {
                return descendants[i];
            }
        }

        return null;
    }

    private static T ReadProperty<T>(Type ownerType, object target, string propertyName)
    {
        PropertyInfo property = ownerType.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"{ownerType.Name}.{propertyName} 属性不存在。");
        return (T)property.GetValue(target);
    }

    private static void SetPrivateField(Type ownerType, object target, string fieldName, object value)
    {
        FieldInfo field = ownerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{ownerType.Name}.{fieldName} 字段不存在。");
        field.SetValue(target, value);
    }

    private static object InvokePublic(Type ownerType, object target, string methodName, params object[] arguments)
    {
        Type[] argumentTypes = new Type[arguments.Length];
        for (int i = 0; i < arguments.Length; i++)
        {
            argumentTypes[i] = arguments[i].GetType();
        }

        MethodInfo method = ownerType.GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public,
            null,
            argumentTypes,
            null);
        Assert.That(method, Is.Not.Null, $"{ownerType.Name}.{methodName} 方法不存在。");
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
