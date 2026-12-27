#nullable enable
using System;
using System.IO;
using System.Linq;
using L2Viewer.SceneDomain.Services.CharacterServices;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class SkillVisualScenePreviewFactory
{
    private const float CapsuleCenterHeight = L2SkillVisualController.DefaultCreatureHeight * 0.5f;

    public static L2SkillVisualController Create(L2SkillVisualAsset skill, string clientRoot, L2MobSkillVisualData? mobVisual = null, Action<string>? log = null)
    {
        if (skill == null)
        {
            throw new ArgumentNullException(nameof(skill));
        }

        var root = new GameObject(BuildRootName(skill));
        Undo.RegisterCreatedObjectUndo(root, "Create skill visual preview rig");

        var targetDistance = ResolveTargetDistance(skill);
        var caster = CreateCapsule("Caster", root.transform, new Vector3(0f, CapsuleCenterHeight, 0f));
        CreateBodyAnchors(caster.transform);
        L2CreatureWardrobe? mobWardrobe = null;
        if (mobVisual != null)
        {
            mobWardrobe = CreateMobCaster(caster, clientRoot, mobVisual, log);
        }
        var targetActor = caster.transform;
        if (targetDistance > 0f)
        {
            var target = CreateCapsule("Target", root.transform, new Vector3(0f, CapsuleCenterHeight, targetDistance));
            CreateBodyAnchors(target.transform);
            target.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            targetActor = target.transform;
        }

        var castPoint = CreateAnchor("CastPoint", caster.transform, new Vector3(0f, -CapsuleCenterHeight, 0f));
        var targetPoint = CreateAnchor("TargetPoint", targetActor, new Vector3(0f, -CapsuleCenterHeight, 0f));

        var stageContainer = new GameObject("Stages");
        stageContainer.transform.SetParent(root.transform, false);

        var runtimeContainer = new GameObject("Runtime");
        runtimeContainer.transform.SetParent(root.transform, false);

        var controller = caster.AddComponent<L2SkillVisualController>();
        controller.CastPoint = castPoint.transform;
        controller.TargetPoint = targetPoint.transform;
        controller.StageContainer = stageContainer.transform;
        controller.RuntimeContainer = runtimeContainer.transform;
        controller.ApplySkillTemplate(skill);
        controller.MobCasterWardrobe = mobWardrobe;
        if (mobVisual != null)
        {
            controller.MobNpcId = mobVisual.NpcId;
            controller.MobSequenceName = mobVisual.SequenceName;
        }
        controller.CastPoint = castPoint.transform;
        controller.TargetPoint = targetPoint.transform;
        controller.StageContainer = stageContainer.transform;
        controller.RuntimeContainer = runtimeContainer.transform;
        controller.CastPoint.localPosition = new Vector3(0f, -CapsuleCenterHeight, 0f);
        controller.TargetPoint.localPosition = new Vector3(0f, -CapsuleCenterHeight, 0f);

        caster.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

        Selection.activeObject = controller;
        EditorGUIUtility.PingObject(controller);
        EditorSceneManager.MarkSceneDirty(root.scene);
        return controller;
    }

    private static L2CreatureWardrobe CreateMobCaster(GameObject caster, string clientRoot, L2MobSkillVisualData visual, Action<string>? log)
    {
        var separator = visual.MeshReference.LastIndexOf('.');
        if (separator <= 0 || separator == visual.MeshReference.Length - 1 || !File.Exists(visual.MeshPackagePath))
        {
            throw new InvalidOperationException($"NPC {visual.NpcId} has no valid mesh resource '{visual.MeshReference}'.");
        }

        var meshName = visual.MeshReference.Substring(separator + 1);
        var source = new SceneSkeletalMeshResolver().ResolveAssetNamed(visual.MeshPackagePath, meshName);
        var reference = ClientAssetPaths.BuildReferenceText(Path.GetFileNameWithoutExtension(visual.MeshPackagePath), meshName, meshName);
        var imported = CreaturePrefabImportCoordinator.BuildFromResolvedAsset(
            clientRoot,
            source,
            CreatureNpcImportBuilder.PrefabOutputRoot,
            CreatureNpcImportBuilder.AssetOutputRoot,
            reference,
            prefabNameSuffix: null,
            displayLabel: meshName,
            log);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(imported.PrefabPath)
            ?? throw new InvalidOperationException($"NPC prefab was not created: '{imported.PrefabPath}'.");
        var instance = PrefabUtility.InstantiatePrefab(prefab, caster.transform) as GameObject
            ?? throw new InvalidOperationException($"NPC prefab could not be instantiated: '{imported.PrefabPath}'.");
        instance.name = $"NPC_{visual.NpcId}_{meshName}";
        instance.transform.localPosition = new Vector3(0f, -CapsuleCenterHeight, 0f);
        instance.transform.localRotation = Quaternion.identity;
        var casterScale = caster.transform.localScale;
        instance.transform.localScale = new Vector3(1f / casterScale.x, 1f / casterScale.y, 1f / casterScale.z);
        var bodyRenderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (bodyRenderers.Length == 0)
        {
            throw new InvalidOperationException($"NPC {visual.NpcId} prefab has no skinned body mesh.");
        }
        var bodyBounds = bodyRenderers[0].bounds;
        foreach (var bodyRenderer in bodyRenderers.Skip(1))
        {
            bodyBounds.Encapsulate(bodyRenderer.bounds);
        }
        var collider = caster.GetComponent<CapsuleCollider>();
        collider.center = caster.transform.InverseTransformPoint(bodyBounds.center);
        collider.radius = Mathf.Max(bodyBounds.extents.x / Mathf.Abs(caster.transform.lossyScale.x),
            bodyBounds.extents.z / Mathf.Abs(caster.transform.lossyScale.z));
        collider.height = Mathf.Max(bodyBounds.size.y / Mathf.Abs(caster.transform.lossyScale.y), 2f * collider.radius);
        var wardrobe = instance.GetComponent<L2CreatureWardrobe>()
            ?? throw new InvalidOperationException($"NPC prefab '{imported.PrefabPath}' has no L2CreatureWardrobe.");
        var sequences = wardrobe.Archetype?.BaseAsset?.AnimationSequences ?? Array.Empty<L2SkeletalAnimationSequenceData>();
        var animationIndex = Array.FindIndex(sequences, x => string.Equals(x?.Name, visual.SequenceName, StringComparison.OrdinalIgnoreCase));
        if (animationIndex < 0)
        {
            throw new InvalidOperationException($"NPC {visual.NpcId} prefab has no animation '{visual.SequenceName}'.");
        }
        wardrobe.SelectedAnimationIndex = animationIndex;
        var capsuleRenderer = caster.GetComponent<MeshRenderer>();
        if (capsuleRenderer != null)
        {
            capsuleRenderer.enabled = false;
        }
        return wardrobe;
    }

    private static GameObject CreateCapsule(string name, Transform parent, Vector3 localPosition)
    {
        var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        capsule.name = name;
        capsule.transform.SetParent(parent, false);
        capsule.transform.localPosition = localPosition;
        capsule.transform.localScale = new Vector3(0.65f, 1f, 0.65f);
        var collider = capsule.GetComponent<CapsuleCollider>();
        collider.height = L2SkillVisualController.DefaultCreatureHeight;
        collider.radius = 0.5f;
        return capsule;
    }

    private static void CreateBodyAnchors(Transform capsule)
    {
        CreateAnchor("RightHand", capsule, new Vector3(0.35f, 0.35f, 0f));
        CreateAnchor("LeftHand", capsule, new Vector3(-0.35f, 0.35f, 0f));
        CreateAnchor("LeftArm", capsule, new Vector3(-0.38f, 0.55f, 0f));
        CreateAnchor("RightFoot", capsule, new Vector3(0.16f, -0.85f, 0f));
        CreateAnchor("LeftFoot", capsule, new Vector3(-0.16f, -0.85f, 0f));
    }

    private static GameObject CreateAnchor(string name, Transform parent, Vector3 localPosition)
    {
        var anchor = new GameObject(name);
        anchor.transform.SetParent(parent, false);
        anchor.transform.localPosition = localPosition;
        return anchor;
    }

    private static float ResolveTargetDistance(L2SkillVisualAsset skill)
    {
        return skill.PreviewTargetDistance;
    }

    private static string BuildRootName(L2SkillVisualAsset skill)
    {
        var label = string.IsNullOrWhiteSpace(skill.DisplayName)
            ? $"Skill_{skill.SkillId:D5}"
            : $"{skill.SkillId:D5}_{skill.DisplayName}";
        return $"SkillPreview_{ClientAssetPaths.SanitizePathSegment(label)}";
    }
}
