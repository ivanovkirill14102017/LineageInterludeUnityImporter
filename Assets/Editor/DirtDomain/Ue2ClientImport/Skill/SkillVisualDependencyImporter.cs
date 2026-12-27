#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using L2Viewer.SceneDomain.Services.MaterialServices;
using UnityEngine;

internal static class SkillVisualDependencyImporter
{
    internal static SkillVisualResourceAdapter.SkillVisualDependencyContext Import(
        string clientRoot,
        SceneSkillVisualData sceneData,
        Action<string>? log,
        MapImportExecutionContext? context)
    {
        ImportStaticMeshDependencies(clientRoot, sceneData, log, context);
        return new SkillVisualResourceAdapter.SkillVisualDependencyContext(
            new ParticleResourceContext(clientRoot, receiveShadows: false, suppressSpecular: true, log));
    }

    private static IReadOnlyDictionary<string, GameObject> ImportStaticMeshDependencies(
        string clientRoot,
        SceneSkillVisualData sceneData,
        Action<string>? log,
        MapImportExecutionContext? context)
    {
        var meshReferences = sceneData.Stages
            .SelectMany(x => x.Layers)
            .Select(SkillVisualResourceAdapter.BuildStaticMeshResourceReference)
            .Where(x => x != null)
            .Cast<SceneStaticMeshResourceReference>()
            .GroupBy(x => x.Id, EqualityComparer<SceneResourceId>.Default)
            .Select(x => x.First())
            .ToArray();
        if (meshReferences.Length == 0)
        {
            log?.Invoke("[Skill/Mesh] No static mesh references were found in skill layers.");
            return new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            var lineageEffectPath = Path.Combine(clientRoot, "system", "LineageEffect.u");
            var textureManager = new BspTextureManager(clientRoot);
            var meshResolver = new SceneStaticMeshResolver(clientRoot, textureManager);
            var definitions = meshResolver.ResolveResourceReferences(lineageEffectPath, meshReferences);
            log?.Invoke($"[Skill/Mesh] Resolved {definitions.Count} static mesh dependencies.");
            context?.ThrowIfCancellationRequested();
            return StaticMeshDependencyAssetBuilder.EnsureStaticMeshPrefabs(
                definitions,
                clientRoot,
                "Skills",
                log ?? (_ => { }),
                true,
                context);
        }
        catch (Exception ex)
        {
            log?.Invoke($"[Skill/Mesh] Static mesh dependency import failed: {ex.Message}");
            return new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        }
    }

}
