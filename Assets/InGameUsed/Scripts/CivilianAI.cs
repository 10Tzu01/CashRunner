using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Walks a civilian along a route of child waypoints (looping or back-and-forth)
/// using NavMeshAgent and Animator (isWalking / isIdle).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class CivilianAI : MonoBehaviour
{
    [Header("Route")]
    [Tooltip("Route object whose children are waypoints. If empty, picks the nearest route under routesRoot.")]
    public Transform route;
    [Tooltip("Optional parent containing multiple routes (e.g. Civilian Routes).")]
    public Transform routesRoot;
    [Tooltip("Tick = loop from last point to first. Untick = walk back and forth.")]
    public bool loopRoute = false;

    [Header("Movement")]
    public float walkSpeed = 2.2f;
    public float pointReachDistance = 0.8f;
    public float waitAtEnd = 1.5f;
    public float turnSpeed = 240f;

    [Header("Animation")]
    public Animator anim;
    public float movementThreshold = 0.1f;

    private NavMeshAgent agent;
    private Transform[] points;
    private int pointIndex;
    private int direction = 1;
    private float waitTimer;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (anim == null)
            anim = GetComponentInChildren<Animator>();

        if (anim != null)
            anim.applyRootMotion = false;

        agent.speed = walkSpeed;
        agent.angularSpeed = turnSpeed;
        agent.updateRotation = true;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        agent.avoidancePriority = 60 + Mathf.Abs(GetInstanceID()) % 35;

        HideAnyWeapons();
    }

    private void Start()
    {
        if (route == null && routesRoot != null)
            route = FindNearestRoute();

        if (route == null || route.childCount == 0)
        {
            Debug.LogWarning($"[CivilianAI] {name}: no route assigned.", this);
            return;
        }

        points = new Transform[route.childCount];
        for (int i = 0; i < route.childCount; i++)
            points[i] = route.GetChild(i);

        pointIndex = FindNearestPointIndex();
        agent.SetDestination(points[pointIndex].position);
    }

    private void Update()
    {
        UpdateAnimation();

        if (GameData.GamePause || points == null || points.Length == 0)
            return;

        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                agent.isStopped = false;
                AdvancePoint();
            }
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, pointReachDistance))
        {
            bool atEnd = !loopRoute && ((direction > 0 && pointIndex >= points.Length - 1) || (direction < 0 && pointIndex <= 0));
            if (atEnd && waitAtEnd > 0f)
            {
                waitTimer = waitAtEnd;
                agent.isStopped = true;
            }
            else
            {
                AdvancePoint();
            }
        }
    }

    private void AdvancePoint()
    {
        if (points.Length <= 1) return;

        if (loopRoute)
        {
            pointIndex = (pointIndex + 1) % points.Length;
        }
        else
        {
            if (pointIndex + direction >= points.Length || pointIndex + direction < 0)
                direction *= -1;
            pointIndex += direction;
        }

        agent.SetDestination(points[pointIndex].position);
    }

    private Transform FindNearestRoute()
    {
        Transform best = null;
        float bestSqr = float.MaxValue;
        for (int r = 0; r < routesRoot.childCount; r++)
        {
            Transform rt = routesRoot.GetChild(r);
            for (int p = 0; p < rt.childCount; p++)
            {
                float d = (rt.GetChild(p).position - transform.position).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = rt; }
            }
        }
        return best;
    }

    private int FindNearestPointIndex()
    {
        int best = 0;
        float bestSqr = float.MaxValue;
        for (int i = 0; i < points.Length; i++)
        {
            float d = (points[i].position - transform.position).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = i; }
        }
        return best;
    }

    private void UpdateAnimation()
    {
        if (anim == null || agent == null) return;
        Vector3 v = agent.velocity;
        v.y = 0f;
        bool moving = !GameData.GamePause && !agent.isStopped && v.magnitude > movementThreshold;

        anim.SetBool("isWalking", moving);
        anim.SetBool("isRunning", false);
        anim.SetBool("isIdle", !moving);
    }

    private void HideAnyWeapons()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            string lower = t.name.ToLowerInvariant();
            if (lower.StartsWith("w_") || lower.Contains("weapon") || lower.Contains("knife") || lower.Contains("baseball") || lower.Contains("gun") || lower.Contains("pistol"))
                t.gameObject.SetActive(false);
        }
    }
}
