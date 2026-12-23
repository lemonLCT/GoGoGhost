using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class RunSaveData
{
    [SerializeField] private int nextWave = 1;
    [SerializeField] private int playerLevel = 1;
    [SerializeField] private InventorySave inventory = new InventorySave();
    [SerializeField] private PlayerSaveData player = new PlayerSaveData();
    [SerializeField] private PowerSaveData power = new PowerSaveData();
    [SerializeField] private WeaponSaveData weapon = new WeaponSaveData();

    public int NextWave => nextWave;
    public int PlayerLevel => power != null ? power.Level : playerLevel;
    public InventorySave Inventory => inventory;
    public PlayerSaveData Player => player;
    public PowerSaveData Power => power;
    public WeaponSaveData Weapon => weapon;

    public RunSaveData()
        : this(1, 1)
    {
    }

    public RunSaveData(int nextWave, int playerLevel)
        : this(
            nextWave,
            playerLevel,
            new InventorySave(),
            new PlayerSaveData(),
            new PowerSaveData(
                playerLevel,
                0f,
                new List<PowerUpgradeRankSave>()))
    {
    }

    public RunSaveData(
        int nextWave,
        int playerLevel,
        InventorySave inventory)
        : this(
            nextWave,
            playerLevel,
            inventory,
            new PlayerSaveData(),
            new PowerSaveData(
                playerLevel,
                0f,
                new List<PowerUpgradeRankSave>()))
    {
    }

    public RunSaveData(
        int nextWave,
        int playerLevel,
        InventorySave inventory,
        PlayerSaveData player,
        PowerSaveData power)
        : this(
            nextWave,
            playerLevel,
            inventory,
            player,
            power,
            new WeaponSaveData())
    {
    }

    public RunSaveData(
        int nextWave,
        int playerLevel,
        InventorySave inventory,
        PlayerSaveData player,
        PowerSaveData power,
        WeaponSaveData weapon)
    {
        this.nextWave = nextWave;
        this.playerLevel = playerLevel;
        this.inventory = inventory;
        this.player = player;
        this.power = power;
        this.weapon = weapon;
    }
}
