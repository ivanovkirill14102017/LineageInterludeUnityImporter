using System;
using System.Collections.Generic;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using UnityEngine;

internal static class StaticMeshDependencyAssetBuilder
{
    public static IReadOnlyDictionary<string, GameObject> EnsureStaticMeshPrefabs(
        IReadOnlyDictionary<string, SceneStaticMeshDefinition> meshDefinitions,
        string clientPath,
        string mapKey,
        Action<string> log,
        bool reuseExistingMaterialTextureAssets = true,
        MapImportExecutionContext context = null)
    {
        if (meshDefinitions == null || meshDefinitions.Count == 0)
        {
            return new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        }

        var meshDir = ClientAssetPaths.SharedStaticMeshesRoot;
        var prefabDir = ClientAssetPaths.ManagedStaticMeshPrefabsRoot;
        var materialDir = ClientAssetPaths.SharedMaterialsRoot;
        var textureDir = ClientAssetPaths.SharedTexturesRoot;
        EnsureStaticMeshAssetFolders(meshDir, prefabDir, materialDir, textureDir);

        var filteredDefinitions = StaticMeshImportUtility.FilterMeshDefinitions(meshDefinitions);
        var shader = StaticMeshImportUtility.FindDefaultShader();

        log($"[StaticMesh/Ensure] Importing {filteredDefinitions.Count} mesh definitions for dependent assets.");
        context?.Report("Particles/Static Mesh Dependencies", "Texture import", 0.32f);

        var textureCatalog = StaticMeshTextureImporter.ImportTextures(
            filteredDefinitions,
            clientPath,
            mapKey,
            textureDir,
            reuseExistingMaterialTextureAssets,
            log);
        context?.ThrowIfCancellationRequested();
        context?.Report("Particles/Static Mesh Dependencies", "Material import", 0.50f);
        var materialCatalog = StaticMeshMaterialImporter.ImportMaterials(
            filteredDefinitions,
            mapKey,
            materialDir,
            shader,
            textureCatalog,
            reuseExistingMaterialTextureAssets);
        context?.ThrowIfCancellationRequested();
        context?.Report("Particles/Static Mesh Dependencies", "Mesh asset build", 0.68f);
        var meshCache = StaticMeshGeometryAssetBuilder.BuildMeshAssets(filteredDefinitions, meshDir, mapKey, context);
        var collisionMeshCache = StaticMeshGeometryAssetBuilder.BuildCollisionMeshAssets(filteredDefinitions, meshDir, mapKey, context);
        context?.ThrowIfCancellationRequested();
        context?.Report("Particles/Static Mesh Dependencies", "Prefab asset build", 0.86f);
        return StaticMeshPrefabBuilder.BuildPlacementAssets(meshCache, collisionMeshCache, materialCatalog, prefabDir, context)
            .Where(pair => pair.Value?.Prefab != null)
            .ToDictionary(pair => pair.Key, pair => pair.Value.Prefab, StringComparer.OrdinalIgnoreCase);
    }

    private static void EnsureStaticMeshAssetFolders(string meshDir, string prefabDir, string materialDir, string textureDir)
    {
        ClientAssetPaths.EnsureFolderExists(meshDir);
        ClientAssetPaths.EnsureFolderExists(prefabDir);
        ClientAssetPaths.EnsureFolderExists(materialDir);
        ClientAssetPaths.EnsureFolderExists(textureDir);
    }

}
