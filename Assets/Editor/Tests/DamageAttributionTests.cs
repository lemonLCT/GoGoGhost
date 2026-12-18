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
    public void KillCount_CreditsOnlyPlayerFinalBlowOncePerLifeAndRestoresCheckpoint()
    {
        var playerObject = new GameObject("KillCountPlayer");
        var source = new GameObject("KillSource");
        var victim = new GameObject("Victim");
        try
        {
            playerObject.SetActive(false);
            source.transform.SetParent(playerObject.transform);
            var playerType = ResolveType("PlayerController");
            var player = playerObject.AddComponent(playerType);
            var type = ResolveType("FlyingRangedEnemy");
            victim.SetActive(false);
            var enemy = victim.AddComponent(type);
            InvokeNonPublic(type, enemy, "Awake");
            var info = ResolveType("DamageInfo");
            var take = FindPublicMethod(type, "TakeDamage", info);
            void Hit(float damage, GameObject instigator) =>
                take.Invoke(enemy, new[] { CreateDamageInfo(info, damage, instigator) });
            int Count() => ReadProperty<int>(playerType, player, "KillCount");

            Assert.That(Count(), Is.Zero);
            Hit(20f, source);
            Hit(100f, null);
            Assert.That(Count(), Is.Zero);
            type.GetMethod("OnPoolRent").Invoke(enemy, null);
            Hit(100f, source);
            Hit(100f, source);
            Assert.That(Count(), Is.EqualTo(1));
            type.GetMethod("OnPoolRent").Invoke(enemy, null);
            Hit(100f, playerObject);
            Assert.That(Count(), Is.EqualTo(2));
            var save = playerType.GetMethod("CaptureSaveData").Invoke(player, null);
            playerType.GetMethod("ResetRunStats").Invoke(player, null);
            Assert.That(Count(), Is.Zero);
            var restore = playerType.GetMethod("RestoreSaveData");
            restore.Invoke(player, new[] { JsonUtility.FromJson(JsonUtility.ToJson(save), save.GetType()) });
            Assert.That(Count(), Is.EqualTo(2));
            restore.Invoke(player, new[] { JsonUtility.FromJson("{\"currentHealth\":75}", save.GetType()) });
            Assert.That(Count(), Is.Zero);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(victim);
            UnityEngine.Object.DestroyImmediate(playerObject);
        }
    }

    [Test]
    public void HomingExplosionAndMelee_UseFlyingBodyWithoutCountingChildSensors()
    {
        var origin = new Vector3(13400f, 2000f, -4220f);
        var victim = new GameObject("FlyingBody");
        var weapon = new GameObject("Weapon");
        var missile = new GameObject("Homing", typeof(SphereCollider));
        var rocket = new GameObject("Rocket", typeof(SphereCollider));
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
        try
        {
            victim.transform.position = origin + Vector3.forward * 1.6f;
            weapon.transform.position = missile.transform.position = rocket.transform.position = origin;
            var body = victim.AddComponent<BoxCollider>();
            body.isTrigger = true;
            var enemy = victim.AddComponent(ResolveType("FlyingRangedEnemy"));
            InvokeNonPublic(enemy.GetType(), enemy, "Awake");
            for (int i = 0; i < 20; i++)
            {
                var sensor = new GameObject("Sensor");
                sensor.transform.SetParent(victim.transform, false);
                sensor.transform.localPosition = Vector3.back * (0.1f + 0.01f * i);
                sensor.AddComponent<BoxCollider>().isTrigger = true;
            }
            Physics.SyncTransforms();
            var homing = missile.AddComponent(ResolveType("HomingMagicProjectile"));
            homing.GetType().GetMethod("InitializeMagic").Invoke(homing, new object[]
                { 10f, 45f, 4f, (LayerMask)(-1), weapon.transform, 5f, 90f, 0f, null });
            Assert.That(homing.GetType().GetField("targetCollider", instance).GetValue(homing), Is.SameAs(body));

            var explosive = rocket.AddComponent(ResolveType("RocketProjectile"));
            explosive.GetType().GetMethod("Initialize").Invoke(explosive,
                new object[] { 10f, 3f, 45f, 4f, (LayerMask)(-1), weapon.transform });
            explosive.GetType().GetMethod("DamageTargetsInRadius", instance).Invoke(explosive, new object[] { origin });
            Assert.That(ReadProperty<float>(enemy.GetType(), enemy, "CurrentHealth"), Is.EqualTo(90f));

            var melee = weapon.AddComponent(ResolveType("MeleeWeapon"));
            InvokeNonPublic(melee.GetType(), melee, "FireShot");
            Assert.That(ReadProperty<float>(enemy.GetType(), enemy, "CurrentHealth"), Is.EqualTo(10f));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(rocket);
            UnityEngine.Object.DestroyImmediate(missile);
            UnityEngine.Object.DestroyImmediate(weapon);
            UnityEngine.Object.DestroyImmediate(victim);
        }
    }

    [Test]
    public void PiercingShot_IgnoresSensorsAndRepeatedContactsUntilRentedAgain()
    {
        var victim = new GameObject("PierceTarget");
        var projectile = new GameObject("PierceBullet", typeof(SphereCollider));
        var sensor = new GameObject("PickupSensor", typeof(BoxCollider));
        try
        {
            victim.SetActive(false);
            var body = victim.AddComponent<BoxCollider>();
            body.isTrigger = true;
            var enemy = victim.AddComponent(ResolveType("FlyingRangedEnemy"));
            InvokeNonPublic(enemy.GetType(), enemy, "Awake");
            victim.SetActive(true);
            var pickup = sensor.GetComponent<BoxCollider>();
            pickup.isTrigger = true;
            sensor.transform.SetParent(victim.transform);
            var bullet = projectile.AddComponent(ResolveType("Bullet"));
            var setup = bullet.GetType().GetMethod("Initialize", new[] { typeof(float), typeof(float),
                typeof(float), typeof(LayerMask), typeof(Transform), typeof(int) });
            var enter = ResolveType("Projectile").GetMethod("OnTriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int life = 1; life <= 2; life++)
            {
                bullet.GetType().GetMethod("OnPoolRent").Invoke(bullet, null);
                setup.Invoke(bullet, new object[] { 10f, 200f, 3f, (LayerMask)(-1), null, 3 });
                enter.Invoke(bullet, new object[] { pickup });
                Assert.That(ReadProperty<float>(enemy.GetType(), enemy, "CurrentHealth"), Is.EqualTo(110f - life * 10f));
                enter.Invoke(bullet, new object[] { body });
                enter.Invoke(bullet, new object[] { body });
                Assert.That(ReadProperty<float>(enemy.GetType(), enemy, "CurrentHealth"), Is.EqualTo(100f - life * 10f));
                bullet.GetType().GetMethod("OnPoolReturn").Invoke(bullet, null);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(victim);
            UnityEngine.Object.DestroyImmediate(projectile);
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
