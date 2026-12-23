using System;
using System.Globalization;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    private enum SlotLoadResult
    {
        Empty,
        Primary,
        Backup,
        Corrupted
    }

    private const string SettingsFileName = "settings.json";
    private const int SlotCount = 3;

    [Header("存档依赖")]
    [SerializeField] private DataManager dataManager;       // 数据映射管理器
    [SerializeField] private InventoryManager inventoryManager;     // 背包管理器

    private ISaveStore saveStore;
    private int selectedSlot = 1;

    public int SelectedSlot => selectedSlot;

    public void Init(
        DataManager dataManager,
        InventoryManager inventoryManager)
    {
        string directory = Application.persistentDataPath;
#if UNITY_EDITOR
        if (GoGoGhostInput.Session.Length != 0)
            directory = System.IO.Path.Combine(GoGoGhostInput.DirectoryPath, "saves");
#endif
        Init(dataManager, inventoryManager, directory);
        Debug.Log($"存档目录：{directory}");
    }

    public void Init(
        DataManager dataManager,
        InventoryManager inventoryManager,
        string saveDirectoryPath)
    {
        InitWithStore(dataManager, inventoryManager, new LocalSaveStore(saveDirectoryPath));
    }

    public void InitWithStore(
        DataManager dataManager,
        InventoryManager inventoryManager,
        ISaveStore store)
    {
        this.dataManager = dataManager;
        this.inventoryManager = inventoryManager;
        saveStore = store;
    }

    public SaveSlotSummary[] GetSlotSummaries()
    {
        SaveSlotSummary[] summaries = new SaveSlotSummary[SlotCount];

        for (int i = 0; i < SlotCount; i++)
        {
            summaries[i] = CreateSlotSummary(i + 1);
        }

        return summaries;
    }

    public void SelectSlot(int slotNumber)
    {
        selectedSlot = slotNumber;
    }

    public bool TryLoadActiveRun(out RunSaveData runData)
    {
        SlotLoadResult result = ReadSlot(selectedSlot, out SaveData saveData);
        if ((result == SlotLoadResult.Primary || result == SlotLoadResult.Backup)
            && saveData.ActiveRun != null)
        {
            runData = saveData.ActiveRun;
            return true;
        }

        runData = null;
        return false;
    }

    public void SaveCheckpoint(RunSaveData runData)
    {
        WriteSelectedSlot(runData);
    }

    public void ClearActiveRun()
    {
        WriteSelectedSlot(null);
    }

    public void DeleteSlot(int slotNumber)
    {
        saveStore.Delete(GetSlotFileName(slotNumber));
    }


    // 系统设置数据，加载
    public SettingsSaveData LoadSettings()
    {
        if (saveStore.TryReadPrimary(SettingsFileName, out string primaryJson)
            && TryDeserializeSettings(primaryJson, out SettingsSaveData settings))
        {
            return settings;
        }
        // 如果主文件读取失败，尝试读取备份文件
        if (saveStore.TryReadBackup(SettingsFileName, out string backupJson)
            && TryDeserializeSettings(backupJson, out settings))
        {
            return settings;
        }

        return new SettingsSaveData();
    }

    public void SaveSettings(SettingsSaveData settings)
    {
        string json = JsonUtility.ToJson(settings);
        saveStore.Write(SettingsFileName, json);
    }

    public void SaveGame()
    {
    }

    public void LoadGame()
    {
    }
    
    // 尝试反序列化系统设置数据
    private static bool TryDeserializeSettings(
        string json,
        out SettingsSaveData settings)
    {
        try
        {
            settings = JsonUtility.FromJson<SettingsSaveData>(json);
            return settings != null;
        }
        catch (ArgumentException)
        {
            settings = null;
            return false;
        }
    }

    private SaveSlotSummary CreateSlotSummary(int slotNumber)
    {
        SlotLoadResult result = ReadSlot(slotNumber, out SaveData saveData);
        if (result == SlotLoadResult.Empty)
        {
            return new SaveSlotSummary(
                slotNumber,
                SaveSlotState.Empty,
                string.Empty,
                0,
                0);
        }

        if (result == SlotLoadResult.Corrupted)
        {
            return new SaveSlotSummary(
                slotNumber,
                SaveSlotState.Corrupted,
                string.Empty,
                0,
                0);
        }

        if (saveData.ActiveRun == null)
        {
            return new SaveSlotSummary(
                slotNumber,
                SaveSlotState.NoActiveRun,
                saveData.UpdatedAtUtc,
                0,
                0);
        }

        return new SaveSlotSummary(
            slotNumber,
            SaveSlotState.ActiveRun,
            saveData.UpdatedAtUtc,
            saveData.ActiveRun.NextWave,
            saveData.ActiveRun.PlayerLevel);
    }

    private void WriteSelectedSlot(RunSaveData runData)
    {
        string fileName = GetSlotFileName(selectedSlot);
        SlotLoadResult result = ReadSlot(selectedSlot, out SaveData existingData);
        if (result == SlotLoadResult.Corrupted)
        {
            throw new InvalidOperationException("损坏的存档槽位必须先删除。");
        }

        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        string createdAtUtc = result == SlotLoadResult.Empty
            ? now
            : existingData.CreatedAtUtc;

        if (result == SlotLoadResult.Backup)
        {
            saveStore.Write(fileName, JsonUtility.ToJson(existingData));
        }

        SaveData saveData = new SaveData(
            selectedSlot,
            createdAtUtc,
            now,
            runData);
        saveStore.Write(fileName, JsonUtility.ToJson(saveData));
    }

    private SlotLoadResult ReadSlot(int slotNumber, out SaveData saveData)
    {
        string fileName = GetSlotFileName(slotNumber);
        bool primaryExists = saveStore.TryReadPrimary(fileName, out string primaryJson);
        if (primaryExists && TryDeserializeSlot(primaryJson, slotNumber, out saveData))
        {
            return SlotLoadResult.Primary;
        }

        bool backupExists = saveStore.TryReadBackup(fileName, out string backupJson);
        if (backupExists && TryDeserializeSlot(backupJson, slotNumber, out saveData))
        {
            return SlotLoadResult.Backup;
        }

        saveData = null;
        return primaryExists || backupExists
            ? SlotLoadResult.Corrupted
            : SlotLoadResult.Empty;
    }

    private static bool TryDeserializeSlot(
        string json,
        int expectedSlotNumber,
        out SaveData saveData)
    {
        try
        {
            saveData = JsonUtility.FromJson<SaveData>(json);
            return saveData != null
                && saveData.Version == SaveData.CurrentVersion
                && saveData.SlotNumber == expectedSlotNumber
                && !string.IsNullOrEmpty(saveData.CreatedAtUtc)
                && !string.IsNullOrEmpty(saveData.UpdatedAtUtc);
        }
        catch (ArgumentException)
        {
            saveData = null;
            return false;
        }
    }

    private static string GetSlotFileName(int slotNumber)
    {
        return $"slot_{slotNumber}.json";
    }
}
