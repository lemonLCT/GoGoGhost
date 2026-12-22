using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class WeaponCardSaveTests
{
    [TearDown]
    public void TearDown()
    {
        GameObject[] gameObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < gameObjects.Length; i++)
        {
            if (gameObjects[i] != null
                && gameObjects[i].name.StartsWith("WeaponSaveTest", StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(gameObjects[i]);
            }
        }

        ScriptableObject[] assets = Resources.FindObjectsOfTypeAll<ScriptableObject>();
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] != null
                && assets[i].name.StartsWith("WeaponSaveTest", StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(assets[i]);
            }
        }
    }

    [Test]
    public void WeaponSaveData_JsonRoundTrip_PreservesWeaponAmmoAndCardIds()
    {
        object source = CreateWeaponSave(
            "automatic_rifle",
            17,
            CreateCardSlotSave(0, "power"),
            CreateCardSlotSave(2, "split"));
        IList storedCardIds = ReadListProperty(source, "StoredCardIds");
        storedCardIds.Add("urgency");

        string json = JsonUtility.ToJson(source);
        object restored = JsonUtility.FromJson(json, RequireType("WeaponSaveData"));
        IList equippedCards = ReadListProperty(restored, "EquippedCards");
        storedCardIds = ReadListProperty(restored, "StoredCardIds");

        Assert.That(ReadProperty<string>(restored, "WeaponId"), Is.EqualTo("automatic_rifle"));
        Assert.That(ReadProperty<int>(restored, "CurrentAmmo"), Is.EqualTo(17));
        Assert.That(equippedCards.Count, Is.EqualTo(2));
        Assert.That(ReadProperty<int>(equippedCards[1], "SlotIndex"), Is.EqualTo(2));
        Assert.That(ReadProperty<string>(equippedCards[1], "CardId"), Is.EqualTo("split"));
        Assert.That(storedCardIds, Is.EqualTo(new[] { "urgency" }));
    }

    [Test]
    public void WeaponRestore_UsesOnlyItemAndCardLookups()
    {
        Type catalog = RequireType("IWeaponCatalog");
        Type cards = RequireType("IWeaponCardLookup");
        Assert.That(cards.IsAssignableFrom(catalog), Is.True);
        Assert.That(catalog.IsAssignableFrom(RequireType("DataManager")), Is.True);
        Assert.That(cards.IsAssignableFrom(RequireType("WeaponCardDatabase")), Is.True);
        Assert.That(RequireType("PlayerWeaponController").GetMethod("RestoreSaveData").GetParameters()[1].ParameterType,
            Is.EqualTo(catalog));
        foreach (string name in new[] { "WeaponCardSlots", "WeaponCardInventory" })
            Assert.That(RequireType(name).GetMethod("RestoreSaveData").GetParameters()[1].ParameterType,
                Is.EqualTo(cards), name);
    }

    [Test]
    public void DataManager_RebuildUsesNewEntriesWithoutChangingIds()
    {
        ScriptableObject oldCard = CreateCard("PowerCard", "power");
        ScriptableObject cards = CreateCardDatabase(oldCard);
        ScriptableObject oldItem = CreateWeaponInfo("rifle");
        Component data = CreateDataManager(oldItem, cards);
        ScriptableObject items = (ScriptableObject)ReadField(data, "itemDatabase");
        object oldItems = ReadField(items, "index");
        object oldCards = ReadField(cards, "index");

        ScriptableObject newItem = CreateWeaponInfo("rifle");
        ScriptableObject newCard = CreateCard("SplitCard", "power");
        ((IList)ReadField(items, "allItems"))[0] = newItem;
        ((IList)ReadField(cards, "allCards"))[0] = newCard;

        Assert.That(Invoke(data, "GetItem", "rifle"), Is.SameAs(oldItem));
        Assert.That(Invoke(cards, "GetCardOrDefault", "power"), Is.SameAs(oldCard));
        Invoke(items, "Init");
        Invoke(cards, "Init");
        Assert.That(Invoke(oldItems, "GetItemOrDefault", "rifle"), Is.SameAs(oldItem));
        Assert.That(Invoke(oldCards, "GetCardOrDefault", "power"), Is.SameAs(oldCard));

        object[] itemArgs = { "rifle", null };
        object[] cardArgs = { "power", null };
        Assert.That(Invoke(data, "TryGetItem", itemArgs), Is.True);
        Assert.That(itemArgs[1], Is.SameAs(newItem));
        Assert.That(Invoke(data, "TryGetWeaponCard", cardArgs), Is.True);
        Assert.That(cardArgs[1], Is.SameAs(newCard));
        Assert.That(Invoke(items, "GetItemOrDefault", "missing"), Is.Null);
        Assert.That(Invoke(cards, "GetCardOrDefault", string.Empty), Is.Null);
        Assert.That(ReadProperty<string>(oldItem, "ItemID"), Is.EqualTo("rifle"));
        Assert.That(ReadProperty<string>(oldCard, "Id"), Is.EqualTo("power"));
    }

    [Test]
    public void ItemDatabase_InvalidEntriesKeepFirstAndBlockStartup()
    {
        ScriptableObject first = CreateWeaponInfo("rifle");
        Component data = CreateDataManager(first, CreateCardDatabase(CreateCard("PowerCard", "power")));
        IList entries = (IList)ReadField(ReadField(data, "itemDatabase"), "allItems");
        entries.Add(null);
        entries.Add(CreateWeaponInfo(""));
        entries.Add(CreateWeaponInfo("rifle"));

        LogAssert.Expect(LogType.Error, "物品 WeaponSaveTest_ 的 ID 为空");
        LogAssert.Expect(LogType.Error, "发现重复物品 ID：rifle，重复物品：WeaponSaveTest_rifle");
        TargetInvocationException error = Assert.Throws<TargetInvocationException>(() => Invoke(data, "InitForStartup"));
        Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(error.InnerException.Message, Is.EqualTo("物品数据库为空或存在缺失条目/空 ID/重复 ID"));
        Assert.That(Invoke(data, "GetItem", "rifle"), Is.SameAs(first));
        LogAssert.Expect(LogType.Error, "ItemDatabase 找不到物品 ID：missing");
        Assert.That(Invoke(data, "GetItem", "missing"), Is.Null);
    }

    [Test]
    public void WeaponCardDatabase_InvalidEntriesKeepFirstAndBlockStartup()
    {
        ScriptableObject first = CreateCard("PowerCard", "power");
        ScriptableObject cards = CreateCardDatabase(first);
        Component data = CreateDataManager(CreateWeaponInfo("rifle"), cards);
        IList entries = (IList)ReadField(cards, "allCards");
        entries.Add(null);
        entries.Add(CreateCard("SplitCard", ""));
        entries.Add(CreateCard("SplitCard", "power"));

        LogAssert.Expect(LogType.Error, "发现重复武器卡牌 ID：power，重复卡牌：WeaponSaveTest_power");
        TargetInvocationException error = Assert.Throws<TargetInvocationException>(() => Invoke(data, "InitForStartup"));
        Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(error.InnerException.Message, Is.EqualTo("武器卡牌数据库为空或存在缺失条目/空 ID/重复 ID"));
        Assert.That(Invoke(cards, "GetCardOrDefault", "power"), Is.SameAs(first));
        Assert.That(Invoke(cards, "GetCardOrDefault", new object[] { null }), Is.Null);
    }

    [Test]
    public void DataManager_StandaloneLookupAllowsMissingCardsButStartupRequiresBothDatabases()
    {
        ScriptableObject first = CreateWeaponInfo("rifle");
        Component data = CreateDataManager(first, null);
        Assert.That(Invoke(data, "GetItem", "rifle"), Is.SameAs(first));
        Assert.That(Invoke(data, "TryGetWeaponCard", "power", null), Is.False);
        TargetInvocationException error = Assert.Throws<TargetInvocationException>(() => Invoke(data, "InitForStartup"));
        Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(error.InnerException.Message, Is.EqualTo("DataManager 未绑定物品或武器卡牌数据库"));
    }

    [Test]
    public void WeaponCardDatabase_MapsCardsByStableId()
    {
        ScriptableObject powerCard = CreateCard("PowerCard", "power");
        ScriptableObject splitCard = CreateCard("SplitCard", "split");
        ScriptableObject database = CreateCardDatabase(powerCard, splitCard);

        Assert.That(Invoke(database, "GetCardOrDefault", "power"), Is.SameAs(powerCard));
        Assert.That(Invoke(database, "GetCardOrDefault", "split"), Is.SameAs(splitCard));
        Assert.That(Invoke(database, "GetCardOrDefault", "missing"), Is.Null);
    }

    [Test]
    public void CardContainers_CaptureAndRestore_PreserveSlotsAndStoredOrder()
    {
        ScriptableObject powerCard = CreateCard("PowerCard", "power");
        ScriptableObject urgencyCard = CreateCard("UrgencyCard", "urgency");
        ScriptableObject splitCard = CreateCard("SplitCard", "split");
        ScriptableObject database = CreateCardDatabase(powerCard, urgencyCard, splitCard);

        GameObject weaponObject = new GameObject("WeaponSaveTest_CardSlots");
        Component slots = weaponObject.AddComponent(RequireType("WeaponCardSlots"));
        Invoke(slots, "SetCapacity", 3);
        Invoke(slots, "TrySetCardAt", 0, powerCard, null);
        Invoke(slots, "TrySetCardAt", 2, splitCard, null);
        object equippedSave = Invoke(slots, "CaptureSaveData");

        GameObject inventoryObject = new GameObject("WeaponSaveTest_CardInventory");
        Component inventory = inventoryObject.AddComponent(RequireType("WeaponCardInventory"));
        Invoke(inventory, "AddCard", urgencyCard);
        Invoke(inventory, "AddCard", powerCard);
        object storedSave = Invoke(inventory, "CaptureSaveData");

        Invoke(slots, "RestoreSaveData", CreateEmptyCardSlotList(), database);
        Invoke(inventory, "RestoreSaveData", CreateStringList(), database);
        Invoke(slots, "RestoreSaveData", equippedSave, database);
        Invoke(inventory, "RestoreSaveData", storedSave, database);

        Assert.That(Invoke(slots, "GetCardAt", 0), Is.SameAs(powerCard));
        Assert.That(Invoke(slots, "GetCardAt", 1), Is.Null);
        Assert.That(Invoke(slots, "GetCardAt", 2), Is.SameAs(splitCard));
        Assert.That(Invoke(inventory, "GetCardAt", 0), Is.SameAs(urgencyCard));
        Assert.That(Invoke(inventory, "GetCardAt", 1), Is.SameAs(powerCard));
    }

    [Test]
    public void PlayerWeaponRestore_RebuildsWeaponAndRestoresAmmoAndCards()
    {
        ScriptableObject powerCard = CreateCard("PowerCard", "power");
        ScriptableObject urgencyCard = CreateCard("UrgencyCard", "urgency");
        ScriptableObject cardDatabase = CreateCardDatabase(powerCard, urgencyCard);
        ScriptableObject weaponInfo = CreateWeaponInfo("automatic_rifle");
        GameObject runtimePrefab = CreateRuntimeWeaponPrefab(weaponInfo);
        SetField(weaponInfo, "runtimePrefab", runtimePrefab);
        Component dataManager = CreateDataManager(weaponInfo, cardDatabase);

        GameObject player = new GameObject("WeaponSaveTest_Player");
        player.AddComponent<CharacterController>();
        player.AddComponent(RequireType("PlayerController"));
        Component cardInventory = player.AddComponent(RequireType("WeaponCardInventory"));
        Component weaponController = player.AddComponent(RequireType("PlayerWeaponController"));
        SetField(weaponController, "weaponCardInventory", cardInventory);

        object save = CreateWeaponSave(
            "automatic_rifle",
            7,
            CreateCardSlotSave(1, "power"));
        ReadListProperty(save, "StoredCardIds").Add("urgency");

        Invoke(weaponController, "RestoreSaveData", save, dataManager);

        Component restoredWeapon = ReadProperty<Component>(weaponController, "CurrentWeapon");
        Component restoredSlots = restoredWeapon.GetComponent(RequireType("WeaponCardSlots"));
        Assert.That(ReadProperty<object>(restoredWeapon, "WeaponInfo"), Is.SameAs(weaponInfo));
        Assert.That(ReadProperty<int>(restoredWeapon, "CurrentAmmoCount"), Is.EqualTo(7));
        Assert.That(Invoke(restoredSlots, "GetCardAt", 1), Is.SameAs(powerCard));
        Assert.That(Invoke(cardInventory, "GetCardAt", 0), Is.SameAs(urgencyCard));
    }

    [Test]
    public void RunSaveData_AndRunManager_DeclareWeaponCheckpointIntegration()
    {
        Type runSaveType = RequireType("RunSaveData");
        Type weaponSaveType = RequireType("WeaponSaveData");
        Type runManagerType = RequireType("RunManager");

        PropertyInfo weaponProperty = runSaveType.GetProperty("Weapon");
        Assert.That(weaponProperty, Is.Not.Null, "RunSaveData.Weapon 尚未实现。");
        Assert.That(weaponProperty.PropertyType, Is.EqualTo(weaponSaveType));

        FieldInfo controllerField = runManagerType.GetField(
            "playerWeaponController",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(controllerField, Is.Not.Null, "RunManager 尚未接入 PlayerWeaponController。");
        Assert.That(controllerField.FieldType, Is.EqualTo(RequireType("PlayerWeaponController")));
    }

    [Test]
    public void SaveAssets_HaveRuntimePrefabDatabaseAndPlayerBindings()
    {
        ScriptableObject weaponInfo = AssetDatabase.LoadAssetAtPath(
            "Assets/Resources/GameData/Items/Weapon/AutomaticRifle.asset",
            RequireType("WeaponInfo")) as ScriptableObject;
        GameObject runtimePrefab = ReadProperty<GameObject>(weaponInfo, "RuntimePrefab");
        Assert.That(runtimePrefab, Is.Not.Null);
        Assert.That(
            AssetDatabase.GetAssetPath(runtimePrefab),
            Is.EqualTo("Assets/Resources/Prefabs/Ground Automatic Rifle.prefab"));

        ScriptableObject cardDatabase = AssetDatabase.LoadAssetAtPath(
            "Assets/Resources/GameData/WeaponCards/WeaponCardDatabase.asset",
            RequireType("WeaponCardDatabase")) as ScriptableObject;
        Assert.That(cardDatabase, Is.Not.Null);
        Invoke(cardDatabase, "Init");
        Assert.That(Invoke(cardDatabase, "GetCardOrDefault", "power"), Is.Not.Null);
        Assert.That(Invoke(cardDatabase, "GetCardOrDefault", "urgency"), Is.Not.Null);
        Assert.That(Invoke(cardDatabase, "GetCardOrDefault", "split"), Is.Not.Null);

        GameObject gameRootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Resources/Prefabs/GameRootManager.prefab");
        Component dataManager = gameRootPrefab.GetComponentInChildren(RequireType("DataManager"), true);
        FieldInfo databaseField = dataManager.GetType().GetField(
            "weaponCardDatabase",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(databaseField.GetValue(dataManager), Is.SameAs(cardDatabase));

        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Resources/Prefabs/Player.prefab");
        Component cardInventory = playerPrefab.GetComponent(RequireType("WeaponCardInventory"));
        Component controller = playerPrefab.GetComponent(RequireType("PlayerWeaponController"));
        FieldInfo inventoryField = controller.GetType().GetField(
            "weaponCardInventory",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(cardInventory, Is.Not.Null);
        Assert.That(inventoryField.GetValue(controller), Is.SameAs(cardInventory));
    }

    private static ScriptableObject CreateCard(string typeName, string id)
    {
        ScriptableObject card = ScriptableObject.CreateInstance(RequireType(typeName));
        card.name = $"WeaponSaveTest_{id}";
        SetField(RequireType("WeaponCard"), card, "id", id);
        return card;
    }

    private static ScriptableObject CreateCardDatabase(params ScriptableObject[] cards)
    {
        Type databaseType = RequireType("WeaponCardDatabase");
        Type cardType = RequireType("WeaponCard");
        ScriptableObject database = ScriptableObject.CreateInstance(databaseType);
        database.name = "WeaponSaveTest_CardDatabase";

        Type listType = typeof(System.Collections.Generic.List<>).MakeGenericType(cardType);
        IList allCards = (IList)Activator.CreateInstance(listType);
        for (int i = 0; i < cards.Length; i++)
        {
            allCards.Add(cards[i]);
        }

        SetField(database, "allCards", allCards);
        Invoke(database, "Init");
        return database;
    }

    private static ScriptableObject CreateWeaponInfo(string id)
    {
        ScriptableObject info = ScriptableObject.CreateInstance(RequireType("WeaponInfo"));
        info.name = $"WeaponSaveTest_{id}";
        SetField(RequireType("ItemsBase"), info, "itemID", id);
        SetField(info, "ammoCapacity", 30);
        SetField(info, "cardSlotCount", 3);
        return info;
    }

    private static GameObject CreateRuntimeWeaponPrefab(ScriptableObject weaponInfo)
    {
        GameObject runtimePrefab = new GameObject("WeaponSaveTest_RuntimeWeapon");
        runtimePrefab.SetActive(false);
        Component weapon = runtimePrefab.AddComponent(RequireType("GunWeapon"));
        SetField(RequireType("WeaponBase"), weapon, "weaponInfo", weaponInfo);
        runtimePrefab.AddComponent(RequireType("WeaponPickup"));
        runtimePrefab.SetActive(true);
        return runtimePrefab;
    }

    private static Component CreateDataManager(
        ScriptableObject weaponInfo,
        ScriptableObject cardDatabase)
    {
        Type itemDatabaseType = RequireType("ItemDatabase");
        Type itemsBaseType = RequireType("ItemsBase");
        ScriptableObject itemDatabase = ScriptableObject.CreateInstance(itemDatabaseType);
        itemDatabase.name = "WeaponSaveTest_ItemDatabase";

        Type itemListType = typeof(System.Collections.Generic.List<>).MakeGenericType(itemsBaseType);
        IList allItems = (IList)Activator.CreateInstance(itemListType);
        allItems.Add(weaponInfo);
        SetField(itemDatabase, "allItems", allItems);

        GameObject dataObject = new GameObject("WeaponSaveTest_DataManager");
        Component dataManager = dataObject.AddComponent(RequireType("DataManager"));
        SetField(dataManager, "itemDatabase", itemDatabase);
        SetField(dataManager, "weaponCardDatabase", cardDatabase);
        Invoke(dataManager, "Init");
        return dataManager;
    }

    private static object CreateWeaponSave(
        string weaponId,
        int currentAmmo,
        params object[] equippedCards)
    {
        Type saveType = RequireType("WeaponSaveData");
        Type slotType = RequireType("WeaponCardSlotSave");
        Type slotListType = typeof(System.Collections.Generic.List<>).MakeGenericType(slotType);
        IList slots = (IList)Activator.CreateInstance(slotListType);
        for (int i = 0; i < equippedCards.Length; i++)
        {
            slots.Add(equippedCards[i]);
        }

        Type stringListType = typeof(System.Collections.Generic.List<string>);
        ConstructorInfo constructor = saveType.GetConstructor(
            new[] { typeof(string), typeof(int), slotListType, stringListType });
        Assert.That(constructor, Is.Not.Null, "WeaponSaveData 需要武器、弹药、已装备和未装备卡牌构造函数。");
        return constructor.Invoke(new object[]
        {
            weaponId,
            currentAmmo,
            slots,
            Activator.CreateInstance(stringListType)
        });
    }

    private static object CreateCardSlotSave(int slotIndex, string cardId)
    {
        Type slotType = RequireType("WeaponCardSlotSave");
        ConstructorInfo constructor = slotType.GetConstructor(new[] { typeof(int), typeof(string) });
        Assert.That(constructor, Is.Not.Null, "WeaponCardSlotSave 需要槽位索引和稳定卡牌 ID 构造函数。");
        return constructor.Invoke(new object[] { slotIndex, cardId });
    }

    private static object CreateEmptyCardSlotList()
    {
        Type listType = typeof(System.Collections.Generic.List<>).MakeGenericType(
            RequireType("WeaponCardSlotSave"));
        return Activator.CreateInstance(listType);
    }

    private static object CreateStringList()
    {
        return new System.Collections.Generic.List<string>();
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

    private static object ReadField(object target, string fieldName)
    {
        return target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private static void SetField(object target, string fieldName, object value)
    {
        SetField(target.GetType(), target, fieldName, value);
    }

    private static void SetField(Type ownerType, object target, string fieldName, object value)
    {
        FieldInfo field = ownerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{ownerType.Name}.{fieldName} 不存在。");
        field.SetValue(target, value);
    }

    private static object Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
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
