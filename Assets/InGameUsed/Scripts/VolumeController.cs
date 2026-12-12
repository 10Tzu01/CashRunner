
using UnityEngine;

public class VolumeController : MonoBehaviour
{
    public static VolumeController Instance { get; private set; }

    private const string MUSIC_KEY = "MusicEnabled";

    public bool IsMusicOn { get; private set; }

    private AudioSource currentMusic;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        IsMusicOn = PlayerPrefs.GetInt(MUSIC_KEY, 1) == 1;
    }

    public void SetMusicEnabled(bool enabled)
    {
        IsMusicOn = enabled;

        PlayerPrefs.SetInt(MUSIC_KEY, enabled ? 1 : 0);
        PlayerPrefs.Save();

        ApplyMusicSetting();
    }

    public void RegisterMusic(AudioSource music)
    {
        currentMusic = music;
        ApplyMusicSetting();
    }

    public void UnregisterMusic(AudioSource music)
    {
        if (currentMusic == music)
            currentMusic = null;
    }

    private void ApplyMusicSetting()
    {
        if (currentMusic != null)
        {
            currentMusic.mute = !IsMusicOn;
        }
    }
}
