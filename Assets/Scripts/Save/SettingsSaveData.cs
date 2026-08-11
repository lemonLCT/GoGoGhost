using UnityEngine;

[System.Serializable]
public sealed class SettingsSaveData
{
    [SerializeField, Range(0f, 1f)] private float musicVolume = 1f;
    [SerializeField, Min(0f)] private float mouseSensitivity = 2f;
    [SerializeField] private bool invertY;

    public float MusicVolume => musicVolume;
    public float MouseSensitivity => mouseSensitivity;
    public bool InvertY => invertY;

    public SettingsSaveData()
        : this(1f, 2f, false)
    {
    }

    public SettingsSaveData(
        float musicVolume,
        float mouseSensitivity,
        bool invertY)
    {
        this.musicVolume = Mathf.Clamp01(musicVolume);
        this.mouseSensitivity = Mathf.Max(0f, mouseSensitivity);
        this.invertY = invertY;
    }
}