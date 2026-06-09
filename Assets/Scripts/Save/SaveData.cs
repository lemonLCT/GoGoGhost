using UnityEngine;
using System;

[System.Serializable]
public class SaveData
{
    // public int version = 1;
    public string saveTime;
    // public string currentSceneName;
    // 具体保存的数据的类目

    // public PlayerSaveData player;
    [SerializeField] private InventorySave inventory;

    public InventorySave Inventory => inventory;
    // public EquipmentSaveData equipment;
    // public WorldSaveData world;
    // public QuestSaveData quest;
}