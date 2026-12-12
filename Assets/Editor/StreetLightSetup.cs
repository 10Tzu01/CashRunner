using UnityEditor;
using UnityEngine;

/// <summary>
/// Configures StreetLampLight on Props_Street Light.prefab as a downward Spot light
/// positioned accurately under the pole's overhanging lamp head using its mesh bounds.
/// </summary>
[InitializeOnLoad]
public static class StreetLightSetup
{
    private const string PrefabPath = "Assets/SimplePoly City - Low Poly Assets/Prefab/Props/Props_Street Light.prefab";

    static StreetLightSetup()
    {
        EditorApplication.delayCall += EnsureSetup;
    }

    [MenuItem("Tools/Snap Street Light To Pole")]
    public static void EnsureSetup()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null) return;

        Transform lampTf = root.transform.Find("StreetLampLight");
        MeshFilter mf = root.GetComponent<MeshFilter>();
        if (lampTf != null && mf != null && mf.sharedMesh != null)
        {
            Bounds b = mf.sharedMesh.bounds;
            // Place just below the top of the lamp head, shifted toward the overhanging arm.
            float y = b.max.y - 0.15f;
            float z = b.center.z * 1.35f;
            float x = b.center.x * 1.35f;

            lampTf.localPosition = new Vector3(x, y, z);
            lampTf.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Light l = lampTf.GetComponent<Light>();
            if (l != null)
            {
                l.type = LightType.Spot;
                l.spotAngle = 95f;
                l.innerSpotAngle = 45f;
                l.range = 24f;
                l.intensity = 30f;
                l.shadows = LightShadows.None;
            }

            var bulb = lampTf.GetComponent<StreetLightBulb>();
            if (bulb != null)
            {
                bulb.maxIntensity = 30f;
                bulb.fadeSpeed = 15f;
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"[StreetLightSetup] Snapped StreetLampLight Spot light to {lampTf.localPosition} (mesh top={b.max.y:F2}).");
        }

        PrefabUtility.UnloadPrefabContents(root);
    }
}
