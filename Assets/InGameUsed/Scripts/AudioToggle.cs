using UnityEngine;
using UnityEngine.UI;

public class AudioToggle : MonoBehaviour
{
    [SerializeField] private Toggle musicToggle;

    private void OnEnable()
    {
        if (musicToggle == null)
        {
            Debug.LogError("Music Toggle is not assigned!", this);
            return;
        }

        if (VolumeController.Instance == null)
        {
            Debug.LogError("VolumeController instance not found!", this);
            return;
        }

        musicToggle.SetIsOnWithoutNotify(
            VolumeController.Instance.IsMusicOn
        );

        musicToggle.onValueChanged.AddListener(OnToggleChanged);
    }

    private void OnDisable()
    {
        if (musicToggle != null)
            musicToggle.onValueChanged.RemoveListener(OnToggleChanged);
    }

    private void OnToggleChanged(bool isOn)
    {
        VolumeController.Instance.SetMusicEnabled(isOn);
    }
}