using UnityEngine;

public class PulsingText : MonoBehaviour
{
    [SerializeField] private float pulseMultiplier = 1.1f;
    [SerializeField] private float pulseDuration = 1.0f;

    private void OnEnable()
    {
        iTween.ScaleBy(gameObject, iTween.Hash(
            "x", pulseMultiplier,
            "y", pulseMultiplier,
            "z", pulseMultiplier,
            "time", pulseDuration,
            "looptype", "pingpong",
            "easetype", iTween.EaseType.easeInOutSine
        ));
    }

    private void OnDisable()
    {
        iTween.Stop(gameObject, "scale");
        transform.localScale = Vector3.one;
    }
}
