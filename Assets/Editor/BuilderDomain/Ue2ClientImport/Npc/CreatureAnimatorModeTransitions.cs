using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

internal static class CreatureAnimatorModeTransitions
{
    private const string CombatModeParameter = "CombatMode";
    private const string SkillModeParameter = "SkillMode";

    internal static void EnsureCoreParameters(AnimatorController controller)
    {
        controller.AddParameter(CombatModeParameter, AnimatorControllerParameterType.Bool);
        controller.AddParameter(SkillModeParameter, AnimatorControllerParameterType.Bool);
    }

    internal static void CreateModeTransitions(
        L2SkeletalCharacterAsset asset,
        IReadOnlyDictionary<string, AnimatorState> statesBySequenceName)
    {
        var idleStates = ResolveStates(statesBySequenceName, EnumerateIdleCandidates(asset)).ToArray();
        var combatStates = ResolveStates(statesBySequenceName, EnumerateCombatIdleCandidates(asset)).ToArray();
        var skillStates = ResolveStates(statesBySequenceName, EnumerateSkillIdleCandidates(asset)).ToArray();

        foreach (var idleState in idleStates)
        {
            foreach (var combatState in combatStates)
            {
                AddBoolTransition(idleState, combatState, CombatModeParameter, true, SkillModeParameter, false);
            }

            foreach (var skillState in skillStates)
            {
                AddBoolTransition(idleState, skillState, SkillModeParameter, true);
            }
        }

        foreach (var combatState in combatStates)
        {
            foreach (var idleState in idleStates)
            {
                AddBoolTransition(combatState, idleState, CombatModeParameter, false, SkillModeParameter, false);
            }

            foreach (var skillState in skillStates)
            {
                AddBoolTransition(combatState, skillState, SkillModeParameter, true);
            }
        }

        foreach (var skillState in skillStates)
        {
            foreach (var combatState in combatStates)
            {
                AddBoolTransition(skillState, combatState, SkillModeParameter, false, CombatModeParameter, true);
            }

            foreach (var idleState in idleStates)
            {
                AddBoolTransition(skillState, idleState, SkillModeParameter, false, CombatModeParameter, false);
            }
        }
    }

    private static IEnumerable<string> EnumerateIdleCandidates(L2SkeletalCharacterAsset asset)
    {
        foreach (var profile in asset?.RoutingProfiles ?? Array.Empty<L2SkeletalAnimationRoutingProfileData>())
        {
            foreach (var candidate in profile.SuggestedDefaultSequenceNames ?? Array.Empty<string>())
            {
                yield return candidate;
            }
        }

        foreach (var sequence in asset?.AnimationSequences ?? Array.Empty<L2SkeletalAnimationSequenceData>())
        {
            if (sequence != null && string.Equals(sequence.Category, "idle", StringComparison.OrdinalIgnoreCase))
            {
                yield return sequence.Name;
            }
        }
    }

    private static IEnumerable<string> EnumerateCombatIdleCandidates(L2SkeletalCharacterAsset asset)
    {
        foreach (var profile in asset?.RoutingProfiles ?? Array.Empty<L2SkeletalAnimationRoutingProfileData>())
        {
            foreach (var candidate in profile.SuggestedCombatIdleSequenceNames ?? Array.Empty<string>())
            {
                yield return candidate;
            }
        }

        foreach (var sequence in asset?.AnimationSequences ?? Array.Empty<L2SkeletalAnimationSequenceData>())
        {
            if (sequence != null && string.Equals(sequence.Category, "combat_idle", StringComparison.OrdinalIgnoreCase))
            {
                yield return sequence.Name;
            }
        }
    }

    private static IEnumerable<string> EnumerateSkillIdleCandidates(L2SkeletalCharacterAsset asset)
    {
        foreach (var profile in asset?.RoutingProfiles ?? Array.Empty<L2SkeletalAnimationRoutingProfileData>())
        {
            foreach (var candidate in profile.SuggestedSkillIdleSequenceNames ?? Array.Empty<string>())
            {
                yield return candidate;
            }
        }

        foreach (var sequence in asset?.AnimationSequences ?? Array.Empty<L2SkeletalAnimationSequenceData>())
        {
            if (sequence != null && string.Equals(sequence.Category, "combat_skill_idle", StringComparison.OrdinalIgnoreCase))
            {
                yield return sequence.Name;
            }
        }
    }

    private static IEnumerable<AnimatorState> ResolveStates(
        IReadOnlyDictionary<string, AnimatorState> statesBySequenceName,
        IEnumerable<string> names)
    {
        var yielded = new HashSet<AnimatorState>();
        foreach (var name in names ?? Array.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(name) &&
                statesBySequenceName.TryGetValue(name, out var state) &&
                yielded.Add(state))
            {
                yield return state;
            }
        }
    }

    private static void AddBoolTransition(
        AnimatorState fromState,
        AnimatorState toState,
        string firstParameter,
        bool firstValue,
        string secondParameter = null,
        bool secondValue = false)
    {
        if (fromState == null || toState == null || fromState == toState)
        {
            return;
        }

        if (fromState.transitions.Any(x => x.destinationState == toState &&
                                           HasBoolCondition(x, firstParameter, firstValue) &&
                                           (secondParameter == null || HasBoolCondition(x, secondParameter, secondValue))))
        {
            return;
        }

        var transition = fromState.AddTransition(toState);
        transition.hasExitTime = false;
        transition.duration = 0.1f;
        transition.hasFixedDuration = true;
        transition.canTransitionToSelf = false;
        transition.AddCondition(firstValue ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, firstParameter);
        if (!string.IsNullOrWhiteSpace(secondParameter))
        {
            transition.AddCondition(secondValue ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, secondParameter);
        }
    }

    private static bool HasBoolCondition(AnimatorStateTransition transition, string parameterName, bool expectedValue)
    {
        var expectedMode = expectedValue ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot;
        return transition.conditions.Any(x => x.parameter == parameterName && x.mode == expectedMode);
    }

}
