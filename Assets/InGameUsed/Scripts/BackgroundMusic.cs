
using UnityEngine;

public class BackgroundMusic : MonoBehaviour
{
    [Header("Music")]
    public AudioClip normalMusic;
    public AudioClip chaseMusic;

    private AudioSource audioSource;
    private bool isChaseMusicPlaying;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            Debug.LogError("AudioSource not found!", this);
            return;
        }

        if (VolumeController.Instance == null)
        {
            Debug.LogError("VolumeController not found!", this);
            return;
        }

        VolumeController.Instance.RegisterMusic(audioSource);

        PlayNormalMusic();
    }

    public void PlayNormalMusic()
    {
        if (normalMusic == null)
            return;

        SwitchMusic(normalMusic, false);
    }

    public void PlayChaseMusic()
    {
        if (chaseMusic == null)
            return;

        SwitchMusic(chaseMusic, true);
    }

    private void SwitchMusic(AudioClip clip, bool isChase)
    {
        if (audioSource == null || clip == null)
            return;

        if (audioSource.clip == clip && audioSource.isPlaying)
            return;

        isChaseMusicPlaying = isChase;

        audioSource.clip = clip;
        audioSource.loop = true;
        audioSource.Play();
    }

    private void OnDestroy()
    {
        if (VolumeController.Instance != null && audioSource != null)
        {
            VolumeController.Instance.UnregisterMusic(audioSource);
        }
    }
}
