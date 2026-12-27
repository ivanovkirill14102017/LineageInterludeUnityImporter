using System;
using System.Collections.Generic;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using UnityEditor;
using UnityEngine;

internal static class AbnormalEffectCatalogImporter
{
    private const string AssetRoot = "Assets/L2Imported/ClientPackages/AbnormalEffects";
    private const string PrefabRoot = "Assets/L2Imported/Managed/AbnormalEffectPrefabs";

    public static AbnormalEffectCatalogAsset Import(string clientRoot, Action<string> log)
    {
        if (log == null)
            throw new ArgumentNullException(nameof(log));

        var source = new SceneAbnormalEffectCatalogBuilder().Build(clientRoot);
        var modules = source.Effects.SelectMany(x => x.Emitters)
            .GroupBy(x => x.Resource.Reference, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.First())
            .ToArray();
        var prefabByReference = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        foreach (var module in modules)
        {
            ParticleMeshDependencyImporter.EnsureMeshDependencies(
                new[] { module.Emitter },
                clientRoot,
                module.Resource.PackagePath,
                module.Resource.Reference,
                reuseExistingAssets: true,
                log);

            var root = new GameObject(module.Resource.ObjectName);
            try
            {
                ParticleAssetBuilder.BuildParticles(new[] { module.Emitter }, clientRoot, AssetRoot, root, log);
                var prefabPath = ClientAssetPaths.BuildClientPackageAssetPath(
                    PrefabRoot, module.Resource.Reference, "PF", "prefab", "AbnormalEffects");
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (prefab == null)
                    throw new InvalidOperationException($"Failed to save abnormal effect prefab '{prefabPath}'.");
                prefabByReference.Add(module.Resource.Reference, prefab);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        var asset = ScriptableObject.CreateInstance<AbnormalEffectCatalogAsset>();
        asset.Effects = source.Effects.Select(effect => new AbnormalEffectEntry
        {
            Mask = checked((int)effect.Mask),
            ClientClassName = effect.ClientClassName,
            Emitters = effect.Emitters.Select(emitter => new AbnormalEffectEmitter
            {
                Reference = emitter.Resource.Reference,
                Prefab = prefabByReference[emitter.Resource.Reference]
            }).ToArray()
        }).ToArray();
        ClientAssetPaths.EnsureFolderExists(AssetRoot);
        asset = UnityAssetDatabaseUtility.CreateOrReplaceAsset(asset, $"{AssetRoot}/AbnormalEffectCatalog.asset");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        log?.Invoke($"[Abnormal Effects] Imported {asset.Effects.Length} native states and {modules.Length} shared emitter modules.");
        return asset;
    }
}
