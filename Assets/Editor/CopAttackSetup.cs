using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Automatically ensures Hook Punch (1).fbx is imported as Humanoid
/// and wired into Assets/controller/policeman.controller with an "attack" trigger.
/// </summary>
[InitializeOnLoad]
public static class CopAttackSetup
{
    private const string PunchFbxPath = "Assets/maximo animations/Hook Punch (1).fbx";
    private const string ControllerPath = "Assets/controller/policeman.controller";
    private const string AttackStateName = "Attack";
    private const string AttackTriggerName = "attack";
    private const string IdleStateName = "HumanM@Idle02";

    static CopAttackSetup()
    {
        EditorApplication.delayCall += EnsureSetup;
    }

    [MenuItem("Tools/Setup Cop Attack Animation")]
    public static void EnsureSetup()
    {
        var importer = AssetImporter.GetAtPath(PunchFbxPath) as ModelImporter;
        if (importer != null && importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.SaveAndReimport();
        }

        AnimationClip punchClip = AssetDatabase.LoadAllAssetsAtPath(PunchFbxPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null || punchClip == null || controller.layers.Length == 0)
            return;

        bool dirty = false;

        if (!controller.parameters.Any(p => p.name == AttackTriggerName))
        {
            controller.AddParameter(AttackTriggerName, AnimatorControllerParameterType.Trigger);
            dirty = true;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState attackState = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == AttackStateName);
        if (attackState == null)
        {
            attackState = sm.AddState(AttackStateName, new Vector3(350, 20, 0));
            dirty = true;
        }

        if (attackState.motion != punchClip)
        {
            attackState.motion = punchClip;
            dirty = true;
        }

        bool hasAnyTransition = sm.anyStateTransitions.Any(t => t.destinationState == attackState);
        if (!hasAnyTransition)
        {
            var anyToAttack = sm.AddAnyStateTransition(attackState);
            anyToAttack.hasExitTime = false;
            anyToAttack.duration = 0.08f;
            anyToAttack.canTransitionToSelf = false;
            anyToAttack.AddCondition(AnimatorConditionMode.If, 0, AttackTriggerName);
            dirty = true;
        }

        AnimatorState idleState = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == IdleStateName)
                                  ?? sm.defaultState;
        if (idleState != null && !attackState.transitions.Any(t => t.destinationState == idleState))
        {
            var exit = attackState.AddTransition(idleState);
            exit.hasExitTime = true;
            exit.exitTime = 0.85f;
            exit.duration = 0.15f;
            dirty = true;
        }

        if (dirty)
        {
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[CopAttackSetup] Wired Hook Punch animation into policeman.controller.");
        }
    }
}
