using System;
using UnityEngine;

// 系统设置管理器，负责加载、保存和应用系统设置
public class SettingsManager : MonoBehaviour, IMusicSettings
{
    private SaveManager saveManager;
    private SettingsSaveData currentSettings;

    public float MusicVolume => currentSettings.MusicVolume;
    public float MouseSensitivity => currentSettings.MouseSensitivity;
    public bool InvertY => currentSettings.InvertY;

    public event Action<SettingsSaveData> SettingsChanged;
    public event Action<float> MusicVolumeChanged;

    public void Init(SaveManager saveManager)
    {
        this.saveManager = saveManager;
        currentSettings = saveManager.LoadSettings();
    }
    // 应用新的系统设置，并保存到存档
    public void Apply(
        float musicVolume,
        float mouseSensitivity,
        bool invertY)
    {
        currentSettings = new SettingsSaveData(
            musicVolume,
            mouseSensitivity,
            invertY);

        saveManager.SaveSettings(currentSettings);
        SettingsChanged?.Invoke(currentSettings);
        MusicVolumeChanged?.Invoke(currentSettings.MusicVolume);
    }
}