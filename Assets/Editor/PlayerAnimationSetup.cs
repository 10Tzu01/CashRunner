using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Automatically creates Assets/controller/player.controller (Idle, Walk, Run)
/// and assigns it to Assets/Scene Transfer/Player.prefab.
/// </summary>
[InitializeOnLoad]
public static class PlayerAnimationSetup
{
    private const string ControllerPath = "Assets/controller/player.controller";
    private const string PlayerPrefabPath = "Assets/Scene Transfer/Player.prefab";

    private const string IdleFbx = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle02.fbx";
    private const string WalkFbx = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Walk/HumanM@Walk01_Forward.fbx";
    private const string RunFbx = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_Forward.fbx";

    static PlayerAnimationSetup()
    {
        EditorApplication.delayCall += EnsureSetup;
    }

    [MenuItem("Tools/Setup Player Animation")]
    public static void EnsureSetup()
    {
        AnimationClip idleClip = LoadClip(IdleFbx);
        AnimationClip walkClip = LoadClip(WalkFbx);
        AnimationClip runClip = LoadClip(RunFbx);
        if (idleClip == null || walkClip == null || runClip == null)
            return;

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("isIdle", AnimatorControllerParameterType.Bool);
            controller.AddParameter("isWalking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("isRunning", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idle = sm.AddState("Idle", new Vector3(260, 120, 0));
            idle.motion = idleClip;
            sm.defaultState = idle;

            AnimatorState walk = sm.AddState("Walk", new Vector3(520, 40, 0));
            walk.motion = walkClip;

            AnimatorState run = sm.AddState("Run", new Vector3(520, 200, 0));
            run.motion = runClip;

            AddBoolTransition(idle, walk, "isWalking", true);
            AddBoolTransition(idle, run, "isRunning", true);

            AddBoolTransition(walk, idle, "isIdle", true);
            AddBoolTransition(walk, run, "isRunning", true);

            AddBoolTransition(run, idle, "isIdle", true);
            AddBoolTransition(run, walk, "isWalking", true);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        if (prefabRoot != null)
        {
            bool changed = false;
            Animator anim = prefabRoot.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                if (anim.runtimeAnimatorController != controller)
                {
                    anim.runtimeAnimatorController = controller;
                    changed = true;
                }
                if (anim.applyRootMotion)
                {
                    anim.applyRootMotion = false;
                    changed = true;
                }
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PlayerPrefabPath);
                Debug.Log("[PlayerAnimationSetup] Assigned player.controller to Player.prefab.");
            }
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private static AnimationClip LoadClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    private static void AddBoolTransition(AnimatorState from, AnimatorState to, string param, bool value)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.15f;
        t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, param);
    }
}
