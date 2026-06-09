using System;
using UnityEngine;
using System.IO;

public class SaveManager : MonoBehaviour
{
    [Header("存档依赖")]
    [SerializeField] private DataManager dataManager; // 静态数据管理器，用于加载存档时还原物品引用。
    [SerializeField] private InventoryManager inventoryManager; // 背包管理器，提供背包存档数据导入导出。

    [Header("本地存档")]
    [SerializeField] private string saveKey = "GameSaveData"; // PlayerPrefs 中保存整包游戏存档的键名。

    public bool HasSave => PlayerPrefs.HasKey(saveKey);

    public void Init(DataManager dataManager, InventoryManager inventoryManager)
    {
        this.dataManager = dataManager;
        this.inventoryManager = inventoryManager;
    }

    public void SaveGame()
    {
        
        // GameSaveData saveData = new GameSaveData(inventoryManager.ToSaveData());
        // string saveJson = JsonUtility.ToJson(saveData);
        // PlayerPrefs.SetString(saveKey, saveJson);
        // PlayerPrefs.Save();
    }

    public void LoadGame()
    {
        
        // if (!PlayerPrefs.HasKey(saveKey))
        // {
        //     inventoryManager.LoadFromSaveData(null, dataManager);
        //     return;
        // }

        // string saveJson = PlayerPrefs.GetString(saveKey);
        // GameSaveData saveData = JsonUtility.FromJson<GameSaveData>(saveJson);
        // inventoryManager.LoadFromSaveData(saveData.Inventory, dataManager);
    }
}

// [Serializable]
// public sealed class GameSaveData
// {
//     [SerializeField] private InventorySaveData inventory; // 背包存档数据。

//     public InventorySaveData Inventory => inventory;

//     public GameSaveData()
//     {
//     }

//     public GameSaveData(InventorySaveData inventory)
//     {
//         this.inventory = inventory;
//     }
// }
