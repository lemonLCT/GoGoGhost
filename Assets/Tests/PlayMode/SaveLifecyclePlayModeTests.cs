using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class SaveLifecyclePlayModeTests
{
    private string saveDirectory;
    private Component gameRoot;
    private Component saveManager;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
        yield return LoadMenuFromBootstrap();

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

    internal static IEnumerator LoadMenuFromBootstrap()
    {
        yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("MainMenuScene");
        Assert.That(SceneManager.GetSceneByName("Bootstrap").isLoaded, Is.False);
        Assert.That(UnityEngine.Object.FindObjectsByType(ResolveType("GameRoot")), Has.Length.EqualTo(1));
    }

    private static IEnumerator WaitForScene(string sceneName)
    {
        float timeout = Time.realtimeSinceStartup + 30f;
        while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < timeout)
            yield return null;

        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName));
        yield return null;
    }

    [UnityTest]
    public IEnumerator MainMenu_WithoutRoot_RunsBootstrapBeforeEnablingStart()
    {
        UnityEngine.Object.Destroy(gameRoot.gameObject);
        yield return null;

        foreach (string name in new[] { "GameplayInputController", "Power", "ItemPickup", "PlayerCameraFollow" })
        {
            string hook = name == "PlayerCameraFollow" ? "Starting" : "Initializing";
            FieldInfo field = ResolveType(name).GetField(hook, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            Assert.That(field.GetValue(null), Is.Null, name);
        }

        bool sawBootstrap = false;
        void TrackEntry(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Bootstrap")
                sawBootstrap = true;
        }

        SceneManager.sceneLoaded += TrackEntry;
        try
        {
            yield return SceneManager.LoadSceneAsync("MainMenuScene", LoadSceneMode.Single);
            float timeout = Time.realtimeSinceStartup + 30f;
            while (!sawBootstrap && Time.realtimeSinceStartup < timeout)
                yield return null;

            Assert.That(sawBootstrap, Is.True);
            yield return WaitForScene("MainMenuScene");
            var roots = UnityEngine.Object.FindObjectsByType(ResolveType("GameRoot"));
            Assert.That(roots, Has.Length.EqualTo(1));
            Assert.That(roots[0], Is.SameAs(ResolveType("GameRoot").GetProperty("Instance").GetValue(null)));
            Assert.That(GameObject.Find("StartButton").GetComponent<Button>().IsInteractable(), Is.True);
        }
        finally
        {
            SceneManager.sceneLoaded -= TrackEntry;
        }
    }

    [UnityTest]
    public IEnumerator Bootstrap_EmptyItemDatabase_ShowsFailureAndKeepsManagersPrivate()
    {
        UnityEngine.Object.Destroy(gameRoot.gameObject);
        yield return null;

        var emptyDatabase = ScriptableObject.CreateInstance(ResolveType("ItemDatabase"));
        void ReplaceDatabase(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Bootstrap")
                SetPrivateField(FindActiveComponent(ResolveType("DataManager")), "itemDatabase", emptyDatabase);
        }

        SceneManager.sceneLoaded += ReplaceDatabase;
        try
        {
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex(
                "InvalidOperationException: 物品数据库为空"));
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Bootstrap"));
            Assert.That(ResolveType("GameRoot").GetProperty("Instance").GetValue(null), Is.Null);
            var status = GameObject.Find("StartupStatus").GetComponent(ResolveType("TMPro.TMP_Text"));
            Assert.That(ReadProperty<string>(status, "text"), Does.StartWith("启动失败\n物品数据库"));
        }
        finally
        {
            SceneManager.sceneLoaded -= ReplaceDatabase;
            UnityEngine.Object.Destroy(emptyDatabase);
        }
    }

    [UnityTest]
    public IEnumerator Bootstrap_StartFromSlotAndReturn_KeepsOneRootAndRebindsMenuPanels()
    {
        var game = ReadProperty<Component>(gameRoot, "Game");
        var ui = ReadProperty<Component>(gameRoot, "UI");
        var inventory = ReadProperty<Component>(gameRoot, "Inventory");
        var cache = (IDictionary)ui.GetType().GetField("prefabDict",
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("MainMenu"));
        Assert.That(ReadProperty<int>(inventory, "Capacity"), Is.EqualTo(40));
        Assert.That(cache["SaveSlotPanel"], Is.InstanceOf<GameObject>());
        Assert.That(cache["SettingsPanel"], Is.InstanceOf<GameObject>());
        Assert.That(FindActiveComponent(ResolveType("SaveSlotPanel")), Is.Null);
        Assert.That(FindActiveComponent(ResolveType("SettingsPanel")), Is.Null);
        var menu = FindActiveComponent(ResolveType("MainMenuController"));
        var version = menu.transform.Find("VersionText").GetComponent(ResolveType("TMPro.TMP_Text"));
        Assert.That(ReadProperty<string>(version, "text"), Is.EqualTo($"v{Application.version}"));

        Click("SettingsButton");
        Assert.That(FindActiveComponent(ResolveType("SettingsPanel")), Is.Not.Null);
        Click("CancelButton");
        Click("StartButton");
        var slot = GameObject.Find("SlotEntry2");
        Assert.That(slot.GetComponentInParent(ResolveType("MainMenuController")), Is.Not.Null);
        AssertFirstSlotState("Empty");
        slot.transform.Find("SelectButton").GetComponent<Button>().onClick.Invoke();
        Assert.That(ReadProperty<int>(saveManager, "SelectedSlot"), Is.EqualTo(2));
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("Loading"));

        yield return WaitForScene("Scene_Demo");
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("Playing"));
        Assert.That(TryLoadActiveRun(out _), Is.True);
        AssertFirstSlotState("Empty");
        InvokePublic(game, "Pause");
        Click("SaveAndReturnButton");

        yield return WaitForScene("MainMenuScene");
        Assert.That(Time.timeScale, Is.EqualTo(1f));
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("MainMenu"));
        Assert.That(UnityEngine.Object.FindObjectsByType(ResolveType("GameRoot")), Is.EqualTo(new[] { gameRoot }));
        Click("StartButton");
        slot = GameObject.Find("SlotEntry2");
        Assert.That(slot.GetComponentInParent(ResolveType("MainMenuController")), Is.Not.Null);
        var summary = slot.transform.Find("SelectButton/Summary").GetComponent(ResolveType("TMPro.TMP_Text"));
        Assert.That(ReadProperty<string>(summary, "text"), Does.Contain("下一波: 1"));
        yield return LoadMenuFromBootstrap();
        Assert.That(FindActiveComponent(ResolveType("GameRoot")), Is.SameAs(gameRoot));
        Assert.That(ReadProperty<int>(saveManager, "SelectedSlot"), Is.EqualTo(2));
    }

    private static void Click(string name)
    {
        Button button = GameObject.Find(name).GetComponent<Button>();
        Assert.That(button.IsInteractable(), Is.True, name);
        button.onClick.Invoke();
    }

    [UnityTest]
    public IEnumerator MainMenu_RepeatedSelectionKeepsFirstSlot()
    {
        Component menu = FindActiveComponent(ResolveType("MainMenuController"));
        Component game = ReadProperty<Component>(gameRoot, "Game");
        Click("StartButton");
        Click("CloseButton");
        Click("StartButton");
        Click("SlotEntry2/SelectButton");
        InvokePublic(menu, "BeginGameFromSlot", 3);
        Assert.That(ReadProperty<int>(saveManager, "SelectedSlot"), Is.EqualTo(2));
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("Loading"));

        yield return WaitForScene("Scene_Demo");
        Array summaries = (Array)InvokePublic(saveManager, "GetSlotSummaries");
        string State(int index) => ReadProperty<object>(summaries.GetValue(index), "State").ToString();
        Assert.That(State(0), Is.EqualTo("Empty"));
        Assert.That(State(1), Is.EqualTo("ActiveRun"));
        Assert.That(State(2), Is.EqualTo("Empty"));
    }

    [UnityTest]
    public IEnumerator Pause_ReturnKeepsCheckpointAndResumesSavedAmmo()
    {
        Click("StartButton");
        Click("SlotEntry1/SelectButton");
        yield return WaitForScene("Scene_Demo");

        Component Weapon() => ReadProperty<Component>(
            FindActiveComponent(ResolveType("PlayerWeaponController")), "CurrentWeapon");
        Assert.That(TryLoadActiveRun(out object run), Is.True);
        object savedWeapon = ReadProperty<object>(run, "Weapon");
        int savedAmmo = ReadProperty<int>(savedWeapon, "CurrentAmmo") == 7 ? 3 : 7;
        SetPrivateField(savedWeapon, "currentAmmo", savedAmmo);
        InvokePublic(saveManager, "SaveCheckpoint", run);
        string path = Path.Combine(saveDirectory, "slot_1.json");
        byte[] checkpoint = File.ReadAllBytes(path);
        byte[] backup = File.ReadAllBytes(path + ".bak");
        Component weapon = Weapon();
        InvokePublic(weapon, "RestoreAmmo", 1);
        Assert.That(ReadProperty<int>(weapon, "CurrentAmmoCount"), Is.EqualTo(1));

        Component game = ReadProperty<Component>(gameRoot, "Game");
        InvokePublic(game, "Pause");
        Click("SaveAndReturnButton");
        yield return WaitForScene("MainMenuScene");

        // 续局时会重写检查点，必须在重新选档前核对磁盘内容。
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(checkpoint));
        Assert.That(File.ReadAllBytes(path + ".bak"), Is.EqualTo(backup));
        Click("StartButton");
        Click("SlotEntry1/DeleteButton");
        Click("CancelDeleteButton");
        AssertFirstSlotState("ActiveRun");
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(checkpoint));
        Click("SlotEntry1/SelectButton");
        yield return WaitForScene("Scene_Demo");
        Assert.That(ReadProperty<int>(Weapon(), "CurrentAmmoCount"), Is.EqualTo(savedAmmo));

        InvokePublic(game, "Pause");
        Click("SaveAndReturnButton");
        yield return WaitForScene("MainMenuScene");
        Click("StartButton");
        Click("SlotEntry1/DeleteButton");
        Click("ConfirmDeleteButton");
        AssertFirstSlotState("Empty");
        Click("SlotEntry3/SelectButton");
        yield return WaitForScene("Scene_Demo");
        Assert.That(ReadProperty<int>(saveManager, "SelectedSlot"), Is.EqualTo(3));
        Assert.That(TryLoadActiveRun(out _), Is.True);
        AssertFirstSlotState("Empty");
    }

    [UnityTest]
    public IEnumerator SceneFlow_RestartAndReturnRestoreTimeBeforeSceneChange()
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        Type flow = ResolveType("SceneFlow");
        Component game = ReadProperty<Component>(gameRoot, "Game");
        Component ui = ReadProperty<Component>(gameRoot, "UI");
        yield return LoadCombatSceneAndWaitForCheckpoint(1);
        yield return FinishRun(true, FindActiveComponent(ResolveType("PlayerController")));
        InvokePublic(ui, "ClosePanel", "DefeatPanel");
        Assert.That(Time.timeScale, Is.Zero);
        flow.GetMethod("RestartGame", flags).Invoke(null, null);
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("Loading"));
        Assert.That(Time.timeScale, Is.EqualTo(1f));
        yield return WaitForScene("Scene_Demo");

        InvokePublic(game, "Pause");
        InvokePublic(ui, "ClosePanel", "PausePanel");
        Assert.That(Time.timeScale, Is.Zero);
        flow.GetMethod("ReturnToMainMenu", flags).Invoke(null, null);
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("MainMenu"));
        Assert.That(Time.timeScale, Is.EqualTo(1f));
        yield return WaitForScene("MainMenuScene");
    }

    [UnityTest]
    public IEnumerator GameResult_DefeatRestartsAndVictoryReturnsToMenu()
    {
        yield return CheckResultRoutes(true);
    }

    [UnityTest]
    public IEnumerator GameResult_VictoryRestartsAndDefeatReturnsToMenu()
    {
        yield return CheckResultRoutes(false);
    }

    private IEnumerator CheckResultRoutes(bool defeatFirst)
    {
        Click("StartButton");
        Click("SlotEntry1/SelectButton");
        yield return WaitForScene("Scene_Demo");

        Component game = ReadProperty<Component>(gameRoot, "Game");
        Component player = FindActiveComponent(ResolveType("PlayerController"));
        yield return FinishRun(defeatFirst, player);
        var previousScene = SceneManager.GetActiveScene();
        Click("RestartButton");

        // 重开前后场景同名，需确认旧玩家已随场景卸载。
        float timeout = Time.realtimeSinceStartup + 30f;
        while (SceneManager.GetActiveScene() == previousScene && Time.realtimeSinceStartup < timeout)
            yield return null;
        Assert.That(SceneManager.GetActiveScene(), Is.Not.EqualTo(previousScene));
        yield return WaitForScene("Scene_Demo");
        Assert.That(player == null, Is.True);
        Assert.That(ReadProperty<int>(saveManager, "SelectedSlot"), Is.EqualTo(1));
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("Playing"));
        Assert.That(TryLoadActiveRun(out object run), Is.True);
        Assert.That(ReadProperty<int>(run, "NextWave"), Is.EqualTo(1));

        Component newPlayer = FindActiveComponent(ResolveType("PlayerController"));
        Assert.That(newPlayer, Is.Not.Null);
        yield return FinishRun(!defeatFirst, newPlayer);
        Click("MainMenuButton");

        yield return WaitForScene("MainMenuScene");
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("MainMenu"));
        Assert.That(Time.timeScale, Is.EqualTo(1f));
        Assert.That(UnityEngine.Object.FindObjectsByType(ResolveType("GameRoot")), Is.EqualTo(new[] { gameRoot }));
        AssertFirstSlotState("NoActiveRun");
    }

    private IEnumerator FinishRun(bool defeat, Component player)
    {
        if (defeat)
        {
            InvokeExact(player, "TakeDamage", new[] { typeof(float) }, 100000f);
        }
        else
        {
            Component spawner = FindActiveComponent(ResolveType("EnemySpawner"));
            Component runManager = FindActiveComponent(ResolveType("RunManager"));
            InvokePrivate(runManager, "HandleWaveCompleted", ReadProperty<int>(spawner, "TotalWaves"));
        }
        yield return null;
        Assert.That(TryLoadActiveRun(out _), Is.False);
        AssertFirstSlotState("NoActiveRun");
        Component panel = FindActiveComponent(ResolveType("GameResultPanel"));
        Assert.That(ReadProperty<string>(panel, "PanelName"), Is.EqualTo(defeat ? "DefeatPanel" : "VictoryPanel"));
    }

    [UnityTest]
    public IEnumerator GameplayInput_PauseAndCameraSettingsSurviveSceneReload()
    {
        Component settings = ReadProperty<Component>(gameRoot, "Settings");
        Component game = ReadProperty<Component>(gameRoot, "Game");
        InvokePublic(settings, "Apply", 0.5f, 3f, true);
        yield return LoadCombatSceneAndWaitForCheckpoint(1);
        var camera = (Behaviour)FindActiveComponent(ResolveType("PlayerCameraFollow"));
        var player = (Behaviour)FindActiveComponent(ResolveType("PlayerController"));
        var weapons = (Behaviour)FindActiveComponent(ResolveType("PlayerWeaponController"));
        Assert.That(ReadProperty<float>(camera, "MouseSensitivity"), Is.EqualTo(3f));
        Assert.That(ReadProperty<bool>(camera, "InvertY"), Is.True);

        InvokePublic(game, "Pause");
        Assert.That(player.enabled || weapons.enabled || camera.enabled, Is.False);
        InvokePublic(game, "Resume");
        Assert.That(player.enabled && weapons.enabled && camera.enabled, Is.True);
        InvokePublic(settings, "Apply", 0.5f, 2f, false);
        Assert.That(ReadProperty<float>(camera, "MouseSensitivity"), Is.EqualTo(2f));

        yield return LoadCombatSceneAndWaitForCheckpoint(1);
        Assert.That(camera == null, Is.True);
        var nextCamera = (Behaviour)FindActiveComponent(ResolveType("PlayerCameraFollow"));
        Assert.That(ReadProperty<float>(nextCamera, "MouseSensitivity"), Is.EqualTo(2f));
        Assert.That(ReadProperty<bool>(nextCamera, "InvertY"), Is.False);
        InvokePublic(game, "Pause");
        Assert.That(nextCamera.enabled, Is.False);
        InvokePublic(game, "Resume");
        Assert.That(nextCamera.enabled, Is.True);
    }

    [UnityTest]
    public IEnumerator ItemPickup_OnlyPlayerTakesWhatFitsAndHidesWhenEmpty()
    {
        yield return LoadCombatSceneAndWaitForCheckpoint(1);
        Component inventory = ReadProperty<Component>(gameRoot, "Inventory");
        object empty = Activator.CreateInstance(ResolveType("InventorySave"));
        SetPrivateField(empty, "capacity", 1);
        InvokePublic(inventory, "RestoreSaveData", empty);
        Component player = FindActiveComponent(ResolveType("PlayerController"));
        Collider playerCollider = player.GetComponent<CharacterController>();
        GameObject drop = new GameObject("TestPickup");
        drop.SetActive(false);
        Collider other = drop.AddComponent<BoxCollider>();
        Component pickup = drop.AddComponent(ResolveType("ItemPickup"));
        var item = Resources.Load<ScriptableObject>("GameData/Items/Weapon/AK47");
        Assert.That(item, Is.Not.Null);
        SetPrivateField(pickup, "itemInfo", item);
        SetPrivateField(pickup, "quantity", 2);
        drop.SetActive(true);

        InvokePrivate(pickup, "OnTriggerEnter", other);
        Assert.That(ReadProperty<int>(inventory, "Count"), Is.Zero);
        InvokePrivate(pickup, "OnTriggerEnter", playerCollider);
        Assert.That(ReadProperty<int>(inventory, "Count"), Is.EqualTo(1));
        Assert.That(ReadProperty<int>(pickup, "Quantity"), Is.EqualTo(1));
        InvokePrivate(pickup, "OnTriggerEnter", playerCollider);
        Assert.That(ReadProperty<int>(pickup, "Quantity"), Is.EqualTo(1));
        Assert.That(drop.activeSelf, Is.True);

        InvokePublic(inventory, "RestoreSaveData", empty);
        InvokePrivate(pickup, "OnTriggerEnter", playerCollider);
        Assert.That(ReadProperty<int>(inventory, "Count"), Is.EqualTo(1));
        Assert.That(ReadProperty<int>(pickup, "Quantity"), Is.Zero);
        Assert.That(drop.activeSelf, Is.False);
        UnityEngine.Object.Destroy(drop);
    }

    [UnityTest]
    public IEnumerator MusicVolume_AppliesOnStartAndAfterReenteringCombat()
    {
        Component settings = ReadProperty<Component>(gameRoot, "Settings");
        InvokePublic(settings, "Apply", 0.25f, 2f, false);
        yield return LoadCombatSceneAndWaitForCheckpoint(1);
        Component first = FindActiveComponent(ResolveType("AudioManager"));
        AssertMusicVolume(first, 0.25f);

        InvokePublic(settings, "Apply", 0.65f, 2f, false);
        AssertMusicVolume(first, 0.65f);
        yield return LoadCombatSceneAndWaitForCheckpoint(1);
        Assert.That(first == null, Is.True);
        Component second = FindActiveComponent(ResolveType("AudioManager"));
        AssertMusicVolume(second, 0.65f);
        InvokePublic(settings, "Apply", 0.4f, 2f, false);
        AssertMusicVolume(second, 0.4f);
    }

    private static void AssertMusicVolume(Component audio, float expected)
    {
        Assert.That(audio, Is.Not.Null);
        Assert.That(ReadProperty<float>(audio, "Volume"), Is.EqualTo(expected).Within(0.0001f));
        Assert.That(ReadProperty<AudioSource>(audio, "MusicSource").volume, Is.EqualTo(expected).Within(0.0001f));
    }

    [UnityTest]
    public IEnumerator RestoreWeapon_EachWeaponKeepsItsItemIdAndAmmo()
    {
        yield return LoadCombatSceneAndWaitForCheckpoint(1);

        Component controller = FindActiveComponent(ResolveType("PlayerWeaponController"));
        Component data = ReadProperty<Component>(gameRoot, "Data");
        Type saveType = ResolveType("WeaponSaveData");
        var weapons = Resources.LoadAll("GameData/Items/Weapon", ResolveType("WeaponInfo"));
        Assert.That(weapons, Is.Not.Empty);
        foreach (var info in weapons)
        {
            string id = ReadProperty<string>(info, "ItemID");
            object save = Activator.CreateInstance(saveType);
            SetPrivateField(save, "weaponId", id);
            SetPrivateField(save, "currentAmmo", 1);
            InvokePublic(controller, "RestoreSaveData", save, data);
            yield return null;

            Component equipped = ReadProperty<Component>(controller, "CurrentWeapon");
            Assert.That(ReadProperty<object>(equipped, "WeaponInfo"), Is.SameAs(info), id);
            object captured = InvokePublic(controller, "CaptureSaveData");
            Assert.That(ReadProperty<string>(captured, "WeaponId"), Is.EqualTo(id), id);
            Assert.That(ReadProperty<int>(captured, "CurrentAmmo"), Is.EqualTo(1), id);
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
        DeactivateEnemies();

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
    public IEnumerator WaveClear_OnlyLastUpgradeSavesAndStartsNextWave()
    {
        yield return LoadCombatSceneAndWaitForCheckpoint(1);
        yield return WaitForActiveEnemies();
        Component spawner = FindActiveComponent(ResolveType("EnemySpawner"));
        Component power = FindActiveComponent(ResolveType("Power"));
        string path = Path.Combine(saveDirectory, "slot_1.json");
        byte[] waveOne = File.ReadAllBytes(path);

        InvokePublic(power, "AddExperience", 65f);
        yield return CompleteWaveDuringUpgrade(spawner);
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(waveOne));
        Assert.That((bool)InvokePublic(power, "SelectUpgrade", 0), Is.True);
        Assert.That(ReadProperty<bool>(power, "IsChoosingUpgrade"), Is.True);
        Assert.That(ReadProperty<int>(spawner, "CurrentWave"), Is.EqualTo(1));
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(waveOne));

        Assert.That((bool)InvokePublic(power, "SelectUpgrade", 0), Is.True);
        Assert.That(ReadProperty<int>(spawner, "CurrentWave"), Is.EqualTo(2));
        Assert.That(TryLoadActiveRun(out object run), Is.True);
        Assert.That(ReadProperty<int>(run, "NextWave"), Is.EqualTo(2));
        Assert.That(ReadProperty<int>(run, "PlayerLevel"), Is.EqualTo(3));
        object savedPower = ReadProperty<object>(run, "Power");
        Assert.That(ReadProperty<float>(savedPower, "CurrentExperience"), Is.EqualTo(5f));
        int ranks = 0;
        foreach (object upgrade in ReadListProperty(savedPower, "UpgradeRanks"))
            ranks += ReadProperty<int>(upgrade, "Rank");
        Assert.That(ranks, Is.EqualTo(2));
        Assert.That(File.ReadAllBytes(path + ".bak"), Is.EqualTo(waveOne));
    }

    [UnityTest]
    public IEnumerator DeferredDefeat_PrecedesNextWaveAndClearsOnlyOnce()
    {
        yield return LoadCombatSceneAndWaitForCheckpoint(1);
        yield return WaitForActiveEnemies();
        Component spawner = FindActiveComponent(ResolveType("EnemySpawner"));
        Component power = FindActiveComponent(ResolveType("Power"));
        Component game = ReadProperty<Component>(gameRoot, "Game");
        string path = Path.Combine(saveDirectory, "slot_1.json");
        byte[] waveOne = File.ReadAllBytes(path);

        InvokePublic(power, "AddExperience", 20f);
        yield return CompleteWaveDuringUpgrade(spawner);
        Component player = FindActiveComponent(ResolveType("PlayerController"));
        InvokeExact(player, "TakeDamage", new[] { typeof(float) }, 100000f);
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("ChoosingUpgrade"));
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(waveOne));

        Assert.That((bool)InvokePublic(power, "SelectUpgrade", 0), Is.True);
        Assert.That(ReadProperty<object>(game, "CurrentState").ToString(), Is.EqualTo("GameOver"));
        Assert.That(ReadProperty<int>(spawner, "CurrentWave"), Is.EqualTo(1));
        Assert.That(TryLoadActiveRun(out _), Is.False);
        Component run = FindActiveComponent(ResolveType("RunManager"));
        InvokePrivate(run, "HandleWaveCompleted", ReadProperty<int>(spawner, "TotalWaves"));
        Assert.That(File.ReadAllBytes(path + ".bak"), Is.EqualTo(waveOne));
        AssertFirstSlotState("NoActiveRun");
    }

    private static IEnumerator CompleteWaveDuringUpgrade(Component spawner)
    {
        int completedWave = 0;
        Action<int> onCompleted = wave => completedWave = wave;
        EventInfo completed = spawner.GetType().GetEvent("WaveCompleted");
        completed.AddEventHandler(spawner, onCompleted);
        try
        {
            DeactivateEnemies();
            for (int frame = 0; frame < 180 && completedWave == 0; frame++)
                yield return null;
            Assert.That(completedWave, Is.EqualTo(1));
            Assert.That(Time.timeScale, Is.Zero);
        }
        finally
        {
            completed.RemoveEventHandler(spawner, onCompleted);
        }
    }

    private static void DeactivateEnemies()
    {
        Type enemyType = ResolveType("EnemyBase");
        foreach (GameObject target in UnityEngine.Object.FindObjectsByType<GameObject>())
        {
            if (target.GetComponent(enemyType) != null)
                target.SetActive(false);
        }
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
