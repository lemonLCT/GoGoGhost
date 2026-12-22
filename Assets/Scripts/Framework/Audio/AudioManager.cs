using System;
using UnityEngine;

[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    public static event Action<AudioManager> Starting;

    [Header("Music")]
    [SerializeField] private AudioClip[] musicTracks;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool loop = true;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField, Min(0)] private int startTrackIndex;

    [Header("Singleton")]
    [SerializeField] private bool useSingleton = true;
    [SerializeField] private bool dontDestroyOnLoad;

    private IMusicSettings musicSettings;
    public AudioClip[] MusicTracks => musicTracks;
    public AudioSource MusicSource => musicSource;

    public float Volume => volume;

    private void Awake()
    {
        ConfigureSingleton();
        ResolveMusicSource();
        ApplyMusicSourceSettings();
    }

    private void Start()
    {
        Starting?.Invoke(this);
        if (!playOnStart)
        {
            return;
        }

        if (HasTrackAt(startTrackIndex))
        {
            PlayMusic(startTrackIndex);
            return;
        }

        if (musicSource != null && musicSource.clip != null)
        {
            musicSource.Play();
        }
    }

    private void OnValidate()
    {
        volume = Mathf.Clamp01(volume);
        startTrackIndex = Mathf.Max(0, startTrackIndex);

        if (musicSource != null)
        {
            ApplyMusicSourceSettings();
        }
    }

    private void OnDestroy()
    {
        if (musicSettings != null)
            musicSettings.MusicVolumeChanged -= SetVolume;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Init(IMusicSettings settings)
    {
        if (musicSettings != null)
            musicSettings.MusicVolumeChanged -= SetVolume;

        musicSettings = settings;
        ResolveMusicSource();
        SetVolume(settings.MusicVolume);
        settings.MusicVolumeChanged += SetVolume;
    }

    public void PlayMusic(int index)
    {
        if (!HasTrackAt(index))
        {
            Debug.LogWarning($"{name} cannot play music track {index} because it is missing or out of range.", this);
            return;
        }

        PlayMusic(musicTracks[index]);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning($"{name} cannot play a null music clip.", this);
            return;
        }

        ResolveMusicSource();
        ApplyMusicSourceSettings();

        musicSource.clip = clip;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource == null)
        {
            return;
        }

        musicSource.Stop();
    }

    public void PauseMusic()
    {
        if (musicSource == null)
        {
            return;
        }

        musicSource.Pause();
    }

    public void ResumeMusic()
    {
        if (musicSource == null)
        {
            return;
        }

        musicSource.UnPause();
    }

    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);

        if (musicSource != null)
        {
            musicSource.volume = volume;
        }
    }

    private void ConfigureSingleton()
    {
        if (!useSingleton)
        {
            return;
        }

        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"Another AudioManager instance already exists on {Instance.name}. This instance will not replace it.", this);
            return;
        }

        Instance = this;

        if (dontDestroyOnLoad)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    private void ResolveMusicSource()
    {
        if (musicSource != null)
        {
            return;
        }

        musicSource = GetComponent<AudioSource>();

        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
        }
    }

    private void ApplyMusicSourceSettings()
    {
        if (musicSource == null)
        {
            return;
        }

        musicSource.playOnAwake = false;
        musicSource.loop = loop;
        musicSource.volume = volume;
    }

    private bool HasTrackAt(int index)
    {
        return musicTracks != null
            && index >= 0
            && index < musicTracks.Length
            && musicTracks[index] != null;
    }
}
