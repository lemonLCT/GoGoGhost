using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class InventorySaveTests
{
    [TearDown]
    public void TearDown()
    {
        GameObject[] gameObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < gameObjects.Length; i++)
        {
            if (gameObjects[i] != null
                && gameObjects[i].name.StartsWith("InventorySaveTest", StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(gameObjects[i]);
            }
        }

        ScriptableObject[] assets = Resources.FindObjectsOfTypeAll<ScriptableObject>();
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] != null
                && assets[i].name.StartsWith("InventorySaveTest", StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(assets[i]);
            }
        }
    }

    [Test]
    public void InventorySave_JsonRoundTrip_PreservesAllSlotFields()
    {
        object slot = CreateSlotSave(3, "weapon_test", 1, "instance-123");
        object source = CreateInventorySave(6, slot);

        string json = JsonUtility.ToJson(source);
        object restored = JsonUtility.FromJson(json, RequireType("InventorySave"));
        IList slots = ReadListProperty(restored, "Slots");

        Assert.That(ReadProperty<int>(restored, "Capacity"), Is.EqualTo(6));
        Assert.That(slots.Count, Is.EqualTo(1));
        Assert.That(ReadProperty<int>(slots[0], "SlotIndex"), Is.EqualTo(3));
        Assert.That(ReadProperty<string>(slots[0], "ItemId"), Is.EqualTo("weapon_test"));
        Assert.That(ReadProperty<int>(slots[0], "Quantity"), Is.EqualTo(1));
        Assert.That(ReadProperty<string>(slots[0], "InstanceId"), Is.EqualTo("instance-123"));
    }

    [Test]
    public void InventoryManager_CaptureAndRestore_PreservesCapacityIndexAndInstanceId()
    {
        ScriptableObject item = CreateItem("runtime_item", true, 1);
        Component inventory = CreateInventoryManager(5, item);
        IList slots = ReadListProperty(inventory, "Slots");
        SetSlot(slots[3], item, 1, "runtime-instance");

        object save = Invoke(inventory, "CaptureSaveData");
        SetField(inventory, "capacity", 2);
        Invoke(inventory, "RestoreSaveData", save);

        IList restoredSlots = ReadListProperty(inventory, "Slots");
        Assert.That(ReadProperty<int>(inventory, "Capacity"), Is.EqualTo(5));
        Assert.That(restoredSlots.Count, Is.EqualTo(5));
        Assert.That(ReadProperty<string>(restoredSlots[3], "InstanceID"), Is.EqualTo("runtime-instance"));
        Assert.That(ReadProperty<int>(restoredSlots[3], "Quantity"), Is.EqualTo(1));
    }

    [Test]
    public void InventoryManager_RestoreWithMissingItem_SkipsOnlyMissingRecord()
    {
        ScriptableObject validItem = CreateItem("valid_item", false, 10);
        Component inventory = CreateInventoryManager(4, validItem);
        object save = CreateInventorySave(
            4,
            CreateSlotSave(0, "missing_item", 1, null),
            CreateSlotSave(2, "valid_item", 3, null));
        LogAssert.Expect(LogType.Warning, new Regex("missing_item"));

        Invoke(inventory, "RestoreSaveData", save);

        IList slots = ReadListProperty(inventory, "Slots");
        Assert.That(ReadProperty<bool>(slots[0], "IsEmpty"), Is.True);
        Assert.That(ReadProperty<bool>(slots[2], "IsEmpty"), Is.False);
        Assert.That(ReadProperty<int>(slots[2], "Quantity"), Is.EqualTo(3));
        Assert.That(ReadProperty<int>(inventory, "Count"), Is.EqualTo(1));
    }

    [Test]
    public void InventoryManager_ResetToDefaultInventory_RestoresInitialContents()
    {
        ScriptableObject item = CreateItem("default_item", false, 10);
        Component inventory = CreateInventoryManager(3, item, 1, 2);
        IList slots = ReadListProperty(inventory, "Slots");
        Invoke(slots[1], "Clear");
        Assert.That(ReadProperty<int>(inventory, "Count"), Is.EqualTo(0));

        Invoke(inventory, "ResetToDefaultInventory");

        slots = ReadListProperty(inventory, "Slots");
        Assert.That(ReadProperty<bool>(slots[1], "IsEmpty"), Is.False);
        Assert.That(ReadProperty<int>(slots[1], "Quantity"), Is.EqualTo(2));
    }

    private static Component CreateInventoryManager(
        int capacity,
        ScriptableObject item,
        int defaultSlotIndex = -1,
        int defaultQuantity = 0)
    {
        Type dataManagerType = RequireType("DataManager");
        Type inventoryManagerType = RequireType("InventoryManager");
        Type itemDatabaseType = RequireType("ItemDatabase");
        Type inventorySlotType = RequireType("InventorySlot");

        ScriptableObject database = ScriptableObject.CreateInstance(itemDatabaseType);
        database.name = "InventorySaveTest_Database";
        FieldInfo itemsField = itemDatabaseType.GetField(
            "allItems",
            BindingFlags.Instance | BindingFlags.NonPublic);
        IList items = (IList)Activator.CreateInstance(itemsField.FieldType);
        items.Add(item);
        itemsField.SetValue(database, items);

        GameObject dataObject = new GameObject("InventorySaveTest_DataManager");
        Component dataManager = dataObject.AddComponent(dataManagerType);
        SetField(dataManager, "itemDatabase", database);
        Invoke(dataManager, "Init");

        GameObject inventoryObject = new GameObject("InventorySaveTest_InventoryManager");
        Component inventory = inventoryObject.AddComponent(inventoryManagerType);
        SetField(inventory, "capacity", capacity);

        Type listType = typeof(System.Collections.Generic.List<>).MakeGenericType(inventorySlotType);
        IList initialSlots = (IList)Activator.CreateInstance(listType);
        for (int i = 0; i < capacity; i++)
        {
            object slot = Activator.CreateInstance(inventorySlotType);
            if (i == defaultSlotIndex)
            {
                SetSlot(slot, item, defaultQuantity, null);
            }
            initialSlots.Add(slot);
        }
        SetField(inventory, "slots", initialSlots);
        Invoke(inventory, "Init", dataManager);
        return inventory;
    }

    private static ScriptableObject CreateItem(string id, bool hasRuntimeData, int maxStackSize)
    {
        Type itemType = RequireType("UsableItemInfo");
        Type baseType = RequireType("ItemsBase");
        ScriptableObject item = ScriptableObject.CreateInstance(itemType);
        item.name = $"InventorySaveTest_{id}";
        SetField(baseType, item, "itemID", id);
        SetField(baseType, item, "hasRuntimeData", hasRuntimeData);
        SetField(baseType, item, "maxStackSize", maxStackSize);
        return item;
    }

    private static object CreateInventorySave(int capacity, params object[] slotSaves)
    {
        Type saveType = RequireType("InventorySave");
        Type slotType = RequireType("InventorySlotSave");
        Type listType = typeof(System.Collections.Generic.List<>).MakeGenericType(slotType);
        IList slots = (IList)Activator.CreateInstance(listType);
        for (int i = 0; i < slotSaves.Length; i++)
        {
            slots.Add(slotSaves[i]);
        }

        ConstructorInfo constructor = saveType.GetConstructor(new[] { typeof(int), listType });
        Assert.That(constructor, Is.Not.Null, "InventorySave 需要容量和槽位列表构造函数。");
        return constructor.Invoke(new object[] { capacity, slots });
    }

    private static object CreateSlotSave(
        int slotIndex,
        string itemId,
        int quantity,
        string instanceId)
    {
        Type slotType = RequireType("InventorySlotSave");
        ConstructorInfo constructor = slotType.GetConstructor(
            new[] { typeof(int), typeof(string), typeof(int), typeof(string) });
        Assert.That(constructor, Is.Not.Null, "InventorySlotSave 需要完整字段构造函数。");
        return constructor.Invoke(new object[] { slotIndex, itemId, quantity, instanceId });
    }

    private static void SetSlot(object slot, ScriptableObject item, int quantity, string instanceId)
    {
        MethodInfo method = slot.GetType().GetMethod(
            "SetItem",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        method.Invoke(slot, new object[] { item, quantity, instanceId });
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
