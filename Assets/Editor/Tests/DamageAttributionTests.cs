using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class DamageAttributionTests
{
    [Test]
    public void DamageInfo_CarriesAmountInstigatorAndDamageType()
    {
        Type damageInfoType = ResolveType("DamageInfo");
        Type damageType = ResolveType("DamageType");

        Assert.That(damageInfoType.IsValueType, Is.True, "DamageInfo 应使用值类型，避免伤害热路径产生托管分配。");
        Assert.That(damageType.IsEnum, Is.True, "DamageType 应为枚举。");

        object physical = Enum.Parse(damageType, "Physical");
        object magic = Enum.Parse(damageType, "Magic");
        object trueDamage = Enum.Parse(damageType, "True");
        ConstructorInfo constructor = damageInfoType.GetConstructor(
            new[] { typeof(float), typeof(GameObject), damageType });
        PropertyInfo amountProperty = damageInfoType.GetProperty("Amount", BindingFlags.Instance | BindingFlags.Public);
        PropertyInfo instigatorProperty = damageInfoType.GetProperty("Instigator", BindingFlags.Instance | BindingFlags.Public);
        PropertyInfo typeProperty = damageInfoType.GetProperty("Type", BindingFlags.Instance | BindingFlags.Public);

        Assert.That(physical, Is.Not.Null);
        Assert.That(magic, Is.Not.Null);
        Assert.That(trueDamage, Is.Not.Null);
        Assert.That(constructor, Is.Not.Null, "DamageInfo 缺少 (float, GameObject, DamageType) 公共构造函数。");
        Assert.That(amountProperty, Is.Not.Null, "DamageInfo 缺少只读 Amount 属性。");
        Assert.That(instigatorProperty, Is.Not.Null, "DamageInfo 缺少只读 Instigator 属性。");
        Assert.That(typeProperty, Is.Not.Null, "DamageInfo 缺少只读 Type 属性。");

        GameObject instigator = new GameObject("DamageInstigator");
        try
        {
            object damageInfo = constructor.Invoke(new[] { (object)12.5f, instigator, magic });

            Assert.That(amountProperty.GetValue(damageInfo), Is.EqualTo(12.5f));
            Assert.That(instigatorProperty.GetValue(damageInfo), Is.SameAs(instigator));
            Assert.That(typeProperty.GetValue(damageInfo), Is.EqualTo(magic));
            Assert.That(amountProperty.CanWrite, Is.False);
            Assert.That(instigatorProperty.CanWrite, Is.False);
            Assert.That(typeProperty.CanWrite, Is.False);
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

        Assert.That(FindPublicMethod(typeof(PlayerController), "TakeDamage", damageInfoType), Is.Not.Null);
        Assert.That(FindPublicMethod(typeof(PlayerController), "TakeDamage", typeof(float)), Is.Not.Null);
        Assert.That(FindPublicMethod(typeof(EnemyBase), "TakeDamage", damageInfoType), Is.Not.Null);
        Assert.That(FindPublicMethod(typeof(EnemyBase), "TakeDamage", typeof(float)), Is.Not.Null);
    }

    [Test]
    public void EnemyBase_StoresOnlyEffectiveInstigatorAndClearsItOnPoolRent()
    {
        Type damageInfoType = ResolveType("DamageInfo");
        Type damageType = ResolveType("DamageType");
        ConstructorInfo constructor = damageInfoType.GetConstructor(
            new[] { typeof(float), typeof(GameObject), damageType });
        MethodInfo takeDamage = FindPublicMethod(typeof(EnemyBase), "TakeDamage", damageInfoType);
        PropertyInfo lastInstigator = typeof(EnemyBase).GetProperty(
            "LastDamageInstigator",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.That(constructor, Is.Not.Null);
        Assert.That(takeDamage, Is.Not.Null);
        Assert.That(lastInstigator, Is.Not.Null, "EnemyBase 缺少只读 LastDamageInstigator 属性。");
        Assert.That(lastInstigator.PropertyType, Is.EqualTo(typeof(GameObject)));
        Assert.That(lastInstigator.CanWrite, Is.False);

        GameObject enemyObject = new GameObject("DamageAttributionEnemy");
        GameObject firstInstigator = new GameObject("FirstInstigator");
        GameObject ignoredInstigator = new GameObject("IgnoredInstigator");
        try
        {
            TestEnemy enemy = enemyObject.AddComponent<TestEnemy>();
            object physical = Enum.Parse(damageType, "Physical");
            object validDamage = constructor.Invoke(new[] { (object)10f, firstInstigator, physical });
            object zeroDamage = constructor.Invoke(new[] { (object)0f, ignoredInstigator, physical });

            takeDamage.Invoke(enemy, new[] { validDamage });
            Assert.That(lastInstigator.GetValue(enemy), Is.SameAs(firstInstigator));

            takeDamage.Invoke(enemy, new[] { zeroDamage });
            Assert.That(lastInstigator.GetValue(enemy), Is.SameAs(firstInstigator),
                "无效伤害不应覆盖最后一次有效伤害来源。");

            enemy.OnPoolRent();
            Assert.That(lastInstigator.GetValue(enemy), Is.Null, "对象池复用时必须清空上一条生命的伤害来源。");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(enemyObject);
            UnityEngine.Object.DestroyImmediate(firstInstigator);
            UnityEngine.Object.DestroyImmediate(ignoredInstigator);
        }
    }

    [Test]
    public void EnemyStatusController_BurnReceivesOriginalInstigator()
    {
        MethodInfo applyBurn = typeof(EnemyStatusController).GetMethod(
            "ApplyBurn",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new[] { typeof(float), typeof(float), typeof(GameObject) },
            null);

        Assert.That(applyBurn, Is.Not.Null,
            "灼烧必须保存最初施加者，才能正确判断持续伤害的最后一击归属。");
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

    private sealed class TestEnemy : EnemyBase
    {
    }
}
