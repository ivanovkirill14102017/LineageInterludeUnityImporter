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

internal static class SkillVisualImportCoordinator
{
    public const string AssetOutputRoot = "Assets/L2Imported/ClientPackages/Skills";


    public sealed class ImportResult
    {
        public string AssetPath = string.Empty;
        public string PrefabPath = string.Empty;
        public L2SkillVisualAsset? Asset;
        public int TimingCount;
        public int SoundCount;
        public int StageCount;
        public int LayerCount;
        public int MobTriggerCount;
        public int MobVisualCount;
        public int WarningCount;
    }

    public static ImportResult ImportBySkillId(
        string clientRoot,
        int skillId,
        Action<string>? log = null,
        MapImportExecutionContext? context = null,
        int? npcId = null,
        string? npcSequenceName = null)
    {
        if (skillId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skillId), "Skill id must be positive.");
        }

        if (string.IsNullOrWhiteSpace(clientRoot))
        {
            throw new ArgumentException("Client root is required.", nameof(clientRoot));
        }

        var fullClientRoot = Path.GetFullPath(clientRoot);
        if (!Directory.Exists(fullClientRoot))
        {
            throw new DirectoryNotFoundException($"Client root was not found: '{fullClientRoot}'.");
        }

        context?.Report("Skill Visual", "Read SceneDomain skill data", 0.12f);
        log?.Invoke($"[Skill] Reading skill visual data for id={skillId}.");
        var sceneData = new SceneSkillVisualBuilder().Build(fullClientRoot, skillId, npcId, npcSequenceName);

        context?.ThrowIfCancellationRequested();
        context?.Report("Skill Visual", "Create Unity asset", 0.28f);
        var asset = SkillVisualAssetMapper.CreateSkillVisualAsset(sceneData);
        var assetPath = BuildSkillAssetPath(sceneData);
        asset = UnityAssetDatabaseUtility.CreateAssetIfMissing(asset, assetPath);

        var dependencies = SkillVisualResourceAdapter.SkillVisualDependencyContext.Empty;
        var prefabPath = string.Empty;
        if (sceneData.Stages.Count > 0)
        {
            context?.ThrowIfCancellationRequested();
            context?.Report("Skill Visual", "Import prefab dependencies", 0.48f);
            dependencies = SkillVisualDependencyImporter.Import(fullClientRoot, sceneData, log, context);

            context?.ThrowIfCancellationRequested();
            context?.Report("Skill Visual", "Build preview prefab", 0.78f);
            prefabPath = SkillVisualPrefabBuilder.Build(sceneData, asset, dependencies, log);
            asset.PreviewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            EditorUtility.SetDirty(asset);
        }
        else if (sceneData.Stages.Count == 0 && sceneData.MobVisuals.Count == 0)
        {
            log?.Invoke($"[Skill] Skill {skillId} has no visual reference in skillgrp.dat; imported metadata and sounds without a visual prefab.");
        }

        context?.Report("Skill Visual", "Save assets", 0.95f);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return new ImportResult
        {
            AssetPath = assetPath,
            PrefabPath = prefabPath,
            Asset = asset,
            TimingCount = asset.Timings.Length,
            SoundCount = sceneData.Sounds.Count,
            StageCount = sceneData.Stages.Count,
            LayerCount = sceneData.Stages.Sum(x => x.Layers.Count),
            MobTriggerCount = sceneData.MobTriggers.Count,
            MobVisualCount = sceneData.MobVisuals.Count,
            WarningCount = sceneData.Warnings.Count
        };
    }

    private static string BuildSkillAssetPath(SceneSkillVisualData data)
    {
        ClientAssetPaths.EnsureFolderExists(AssetOutputRoot);
        return $"{AssetOutputRoot}/SKILL_{data.SkillId:D5}.asset";
    }
}

