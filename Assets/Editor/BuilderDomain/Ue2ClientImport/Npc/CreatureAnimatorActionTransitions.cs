using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

internal static class CreatureAnimatorActionTransitions
{
    internal static void CreateSemanticTransitions(
        AnimatorController controller,
        L2SkeletalCharacterAsset asset,
        AnimatorStateMachine stateMachine,
        IReadOnlyDictionary<string, AnimatorState> statesBySequenceName)
    {
        if (asset?.AnimationSequences == null)
        {
            return;
        }

        CreatureAnimatorModeTransitions.CreateModeTransitions(asset, statesBySequenceName);

        foreach (var sequence in asset.AnimationSequences)
        {
            if (sequence == null ||
                string.IsNullOrWhiteSpace(sequence.Name) ||
                !statesBySequenceName.TryGetValue(sequence.Name, out var sourceState))
            {
                continue;
            }

            if (sequence.IsOneShot)
            {
                AddAnyStateTriggerTransition(controller, stateMachine, sourceState, sequence.Name);
            }

            if (!sequence.IsOneShot)
            {
                continue;
            }

            foreach (var nextName in sequence.SuggestedNextSequenceNames ?? Array.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(nextName) || !statesBySequenceName.TryGetValue(nextName, out var targetState))
                {
                    continue;
                }

                if (sourceState.transitions.Any(x => x.destinationState == targetState))
                {
                    continue;
                }

                var transition = sourceState.AddTransition(targetState);
                transition.hasExitTime = true;
                transition.exitTime = 0.98f;
                transition.duration = 0.05f;
                transition.hasFixedDuration = true;
                transition.canTransitionToSelf = false;
            }
        }

        CreateSkillTriggerTransitions(controller, stateMachine, asset, statesBySequenceName);
    }

    private static void AddAnyStateTriggerTransition(
        AnimatorController controller,
        AnimatorStateMachine stateMachine,
        AnimatorState targetState,
        string sequenceName)
    {
        var parameterName = BuildSequenceTriggerParameterName(sequenceName);
        EnsureParameter(controller, parameterName, AnimatorControllerParameterType.Trigger);
        if (stateMachine.anyStateTransitions.Any(x => x.destinationState == targetState &&
                                                      x.conditions.Any(c => c.parameter == parameterName)))
        {
            return;
        }

        var transition = stateMachine.AddAnyStateTransition(targetState);
        transition.hasExitTime = false;
        transition.duration = 0.02f;
        transition.hasFixedDuration = true;
        transition.canTransitionToSelf = false;
        transition.AddCondition(AnimatorConditionMode.If, 0f, parameterName);
    }

    private static void CreateSkillTriggerTransitions(
        AnimatorController controller,
        AnimatorStateMachine stateMachine,
        L2SkeletalCharacterAsset asset,
        IReadOnlyDictionary<string, AnimatorState> statesBySequenceName)
    {
        foreach (var profile in asset?.RoutingProfiles ?? Array.Empty<L2SkeletalAnimationRoutingProfileData>())
        {
            foreach (var trigger in profile.SkillTriggers ?? Array.Empty<L2SkeletalSkillAnimationTriggerData>())
            {
                if (trigger == null ||
                    trigger.SkillId <= 0 ||
                    string.IsNullOrWhiteSpace(trigger.SequenceName) ||
                    !statesBySequenceName.TryGetValue(trigger.SequenceName, out var targetState))
                {
                    continue;
                }

                var parameterName = BuildSkillTriggerParameterName(trigger.SkillId, trigger.SequenceName);
                EnsureParameter(controller, parameterName, AnimatorControllerParameterType.Trigger);
                if (stateMachine.anyStateTransitions.Any(x => x.destinationState == targetState &&
                                                              x.conditions.Any(c => c.parameter == parameterName)))
                {
                    continue;
                }

                var transition = stateMachine.AddAnyStateTransition(targetState);
                transition.hasExitTime = false;
                transition.duration = 0.02f;
                transition.hasFixedDuration = true;
                transition.canTransitionToSelf = false;
                transition.AddCondition(AnimatorConditionMode.If, 0f, parameterName);
            }
        }
    }

    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        if (controller.parameters.All(x => !string.Equals(x.name, name, StringComparison.Ordinal)))
        {
            controller.AddParameter(name, type);
        }
    }

    private static string BuildSequenceTriggerParameterName(string sequenceName)
    {
        return $"Play_{AssetNameSanitizer.Sanitize(sequenceName)}";
    }

    private static string BuildSkillTriggerParameterName(int skillId, string sequenceName)
    {
        return $"Skill_{skillId}_{AssetNameSanitizer.Sanitize(sequenceName)}";
    }}
