using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns additional cops per route as days progress.
/// Attach to Cops Routes (or any object) and assign it to DayManager.copSpawner.
/// </summary>
public class CopSpawner : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Cop prefab or scene cop template (e.g. TT_demo_police (1)).")]
    public GameObject copPrefab;
    [Tooltip("Parent object containing one child route per block (Cops Routes).")]
    public Transform routesRoot;

    [Header("Scaling Per Day")]
    [Min(1)] public int baseCopsPerRoute = 1;
    [Min(0)] public int extraCopsPerDay = 1;
    [Min(1)] public int maxCopsPerRoute = 4;
    [Tooltip("Keep true when 1 cop per route is already placed in the scene.")]
    public bool countExistingSceneCops = true;

    private readonly List<GameObject> spawnedCops = new List<GameObject>();

    public void SpawnForDay(int day)
    {
        ClearSpawned();

        if (copPrefab == null || routesRoot == null)
        {
            Debug.LogWarning("[CopSpawner] Missing copPrefab or routesRoot.", this);
            return;
        }

        int targetPerRoute = Mathf.Min(
            maxCopsPerRoute,
            baseCopsPerRoute + Mathf.Max(0, day - 1) * extraCopsPerDay
        );

        int existingPerRoute = countExistingSceneCops ? 1 : 0;
        int toSpawnPerRoute = Mathf.Max(0, targetPerRoute - existingPerRoute);
        if (toSpawnPerRoute <= 0) return;

        Transform player = null;
        GameObject playerGO = GameObject.FindGameObjectWithTag("Player");
        if (playerGO != null) player = playerGO.transform;

        int totalSlots = existingPerRoute + toSpawnPerRoute;

        for (int r = 0; r < routesRoot.childCount; r++)
        {
            Transform route = routesRoot.GetChild(r);
            int wpCount = route.childCount;
            if (wpCount == 0) continue;

            for (int c = 0; c < toSpawnPerRoute; c++)
            {
                // Spread cops evenly around the route; slot 0 is reserved for the existing scene cop.
                int slot = existingPerRoute + c;
                int wpIndex = Mathf.FloorToInt((slot / (float)totalSlots) * wpCount) % wpCount;
                Transform wp = route.GetChild(wpIndex);

                GameObject copGO = Instantiate(copPrefab, wp.position, Quaternion.identity);
                copGO.name = $"{copPrefab.name}_{route.name}_Day{day}_{c + 1}";
                spawnedCops.Add(copGO);

                if (copGO.TryGetComponent(out CopAIWithAnimation ai))
                    ai.Init(route, player);
            }
        }
    }

    public void ClearSpawned()
    {
        for (int i = spawnedCops.Count - 1; i >= 0; i--)
        {
            if (spawnedCops[i] != null)
                Destroy(spawnedCops[i]);
        }
        spawnedCops.Clear();
    }
}
