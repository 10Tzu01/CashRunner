using UnityEngine;

public class AnimMenu : MonoBehaviour
{
    [SerializeField] private float minDelaySeconds = 4f;
    [SerializeField] private float maxDelaySeconds = 12f;

    private Animator animator;
    private float timer;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        ResetTimer();
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            animator.SetTrigger("animC");
            ResetTimer();
        }
    }

    private void ResetTimer()
    {
        timer = Random.Range(minDelaySeconds, maxDelaySeconds);
    }
}
