using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class SettingsSaveTests
{
    private const string SettingsFileName = "settings.json";

    private string testDirectory;
    private int settingsChangedCount;

    [SetUp]
    public void SetUp()
    {
        testDirectory = Path.Combine(
            Path.GetTempPath(),
            "GoGoGhostSettingsTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testDirectory);
        settingsChangedCount = 0;
    }

    [TearDown]
    public void TearDown()
    {
        GameObject[] roots = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] != null && roots[i].name.StartsWith("SettingsSaveTest", StringComparison.Ordinal))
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
    public void LocalSaveStore_WriteTwice_KeepsPreviousPrimaryAsBackup()
    {
        object store = CreateLocalSaveStore();

        Invoke(store, "Write", SettingsFileName, "first");
        Invoke(store, "Write", SettingsFileName, "second");

        Assert.That(TryRead(store, "TryReadPrimary", out string primary), Is.True);
        Assert.That(TryRead(store, "TryReadBackup", out string backup), Is.True);
        Assert.That(primary, Is.EqualTo("second"));
        Assert.That(backup, Is.EqualTo("first"));
    }

    [Test]
    public void LocalSaveStore_Delete_RemovesPrimaryBackupAndTemporaryFiles()
    {
        object store = CreateLocalSaveStore();
        Invoke(store, "Write", SettingsFileName, "first");
        Invoke(store, "Write", SettingsFileName, "second");
        File.WriteAllText(Path.Combine(testDirectory, SettingsFileName + ".tmp"), "temporary");

        Invoke(store, "Delete", SettingsFileName);

        Assert.That(File.Exists(Path.Combine(testDirectory, SettingsFileName)), Is.False);
        Assert.That(File.Exists(Path.Combine(testDirectory, SettingsFileName + ".bak")), Is.False);
        Assert.That(File.Exists(Path.Combine(testDirectory, SettingsFileName + ".tmp")), Is.False);
    }

    [Test]
    public void SettingsSaveData_JsonRoundTrip_PreservesAllValues()
    {
        Type dataType = RequireType("SettingsSaveData");
        object source = Activator.CreateInstance(dataType, 0.35f, 3.25f, true);

        string json = JsonUtility.ToJson(source);
        object restored = JsonUtility.FromJson(json, dataType);

        AssertSettings(restored, 0.35f, 3.25f, true);
    }

    [Test]
    public void SaveManager_UsesInjectedStoreForSettings()
    {
        Component manager = CreateSaveManager("SettingsSaveTest_Injected");
        string directory = Path.Combine(testDirectory, "injected");
        object store = Activator.CreateInstance(RequireType("LocalSaveStore"), directory);
        Type contract = RequireType("ISaveStore");
        Assert.That(contract.IsInterface && contract.IsInstanceOfType(store), Is.True);
        MethodInfo init = manager.GetType().GetMethod("InitWithStore",
            new[] { RequireType("DataManager"), RequireType("InventoryManager"), contract });
        Assert.That(init, Is.Not.Null);
        init.Invoke(manager, new object[] { null, null, store });

        Invoke(manager, "SaveSettings", Activator.CreateInstance(RequireType("SettingsSaveData"), 0.35f, 3f, true));

        Assert.That(File.Exists(Path.Combine(testDirectory, SettingsFileName)), Is.False);
        Assert.That(TryRead(store, "TryReadPrimary", out string json), Is.True);
        AssertSettings(JsonUtility.FromJson(json, RequireType("SettingsSaveData")), 0.35f, 3f, true);
        AssertSettings(Invoke(manager, "LoadSettings"), 0.35f, 3f, true);
    }

    [Test]
    public void SaveManager_LoadSettingsWithoutFile_ReturnsDefaults()
    {
        Component saveManager = CreateSaveManager("SettingsSaveTest_Defaults");

        object settings = Invoke(saveManager, "LoadSettings");

        AssertSettings(settings, 1f, 2f, false);
    }

    [Test]
    public void SaveManager_LoadSettingsWithBrokenPrimary_LoadsBackup()
    {
        Component saveManager = CreateSaveManager("SettingsSaveTest_BackupWriter");
        Type dataType = RequireType("SettingsSaveData");
        object first = Activator.CreateInstance(dataType, 0.2f, 1.5f, false);
        object second = Activator.CreateInstance(dataType, 0.8f, 4f, true);

        Invoke(saveManager, "SaveSettings", first);
        Invoke(saveManager, "SaveSettings", second);
        File.WriteAllText(Path.Combine(testDirectory, SettingsFileName), "{broken json");

        Component reloadedSaveManager = CreateSaveManager("SettingsSaveTest_BackupReader");
        object restored = Invoke(reloadedSaveManager, "LoadSettings");

        AssertSettings(restored, 0.2f, 1.5f, false);
    }

    [Test]
    public void SettingsManager_Apply_PersistsValuesAndRaisesOneEvent()
    {
        Component saveManager = CreateSaveManager("SettingsSaveTest_SaveManager");
        Component settingsManager = CreateSettingsManager("SettingsSaveTest_SettingsManager", saveManager);
        SubscribeToSettingsChanged(settingsManager);

        Invoke(settingsManager, "Apply", 0.45f, 2.75f, true);

        AssertSettings(settingsManager, 0.45f, 2.75f, true);
        Assert.That(settingsChangedCount, Is.EqualTo(1));

        Component reloadedSaveManager = CreateSaveManager("SettingsSaveTest_ReloadedSaveManager");
        Component reloadedSettingsManager = CreateSettingsManager(
            "SettingsSaveTest_ReloadedSettingsManager",
            reloadedSaveManager);

        AssertSettings(reloadedSettingsManager, 0.45f, 2.75f, true);
    }

    [Test]
    public void SettingsManager_Apply_ClampsNumericValues()
    {
        Component saveManager = CreateSaveManager("SettingsSaveTest_ClampSaveManager");
        Component settingsManager = CreateSettingsManager("SettingsSaveTest_ClampSettingsManager", saveManager);

        Invoke(settingsManager, "Apply", 2f, -4f, false);

        AssertSettings(settingsManager, 1f, 0f, false);
    }

    private object CreateLocalSaveStore()
    {
        Type storeType = RequireType("LocalSaveStore");
        ConstructorInfo constructor = storeType.GetConstructor(new[] { typeof(string) });
        Assert.That(constructor, Is.Not.Null, "LocalSaveStore 需要公开的 string 目录构造函数。");
        return constructor.Invoke(new object[] { testDirectory });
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

    private Component CreateSettingsManager(string objectName, Component saveManager)
    {
        Type settingsManagerType = RequireType("SettingsManager");
        GameObject gameObject = new GameObject(objectName);
        Component settingsManager = gameObject.AddComponent(settingsManagerType);
        MethodInfo init = settingsManagerType.GetMethod("Init", BindingFlags.Instance | BindingFlags.Public);

        Assert.That(init, Is.Not.Null, "SettingsManager.Init 尚未实现。");
        init.Invoke(settingsManager, new object[] { saveManager });
        return settingsManager;
    }

    private void SubscribeToSettingsChanged(Component settingsManager)
    {
        EventInfo changedEvent = settingsManager.GetType().GetEvent("SettingsChanged");
        Assert.That(changedEvent, Is.Not.Null, "SettingsManager.SettingsChanged 事件尚未实现。");

        Type dataType = RequireType("SettingsSaveData");
        MethodInfo handler = GetType()
            .GetMethod(nameof(HandleSettingsChanged), BindingFlags.Instance | BindingFlags.NonPublic)
            .MakeGenericMethod(dataType);
        Delegate callback = Delegate.CreateDelegate(changedEvent.EventHandlerType, this, handler);
        changedEvent.AddEventHandler(settingsManager, callback);
    }

    private void HandleSettingsChanged<T>(T settings)
    {
        settingsChangedCount++;
    }

    private static bool TryRead(object store, string methodName, out string json)
    {
        MethodInfo method = store.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"LocalSaveStore.{methodName} 尚未实现。");

        object[] arguments = { SettingsFileName, null };
        bool result = (bool)method.Invoke(store, arguments);
        json = arguments[1] as string;
        return result;
    }

    private static void AssertSettings(object target, float volume, float sensitivity, bool invertY)
    {
        Assert.That(ReadProperty<float>(target, "MusicVolume"), Is.EqualTo(volume).Within(0.0001f));
        Assert.That(ReadProperty<float>(target, "MouseSensitivity"), Is.EqualTo(sensitivity).Within(0.0001f));
        Assert.That(ReadProperty<bool>(target, "InvertY"), Is.EqualTo(invertY));
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        Assert.That(target, Is.Not.Null);
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"{target.GetType().Name}.{propertyName} 尚未实现。");
        return (T)property.GetValue(target);
    }

    private static object Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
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
