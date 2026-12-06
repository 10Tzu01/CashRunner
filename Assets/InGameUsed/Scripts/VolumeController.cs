using UnityEngine;

public class VolumeController : MonoBehaviour
{
    [Header("Music")]
    [SerializeField] private AudioSource musicSource;

    public bool IsMusicOn => musicSource != null && !musicSource.mute;

    public void SetMusicEnabled(bool isEnabled)
    {
        if (musicSource == null) return;

        musicSource.mute = !isEnabled;

        // Ensure playback starts if Play On Awake was off or audio was paused
        if (isEnabled && !musicSource.isPlaying)
        {
            musicSource.Play();
        }
    }
}