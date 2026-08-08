using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class DamageAttributionTests
{
    [Test]
    public void DamageInfo_CarriesAmountAndInstigator()
    {
        Type damageInfoType = ResolveType("DamageInfo");

        Assert.That(damageInfoType.IsValueType, Is.True, "DamageInfo 应使用值类型，避免伤害热路径产生托管分配。");

        ConstructorInfo constructor = damageInfoType.GetConstructor(
            new[] { typeof(float), typeof(GameObject) });
        PropertyInfo amountProperty = damageInfoType.GetProperty("Amount", BindingFlags.Instance | BindingFlags.Public);
        PropertyInfo instigatorProperty = damageInfoType.GetProperty("Instigator", BindingFlags.Instance | BindingFlags.Public);

        Assert.That(constructor, Is.Not.Null, "DamageInfo 缺少 (float, GameObject) 公共构造函数。");
        Assert.That(amountProperty, Is.Not.Null, "DamageInfo 缺少只读 Amount 属性。");
        Assert.That(instigatorProperty, Is.Not.Null, "DamageInfo 缺少只读 Instigator 属性。");

        GameObject instigator = new GameObject("DamageInstigator");
        try
        {
            object damageInfo = constructor.Invoke(new object[] { 12.5f, instigator });

            Assert.That(amountProperty.GetValue(damageInfo), Is.EqualTo(12.5f));
            Assert.That(instigatorProperty.GetValue(damageInfo), Is.SameAs(instigator));
            Assert.That(amountProperty.CanWrite, Is.False);
            Assert.That(instigatorProperty.CanWrite, Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instigator);
        }
    }

    [Test]
    public void IDamageable_UsesDamageInfoContract()
    {
        Type damageInfoType = ResolveType("DamageInfo");
        Type damageableType = ResolveType("IDamageable");

        MethodInfo attributedDamageMethod = FindPublicMethod(damageableType, "TakeDamage", damageInfoType);
        MethodInfo legacyInterfaceMethod = FindPublicMethod(damageableType, "TakeDamage", typeof(float));

        Assert.That(attributedDamageMethod, Is.Not.Null, "IDamageable 应统一接收 DamageInfo。");
        Assert.That(legacyInterfaceMethod, Is.Null, "TakeDamage(float) 只应保留在具体组件中。");
    }

    [Test]
    public void PlayerAndEnemy_KeepFloatCompatibilityOverloads()
    {
        Type damageInfoType = ResolveType("DamageInfo");
        Type playerControllerType = ResolveType("PlayerController");
        Type enemyBaseType = ResolveType("EnemyBase");

        Assert.That(FindPublicMethod(playerControllerType, "TakeDamage", damageInfoType), Is.Not.Null);
        Assert.That(FindPublicMethod(playerControllerType, "TakeDamage", typeof(float)), Is.Not.Null);
        Assert.That(FindPublicMethod(enemyBaseType, "TakeDamage", damageInfoType), Is.Not.Null);
        Assert.That(FindPublicMethod(enemyBaseType, "TakeDamage", typeof(float)), Is.Not.Null);
    }

    [Test]
    public void EnemyBase_ExposesInstigatorAndPoolLifecycleContracts()
    {
        Type damageInfoType = ResolveType("DamageInfo");
        Type enemyBaseType = ResolveType("EnemyBase");
        MethodInfo takeDamage = FindPublicMethod(enemyBaseType, "TakeDamage", damageInfoType);
        MethodInfo onPoolRent = enemyBaseType.GetMethod(
            "OnPoolRent",
            BindingFlags.Instance | BindingFlags.Public);
        PropertyInfo lastInstigator = enemyBaseType.GetProperty(
            "LastDamageInstigator",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.That(takeDamage, Is.Not.Null);
        Assert.That(onPoolRent, Is.Not.Null, "EnemyBase 必须保留对象池取出生命周期入口。");
        Assert.That(lastInstigator, Is.Not.Null, "EnemyBase 缺少只读 LastDamageInstigator 属性。");
        Assert.That(lastInstigator.PropertyType, Is.EqualTo(typeof(GameObject)));
        Assert.That(lastInstigator.CanWrite, Is.False);
    }

    [Test]
    public void EnemyStatusController_BurnReceivesOriginalInstigator()
    {
        Type statusControllerType = ResolveType("EnemyStatusController");
        MethodInfo applyBurn = statusControllerType.GetMethod(
            "ApplyBurn",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { typeof(float), typeof(float), typeof(GameObject) },
            null);

        Assert.That(applyBurn, Is.Not.Null,
            "灼烧必须保存最初施加者，才能正确判断持续伤害的最后一击归属。");
    }

    [Test]
    public void EnemyBase_RecordsOnlyEffectiveDamageAndClearsInstigatorOnPoolRent()
    {
        GameObject enemyObject = new GameObject("DamageAttributionEnemy");
        GameObject firstInstigator = new GameObject("FirstInstigator");
        GameObject ignoredInstigator = new GameObject("IgnoredInstigator");

        try
        {
            enemyObject.SetActive(false);
            Component enemy = enemyObject.AddComponent(ResolveType("FlyingRangedEnemy"));
            Type enemyType = enemy.GetType();
            InvokeNonPublic(enemyType, enemy, "Awake");
            Type damageInfoType = ResolveType("DamageInfo");
            MethodInfo takeDamage = FindPublicMethod(enemyType, "TakeDamage", damageInfoType);

            takeDamage.Invoke(enemy, new[] { CreateDamageInfo(damageInfoType, 10f, firstInstigator) });
            takeDamage.Invoke(enemy, new[] { CreateDamageInfo(damageInfoType, 0f, ignoredInstigator) });

            Assert.That(ReadProperty<GameObject>(enemyType, enemy, "LastDamageInstigator"), Is.SameAs(firstInstigator));

            enemyType.GetMethod("OnPoolRent", BindingFlags.Instance | BindingFlags.Public).Invoke(enemy, null);

            Assert.That(ReadProperty<GameObject>(enemyType, enemy, "LastDamageInstigator"), Is.Null);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(enemyObject);
            UnityEngine.Object.DestroyImmediate(firstInstigator);
            UnityEngine.Object.DestroyImmediate(ignoredInstigator);
        }
    }

    [Test]
    public void PowerExperienceReward_OnlyRewardsPlayerLastHitAndDoesNotRewardTwice()
    {
        GameObject playerObject = new GameObject("RewardPlayer");
        GameObject playerHitSource = new GameObject("PlayerHitSource");
        GameObject playerKilledEnemy = new GameObject("PlayerKilledEnemy");
        GameObject environmentKilledEnemy = new GameObject("EnvironmentKilledEnemy");

        try
        {
            playerHitSource.transform.SetParent(playerObject.transform);
            Component power = playerObject.AddComponent(ResolveType("Power"));
            Type powerType = power.GetType();
            Type enemyType = ResolveType("FlyingRangedEnemy");
            Type rewardType = ResolveType("PowerExperienceReward");
            Type damageInfoType = ResolveType("DamageInfo");

            playerKilledEnemy.SetActive(false);
            Component rewardedEnemy = playerKilledEnemy.AddComponent(enemyType);
            InvokeNonPublic(enemyType, rewardedEnemy, "Awake");
            Component rewardedExperience = playerKilledEnemy.AddComponent(rewardType);
            InvokeNonPublic(rewardType, rewardedExperience, "Awake");
            InvokeNonPublic(rewardType, rewardedExperience, "OnEnable");
            MethodInfo takeDamage = FindPublicMethod(enemyType, "TakeDamage", damageInfoType);
            takeDamage.Invoke(rewardedEnemy, new[] { CreateDamageInfo(damageInfoType, 100f, playerHitSource) });
            takeDamage.Invoke(rewardedEnemy, new[] { CreateDamageInfo(damageInfoType, 100f, playerHitSource) });

            Assert.That(ReadProperty<float>(powerType, power, "CurrentExperience"), Is.EqualTo(10f));

            environmentKilledEnemy.SetActive(false);
            Component unrewardedEnemy = environmentKilledEnemy.AddComponent(enemyType);
            InvokeNonPublic(enemyType, unrewardedEnemy, "Awake");
            Component unrewardedExperience = environmentKilledEnemy.AddComponent(rewardType);
            InvokeNonPublic(rewardType, unrewardedExperience, "Awake");
            InvokeNonPublic(rewardType, unrewardedExperience, "OnEnable");
            takeDamage.Invoke(unrewardedEnemy, new[] { CreateDamageInfo(damageInfoType, 100f, null) });

            Assert.That(ReadProperty<float>(powerType, power, "CurrentExperience"), Is.EqualTo(10f));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(environmentKilledEnemy);
            UnityEngine.Object.DestroyImmediate(playerKilledEnemy);
            UnityEngine.Object.DestroyImmediate(playerHitSource);
            UnityEngine.Object.DestroyImmediate(playerObject);
        }
    }

    private static object CreateDamageInfo(Type damageInfoType, float amount, GameObject instigator)
    {
        return damageInfoType.GetConstructor(new[] { typeof(float), typeof(GameObject) })
            .Invoke(new object[] { amount, instigator });
    }

    private static T ReadProperty<T>(Type ownerType, object target, string propertyName)
    {
        PropertyInfo property = ownerType.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"{ownerType.Name}.{propertyName} 属性不存在。");
        return (T)property.GetValue(target);
    }

    private static void InvokeNonPublic(Type ownerType, object target, string methodName)
    {
        MethodInfo method = ownerType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, $"{ownerType.Name}.{methodName} 方法不存在。");
        method.Invoke(target, null);
    }

    private static MethodInfo FindPublicMethod(Type ownerType, string methodName, Type parameterType)
    {
        return ownerType.GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { parameterType },
            null);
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

        Assert.Fail($"找不到类型 {typeName}。请确认脚本已经由 Unity 编译。");
        return null;
    }

}
