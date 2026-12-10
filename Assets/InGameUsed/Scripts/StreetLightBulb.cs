using UnityEngine;

/// <summary>
/// Attached to the child Light on street light poles.
/// Smoothly turns the lamp on/off based on DayManager.StreetLightsOn.
/// </summary>
[RequireComponent(typeof(Light))]
public class StreetLightBulb : MonoBehaviour
{
    public float maxIntensity = 30f;
    public float fadeSpeed = 15f;

    private Light lamp;
    private float currentIntensity;

    private void Awake()
    {
        lamp = GetComponent<Light>();
        if (maxIntensity <= 0f && lamp.intensity > 0f)
            maxIntensity = lamp.intensity;

        currentIntensity = DayManager.StreetLightsOn ? maxIntensity : 0f;
        lamp.intensity = currentIntensity;
        lamp.enabled = currentIntensity > 0.01f;
    }

    private void Update()
    {
        float target = DayManager.StreetLightsOn ? maxIntensity : 0f;
        if (Mathf.Approximately(currentIntensity, target))
            return;

        currentIntensity = Mathf.MoveTowards(currentIntensity, target, fadeSpeed * Time.deltaTime);
        lamp.intensity = currentIntensity;
        lamp.enabled = currentIntensity > 0.01f;
    }
}
