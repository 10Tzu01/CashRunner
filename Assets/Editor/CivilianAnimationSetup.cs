using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Creates dedicated civilian_female.controller and civilian_male.controller
/// and assigns them to the three Civilian prefabs.
/// </summary>
[InitializeOnLoad]
public static class CivilianAnimationSetup
{
    private const string FemaleCtrlPath = "Assets/controller/civilian_female.controller";
    private const string MaleCtrlPath = "Assets/controller/civilian_male.controller";

    private const string FemaleIdleFbx = "Assets/Kevin Iglesias/Human Animations/Animations/Female/Idles/HumanF@Idle01.fbx";
    private const string FemaleWalkFbx = "Assets/Kevin Iglesias/Human Animations/Animations/Female/Movement/Walk/HumanF@Walk01_Forward.fbx";
    private const string MaleIdleFbx = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle02.fbx";
    private const string MaleWalkFbx = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Walk/HumanM@Walk01_Forward.fbx";

    private const string FemalePrefab = "Assets/InGameUsed/Prefabs/Civilians/Civilian_Female.prefab";
    private const string MaleAPrefab = "Assets/InGameUsed/Prefabs/Civilians/Civilian_Male_A.prefab";
    private const string MaleBPrefab = "Assets/InGameUsed/Prefabs/Civilians/Civilian_Male_B.prefab";

    static CivilianAnimationSetup()
    {
        EditorApplication.delayCall += EnsureSetup;
    }

    [MenuItem("Tools/Setup Civilian Animations")]
    public static void EnsureSetup()
    {
        AnimatorController femaleCtrl = EnsureController(FemaleCtrlPath, FemaleIdleFbx, FemaleWalkFbx);
        AnimatorController maleCtrl = EnsureController(MaleCtrlPath, MaleIdleFbx, MaleWalkFbx);

        if (femaleCtrl != null) AssignController(FemalePrefab, femaleCtrl);
        if (maleCtrl != null)
        {
            AssignController(MaleAPrefab, maleCtrl);
            AssignController(MaleBPrefab, maleCtrl);
        }
    }

    private static AnimatorController EnsureController(string ctrlPath, string idlePath, string walkPath)
    {
        AnimationClip idleClip = LoadClip(idlePath);
        AnimationClip walkClip = LoadClip(walkPath);
        if (idleClip == null || walkClip == null) return null;

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
        if (controller != null) return controller;

        controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        controller.AddParameter("isIdle", AnimatorControllerParameterType.Bool);
        controller.AddParameter("isWalking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("isRunning", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle", new Vector3(260, 120, 0));
        idle.motion = idleClip;
        sm.defaultState = idle;

        AnimatorState walk = sm.AddState("Walk", new Vector3(520, 120, 0));
        walk.motion = walkClip;

        var toWalk = idle.AddTransition(walk);
        toWalk.hasExitTime = false;
        toWalk.duration = 0.15f;
        toWalk.AddCondition(AnimatorConditionMode.If, 0, "isWalking");

        var toIdle = walk.AddTransition(idle);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.15f;
        toIdle.AddCondition(AnimatorConditionMode.If, 0, "isIdle");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static void AssignController(string prefabPath, AnimatorController ctrl)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null) return;

        bool changed = false;
        Animator anim = root.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            if (anim.runtimeAnimatorController != ctrl)
            {
                anim.runtimeAnimatorController = ctrl;
                changed = true;
            }
            if (anim.applyRootMotion)
            {
                anim.applyRootMotion = false;
                changed = true;
            }
        }

        if (changed)
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        PrefabUtility.UnloadPrefabContents(root);
    }

    private static AnimationClip LoadClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }
}
