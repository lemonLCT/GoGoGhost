using System;

public interface IMusicSettings
{
    float MusicVolume { get; }
    event Action<float> MusicVolumeChanged;
}
