using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AudioToggle : MonoBehaviour
{
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private VolumeController volumeController;
    //[SerializeField] private TMP_Text labelText; // Optional

    private void OnEnable()
    {
        if (musicToggle == null || volumeController == null) return;

        bool isMusicOn = volumeController.IsMusicOn;

        // Sync checkbox without firing OnToggleChanged during setup
        musicToggle.SetIsOnWithoutNotify(isMusicOn);
        //UpdateLabelVisual(isMusicOn);

        musicToggle.onValueChanged.AddListener(OnToggleChanged);
    }

    private void OnDisable()
    {
        if (musicToggle == null) return;
        musicToggle.onValueChanged.RemoveListener(OnToggleChanged);
    }

    private void OnToggleChanged(bool isOn)
    {
        volumeController.SetMusicEnabled(isOn);
        //UpdateLabelVisual(isOn);
    }

    //private void UpdateLabelVisual(bool isOn)
    //{
    //    if (labelText == null) return;

    //    // Optional: strikethrough or dim when muted
    //    labelText.fontStyle = isOn ? FontStyles.Normal : FontStyles.Strikethrough;
    //    labelText.alpha = isOn ? 1.0f : 0.5f;
    //}
}
