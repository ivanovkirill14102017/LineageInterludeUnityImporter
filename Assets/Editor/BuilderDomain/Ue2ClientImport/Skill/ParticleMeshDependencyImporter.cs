using System;
using System.Collections.Generic;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using L2Viewer.SceneDomain.Services.MaterialServices;

internal static class ParticleMeshDependencyImporter
{
    public static void EnsureMeshDependencies(
        IReadOnlyList<SceneParticleEmitterData> emitters,
        string clientRoot,
        string sourcePackagePath,
        string outputKey,
        bool reuseExistingAssets,
        Action<string> log,
        MapImportExecutionContext context = null)
    {
        var references = (emitters ?? Array.Empty<SceneParticleEmitterData>())
            .Where(x => x != null)
            .SelectMany(x => x.MeshLayers ?? Array.Empty<SceneMeshEmitterLayerData>())
            .Select(TryGetMeshReference)
            .Where(x => x != null)
            .Distinct()
            .ToArray();
        if (references.Length == 0)
        {
            return;
        }

        try
        {
            var resolver = new SceneStaticMeshResolver(clientRoot, new BspTextureManager(clientRoot));
            var definitions = resolver.ResolveResourceReferences(sourcePackagePath, references);
            if (definitions.Count == 0)
            {
                return;
            }

            context?.ThrowIfCancellationRequested();
            StaticMeshDependencyAssetBuilder.EnsureStaticMeshPrefabs(
                definitions,
                clientRoot,
                outputKey,
                log,
                reuseExistingAssets,
                context);
        }
        catch (Exception exception)
        {
            log?.Invoke($"[Particles/MeshEmitter] Failed to resolve dependent mesh assets: {exception.Message}");
        }
    }

    private static SceneStaticMeshResourceReference TryGetMeshReference(SceneMeshEmitterLayerData layer)
    {
        try
        {
            return layer.MeshResourceReference;
        }
        catch
        {
            return null;
        }
    }
}
