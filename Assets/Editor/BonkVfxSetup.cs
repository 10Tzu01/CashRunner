using UnityEditor;
using UnityEngine;

/// <summary>
/// Automatically creates Assets/cops/BonkVFX.prefab and assigns it to
/// TT_demo_police (1).prefab so every cop spawns a bonk burst on hit.
/// </summary>
[InitializeOnLoad]
public static class BonkVfxSetup
{
    private const string MatPath = "Assets/cops/BonkParticle.mat";
    private const string PrefabPath = "Assets/cops/BonkVFX.prefab";
    private const string PolicePrefabPath = "Assets/Scene Transfer/TT_demo_police (1).prefab";

    static BonkVfxSetup()
    {
        EditorApplication.delayCall += EnsureSetup;
    }

    [MenuItem("Tools/Setup Bonk VFX")]
    public static void EnsureSetup()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Particles/Standard Unlit")
                         ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                mat = new Material(shader);
                mat.color = new Color(1f, 0.85f, 0.2f, 1f);
                AssetDatabase.CreateAsset(mat, MatPath);
            }
        }

        GameObject bonkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (bonkPrefab == null)
        {
            var go = new GameObject("BonkVFX");
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.35f);
            main.gravityModifier = 0.6f;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.95f, 0.3f, 1f),
                new Color(1f, 0.45f, 0.1f, 1f)
            );
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null && mat != null)
                psr.sharedMaterial = mat;

            bonkPrefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
        }

        if (bonkPrefab == null) return;

        GameObject policeRoot = PrefabUtility.LoadPrefabContents(PolicePrefabPath);
        if (policeRoot != null)
        {
            var ai = policeRoot.GetComponentInChildren<CopAIWithAnimation>();
            if (ai != null && ai.bonkEffectPrefab != bonkPrefab)
            {
                ai.bonkEffectPrefab = bonkPrefab;
                PrefabUtility.SaveAsPrefabAsset(policeRoot, PolicePrefabPath);
                Debug.Log("[BonkVfxSetup] Created BonkVFX.prefab and assigned it to TT_demo_police (1).prefab.");
            }
            PrefabUtility.UnloadPrefabContents(policeRoot);
        }
    }
}
