using UnityEngine;

public class SlideFromRight : MonoBehaviour
{
    [SerializeField] private float slideDistance = 10f; // Units in world space, or pixels on a Canvas
    [SerializeField] private float slideDuration = 3f;
    [SerializeField] private float startDelay = 0f;

    private Vector3 targetPosition;

    private void Awake()
    {
        targetPosition = transform.localPosition;
    }

    private void OnEnable()
    {
        transform.localPosition = targetPosition;

        Vector3 startOffset = targetPosition + Vector3.right * slideDistance;

        iTween.MoveFrom(gameObject, iTween.Hash(
            "position", startOffset,
            "islocal", true,
            "time", slideDuration,
            "delay", startDelay,
            "easetype", iTween.EaseType.easeOutCubic
        ));
    }

    private void OnDisable()
    {
        iTween.Stop(gameObject, "move");
        transform.localPosition = targetPosition;
    }
}