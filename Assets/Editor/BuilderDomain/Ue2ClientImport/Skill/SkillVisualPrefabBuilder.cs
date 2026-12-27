#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using L2Viewer.SceneDomain.Services.MaterialServices;
using L2Viewer.UnrFile;
using UnityEditor;
using UnityEngine;
using NumericsVector3 = System.Numerics.Vector3;
using Object = UnityEngine.Object;

using SkillVisualDependencyContext = SkillVisualResourceAdapter.SkillVisualDependencyContext;

internal static class SkillVisualPrefabBuilder
{
    private static string PrefabOutputRoot => "Assets/L2Imported/Managed/SkillVisualPrefabs";
    private static string EffectModuleOutputRoot => $"{MapImportPaths.OutputRoot}/Managed/SkillEffectModules";

    internal static string Build(
        SceneSkillVisualData sceneData,
        L2SkillVisualAsset asset,
        SkillVisualDependencyContext dependencies,
        Action<string>? log)
    {
        var prefabPath = BuildSkillPrefabPath(sceneData);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            return prefabPath;
        var prefabRoot = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        try
        {
            var controller = prefabRoot.AddComponent<L2SkillVisualController>();
            var castPoint = new GameObject("CastPoint");
            castPoint.transform.SetParent(prefabRoot.transform, false);

            var targetPoint = new GameObject("TargetPoint");
            targetPoint.transform.SetParent(prefabRoot.transform, false);
            targetPoint.transform.localPosition = ComputeDefaultTargetOffset(sceneData);

            var stageContainer = new GameObject("Stages");
            stageContainer.transform.SetParent(prefabRoot.transform, false);

            var runtimeContainer = new GameObject("Runtime");
            runtimeContainer.transform.SetParent(prefabRoot.transform, false);

            var stageBindings = new List<L2SkillVisualStageBinding>();
            var effectModules = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
            foreach (var stage in sceneData.Stages.OrderBy(x => x.StageOrder).ThenBy(x => x.ObjectName, StringComparer.OrdinalIgnoreCase))
            {
                stageBindings.Add(BuildStagePlaybackBinding(stage, stageContainer.transform, dependencies, effectModules, log));
            }

            controller.Skill = asset;
            controller.CastPoint = castPoint.transform;
            controller.TargetPoint = targetPoint.transform;
            controller.StageContainer = stageContainer.transform;
            controller.RuntimeContainer = runtimeContainer.transform;
            controller.StageBindings = stageBindings.ToArray();
            controller.SelectedStageIndex = 0;

            ClientAssetPaths.EnsureParentFolderExists(prefabPath);
            var prefab = PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException($"Failed to save skill visual prefab: {prefabPath}");
            }

            log?.Invoke($"[Skill/Prefab] Saved preview prefab: {prefabPath}");
            return prefabPath;
        }
        finally
        {
            Object.DestroyImmediate(prefabRoot);
        }
    }

    private static void BuildLayerObject(
        SceneSkillVisualLayerData layer,
        Transform parent,
        SkillVisualDependencyContext dependencies,
        Action<string>? log,
        bool oneShot)
    {
        ParticleLayerBuilder.Build(layer.Particle, parent, BuildLayerObjectName(layer), dependencies.Resources, oneShot);
    }

    private static L2SkillVisualStageBinding BuildStagePlaybackBinding(
        SceneSkillVisualStageData stage,
        Transform stageContainer,
        SkillVisualDependencyContext dependencies,
        IDictionary<string, GameObject> effectModules,
        Action<string>? log)
    {
        var stageObject = new GameObject(BuildStageObjectName(stage));
        stageObject.transform.SetParent(stageContainer, false);
        var source = stageObject.AddComponent<L2SkillVisualStageSource>();
        source.SuperClassName = stage.SuperClassName;
        source.IsProjectile = stage.IsProjectile;
        source.ObjectName = stage.ObjectName;
        source.StageOrder = stage.StageOrder;
        source.Placement = SkillVisualAssetMapper.ConvertPlacement(stage.Placement);
        var oneShot = L2SkillVisualStageBinding.IsOneShot(stage.IsProjectile, SkillVisualAssetMapper.ResolvePhase(stage.Placement.Phase));
        var modulePrefab = ResolveEffectModulePrefab(stage, dependencies, effectModules, log);
        var module = PrefabUtility.InstantiatePrefab(modulePrefab, stageObject.transform) as GameObject
            ?? throw new InvalidOperationException($"Could not instantiate effect module '{stage.StageReference.Reference}'.");
        if (oneShot)
        {
            var beamParticles = new HashSet<ParticleSystem>(stage.Layers
                .Where(layer => layer.Particle is SceneBeamEmitterLayerData)
                .Select(layer => module.transform.Find(BuildLayerObjectName(layer))?.GetComponent<ParticleSystem>()
                    ?? throw new InvalidOperationException($"Effect module '{stage.ObjectName}' has no particle system for beam '{layer.ObjectName}'.")));
            foreach (var particle in module.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (beamParticles.Contains(particle))
                    continue;
                var main = particle.main;
                main.loop = false;
                var emission = particle.emission;
                emission.rateOverTime = 0f;
                if (main.maxParticles > short.MaxValue)
                    throw new NotSupportedException($"One-shot emitter '{particle.name}' has {main.maxParticles} particles, which exceeds Unity's burst limit.");
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)main.maxParticles) });
            }
        }

        stageObject.SetActive(false);
        return new L2SkillVisualStageBinding
        {
            StageOrder = stage.StageOrder,
            StageName = stage.ObjectName ?? stageObject.name,
            Role = L2SkillVisualStageBinding.ResolveRole(stage.IsProjectile, source.Placement, stage.ObjectName),
            Placement = source.Placement,
            StageRoot = stageObject
        };
    }

    private static GameObject ResolveEffectModulePrefab(
        SceneSkillVisualStageData stage,
        SkillVisualDependencyContext dependencies,
        IDictionary<string, GameObject> effectModules,
        Action<string>? log)
    {
        var reference = stage.StageReference.Reference;
        if (effectModules.TryGetValue(reference, out var cached))
            return cached;
        var path = ClientAssetPaths.BuildClientPackageAssetPath(
            EffectModuleOutputRoot, reference, "PF", "prefab", "SkillEffectModules");
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            effectModules.Add(reference, existing);
            return existing;
        }
        var root = new GameObject($"Effect_{stage.ObjectName}");
        try
        {
            foreach (var layer in stage.Layers.OrderBy(x => x.ExportIndex).ThenBy(x => x.ObjectName, StringComparer.OrdinalIgnoreCase))
                BuildLayerObject(layer, root.transform, dependencies, log, false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path)
                ?? throw new InvalidOperationException($"Could not save effect module '{reference}' to '{path}'.");
            effectModules.Add(reference, prefab);
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static string BuildSkillPrefabPath(SceneSkillVisualData data)
    {
        ClientAssetPaths.EnsureFolderExists(PrefabOutputRoot);
        return $"{PrefabOutputRoot}/{BuildSkillPrefabName(data)}.prefab";
    }

    private static string BuildSkillPrefabName(SceneSkillVisualData data)
    {
        var name = SkillVisualAssetMapper.ResolveDisplayName(data);
        return string.IsNullOrWhiteSpace(name)
            ? $"PF_Skill_{data.SkillId:D5}"
            : $"PF_Skill_{data.SkillId:D5}_{ClientAssetPaths.SanitizePathSegment(name, "Unnamed")}";
    }

    private static string BuildStageObjectName(SceneSkillVisualStageData stage)
    {
        return $"Stage_{stage.StageOrder:D2}_{ClientAssetPaths.SanitizePathSegment(stage.ObjectName, "Unnamed")}";
    }

    private static string BuildLayerObjectName(SceneSkillVisualLayerData layer)
    {
        var label = string.IsNullOrWhiteSpace(layer.LayerName) ? layer.ObjectName : layer.LayerName;
        return $"Layer_{layer.ExportIndex:D4}_{ClientAssetPaths.SanitizePathSegment(label, "Unnamed")}";
    }

    private static Vector3 ComputeDefaultTargetOffset(SceneSkillVisualData data)
    {
        return Vector3.forward * SkillVisualAssetMapper.ResolvePreviewTargetDistance(data);
    }

}
