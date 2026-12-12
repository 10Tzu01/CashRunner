
using UnityEngine;

public class BackgroundMusic : MonoBehaviour
{
    private AudioSource audioSource;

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
