using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

internal static class CreatureAnimatorControllerBuilder
{
    public static AnimatorController Build(L2SkeletalCharacterAsset asset, string referenceText, string prefabRoot, CreatureAnimationClipBuilder.ClipBuildInfo[] clips, Action<string> log, out string notes, bool createSemanticTransitions = true)
    {
        if (clips == null || clips.Length == 0)
        {
            notes = "AnimatorController was not created because no clips were baked.";
            return null;
        }

        var controllerPath = ClientAssetPaths.BuildClientPackageAssetPath(
            $"{prefabRoot}/Controllers",
            referenceText,
            "AC",
            "controller",
            "AnimatorControllers");

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        var created = false;
        if (controller == null)
        {
            ClientAssetPaths.EnsureParentFolderExists(controllerPath);
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            created = true;
        }

        var createdNotes = PopulateController(controller, asset, clips, createSemanticTransitions);
        notes = created
            ? $"AnimatorController created: {createdNotes}"
            : $"AnimatorController rebuilt: {controllerPath}. {createdNotes}";
        log?.Invoke(created
            ? $"[SkinnedPOC] AnimatorController created: {controllerPath}"
            : $"[SkinnedPOC] AnimatorController rebuilt: {controllerPath}");
        return controller;
    }

    private static string PopulateController(
        AnimatorController controller,
        L2SkeletalCharacterAsset asset,
        CreatureAnimationClipBuilder.ClipBuildInfo[] clips,
        bool createSemanticTransitions)
    {
        var layer = EnsureBaseLayerStateMachineAsset(controller);

        ResetControllerParameters(controller);
        if (createSemanticTransitions)
        {
            CreatureAnimatorModeTransitions.EnsureCoreParameters(controller);
        }

        foreach (var childState in layer.stateMachine.states)
        {
            if (childState.state != null)
            {
                layer.stateMachine.RemoveState(childState.state);
            }
        }

        var statesBySequenceName = new Dictionary<string, AnimatorState>(StringComparer.OrdinalIgnoreCase);
        AnimatorState defaultState = null;
        foreach (var clipInfo in clips.Where(x => x.Clip != null))
        {
            var sequence = clipInfo.Sequence;
            var stateName = !string.IsNullOrWhiteSpace(sequence?.Name)
                ? sequence.Name
                : clipInfo.Clip.name;
            var state = layer.stateMachine.AddState(stateName);
            state.motion = clipInfo.Clip;
            state.writeDefaultValues = true;

            if (sequence != null)
            {
                if (!string.IsNullOrWhiteSpace(sequence.Name))
                {
                    statesBySequenceName[sequence.Name] = state;
                }
            }

            if (defaultState == null)
            {
                defaultState = state;
            }

        }

        if (createSemanticTransitions)
        {
            CreatureAnimatorActionTransitions.CreateSemanticTransitions(controller, asset, layer.stateMachine, statesBySequenceName);
        }
        defaultState = ResolveDefaultState(asset, statesBySequenceName) ?? defaultState;
        layer.stateMachine.defaultState = defaultState;
        controller.layers = new[] { layer };
        EditorUtility.SetDirty(layer.stateMachine);
        EditorUtility.SetDirty(controller);

        return defaultState != null
            ? $"AnimatorController created with {clips.Length} state(s); default state is '{defaultState.name}'."
            : "AnimatorController created without a default state.";
    }


    private static AnimatorControllerLayer EnsureBaseLayerStateMachineAsset(AnimatorController controller)
    {
        var layers = controller.layers;
        if (layers == null || layers.Length == 0)
        {
            layers = new[]
            {
                new AnimatorControllerLayer
                {
                    name = "Base Layer",
                    stateMachine = CreateStateMachineAsset(controller, "Base Layer")
                }
            };
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            return layers[0];
        }

        var layer = layers[0];
        if (layer.stateMachine == null)
        {
            layer.stateMachine = CreateStateMachineAsset(
                controller,
                string.IsNullOrWhiteSpace(layer.name) ? "Base Layer" : layer.name);
            layers[0] = layer;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
        }

        return layer;
    }

    private static AnimatorStateMachine CreateStateMachineAsset(AnimatorController controller, string layerName)
    {
        var stateMachine = new AnimatorStateMachine
        {
            name = string.IsNullOrWhiteSpace(layerName) ? "Base Layer" : layerName
        };
        AssetDatabase.AddObjectToAsset(stateMachine, controller);
        EditorUtility.SetDirty(stateMachine);
        return stateMachine;
    }

    private static AnimatorState ResolveDefaultState(
        L2SkeletalCharacterAsset asset,
        IReadOnlyDictionary<string, AnimatorState> statesBySequenceName)
    {
        foreach (var name in EnumeratePreferredDefaultSequenceNames(asset))
        {
            if (!string.IsNullOrWhiteSpace(name) && statesBySequenceName.TryGetValue(name, out var state))
            {
                return state;
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumeratePreferredDefaultSequenceNames(L2SkeletalCharacterAsset asset)
    {
        foreach (var profile in asset?.RoutingProfiles ?? Array.Empty<L2SkeletalAnimationRoutingProfileData>())
        {
            foreach (var candidate in profile.SuggestedDefaultSequenceNames ?? Array.Empty<string>())
            {
                yield return candidate;
            }

            foreach (var candidate in profile.SuggestedCombatIdleSequenceNames ?? Array.Empty<string>())
            {
                yield return candidate;
            }

            foreach (var candidate in profile.SuggestedSkillIdleSequenceNames ?? Array.Empty<string>())
            {
                yield return candidate;
            }
        }

        foreach (var sequence in asset?.AnimationSequences ?? Array.Empty<L2SkeletalAnimationSequenceData>())
        {
            if (sequence != null && sequence.SuggestedLoop && !sequence.IsOneShot)
            {
                yield return sequence.Name;
            }
        }
    }

    private static void ResetControllerParameters(AnimatorController controller)
    {
        foreach (var parameter in controller.parameters.ToArray())
        {
            controller.RemoveParameter(parameter);
        }
    }

}
