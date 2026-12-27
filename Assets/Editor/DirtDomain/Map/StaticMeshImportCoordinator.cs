using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using UnityEditor;
using UnityEngine;

internal static class StaticMeshImportCoordinator
{
    public static void BuildStaticMeshes(
        SceneInstancedMeshResult instancedResult,
        GameObject parent,
        string clientPath,
        string mapKey,
        string outputDir,
        Action<string> log,
        bool reuseExistingMaterialTextureAssets = true,
        bool placeRegularInstances = true,
        bool placeTerrainDecorations = true,
        bool convertTerrainDecorationsToTerrainVegetation = false,
        bool convertTreeInstancesToTerrainVegetation = true,
        bool placeTreeInstancesAsRegularInstances = false,
        TerrainImportData terrainImport = null,
        bool populateTerrainVegetation = true,
        bool removeExistingConvertedTerrainVegetationFallback = false,
        MapImportExecutionContext context = null)
    {
        var meshDir = ClientAssetPaths.SharedStaticMeshesRoot;
        var prefabDir = ClientAssetPaths.ManagedStaticMeshPrefabsRoot;
        var materialDir = ClientAssetPaths.SharedMaterialsRoot;
        var textureDir = ClientAssetPaths.SharedTexturesRoot;
        EnsureStaticMeshAssetFolders(meshDir, prefabDir, materialDir, textureDir);

        var meshDefinitions = StaticMeshImportUtility.FilterMeshDefinitions(instancedResult.UniqueMeshes);
        var shader = StaticMeshImportUtility.FindDefaultShader();

        log($"Building {meshDefinitions.Count} unique mesh assets...");

        log("[StaticMesh/Pipeline] START Texture import");
        context?.Report("Static Meshes", "Texture import", 0.34f);
        var textureStopwatch = Stopwatch.StartNew();
        var textureCatalog = StaticMeshTextureImporter.ImportTextures(
                meshDefinitions,
                clientPath,
                mapKey,
                textureDir,
                reuseExistingMaterialTextureAssets,
                log);
        textureStopwatch.Stop();
        log($"[StaticMesh/Pipeline] DONE Texture import ({textureStopwatch.Elapsed.TotalSeconds:F2}s)");

        log("[StaticMesh/Pipeline] START Material import");
        context?.ThrowIfCancellationRequested();
        context?.Report("Static Meshes", "Material import", 0.46f);
        var materialStopwatch = Stopwatch.StartNew();
        var materialCatalog = StaticMeshMaterialImporter.ImportMaterials(
                meshDefinitions,
                mapKey,
                materialDir,
                shader,
                textureCatalog,
                reuseExistingMaterialTextureAssets);
        materialStopwatch.Stop();
        log($"[StaticMesh/Pipeline] DONE Material import ({materialStopwatch.Elapsed.TotalSeconds:F2}s)");

        log("[StaticMesh/Pipeline] START Geometry asset build");
        context?.ThrowIfCancellationRequested();
        context?.Report("Static Meshes", "Geometry asset build", 0.58f);
        var geometryStopwatch = Stopwatch.StartNew();
        var meshCache = StaticMeshGeometryAssetBuilder.BuildMeshAssets(meshDefinitions, meshDir, mapKey, context);
        geometryStopwatch.Stop();
        log($"[StaticMesh/Pipeline] DONE Geometry asset build ({geometryStopwatch.Elapsed.TotalSeconds:F2}s)");

        log("[StaticMesh/Pipeline] START Collider prefab asset build");
        context?.ThrowIfCancellationRequested();
        context?.Report("Static Meshes", "Collider prefab asset build", 0.70f);
        var prefabStopwatch = Stopwatch.StartNew();
        var collisionMeshCache = StaticMeshGeometryAssetBuilder.BuildCollisionMeshAssets(meshDefinitions, meshDir, mapKey, context);
        var assetCache = StaticMeshPrefabBuilder.BuildPlacementAssets(meshCache, collisionMeshCache, materialCatalog, prefabDir, context);
        prefabStopwatch.Stop();
        log($"[StaticMesh/Pipeline] DONE Collider prefab asset build ({prefabStopwatch.Elapsed.TotalSeconds:F2}s)");

        log("[StaticMesh/Pipeline] START Instance placement");
        context?.ThrowIfCancellationRequested();
        context?.Report("Static Meshes", "Instance placement", 0.82f);
        var placementStopwatch = Stopwatch.StartNew();
        var regularInstances = instancedResult.Instances
            .Where(instance =>
                !StaticMeshImportUtility.IsGrassInstance(instance) &&
                (!convertTreeInstancesToTerrainVegetation || !StaticMeshImportUtility.IsTreeInstance(instance)))
            .ToArray();
        var grassInstances = instancedResult.Instances
            .Where(StaticMeshImportUtility.IsGrassInstance)
            .ToArray();
        var treeInstances = instancedResult.Instances
            .Where(StaticMeshImportUtility.IsTreeInstance)
            .ToArray();
        SceneStaticMeshInstance[] terrainTreeInstances;
        SceneStaticMeshInstance[] regularTreeInstances;
        if (convertTreeInstancesToTerrainVegetation)
        {
            var split = TerrainGrassDetailBuilder.SplitTreeInstancesByTerrainSurface(treeInstances, meshCache, parent, terrainImport, log);
            terrainTreeInstances = split.TerrainInstances;
            regularTreeInstances = split.RegularInstances;
        }
        else
        {
            terrainTreeInstances = Array.Empty<SceneStaticMeshInstance>();
            regularTreeInstances = treeInstances;
        }

        var treeToTerrainCount = terrainTreeInstances.Length;
        var treeAsRegularCount = regularTreeInstances.Length;
        log($"[StaticMesh/Pipeline] Regular instances: {regularInstances.Length}, grass-to-terrain instances: {grassInstances.Length}, tree-to-terrain instances: {treeToTerrainCount}, tree-as-regular instances: {treeAsRegularCount}.");

        SceneTerrainDecorationLayer[] terrainDecorationTerrainLayers = Array.Empty<SceneTerrainDecorationLayer>();
        SceneTerrainDecorationLayer[] terrainDecorationRegularLayers = Array.Empty<SceneTerrainDecorationLayer>();
        if (convertTerrainDecorationsToTerrainVegetation)
        {
            var split = TerrainGrassDetailBuilder.SplitTerrainDecorationLayersByTerrainSurface(
                instancedResult.TerrainDecorations,
                parent,
                terrainImport,
                clientPath,
                log);
            terrainDecorationTerrainLayers = split.TerrainLayers;
            terrainDecorationRegularLayers = split.RegularLayers;
        }
        else
        {
            terrainDecorationRegularLayers = instancedResult.TerrainDecorations?.ToArray() ?? Array.Empty<SceneTerrainDecorationLayer>();
        }

        if (removeExistingConvertedTerrainVegetationFallback)
        {
            context?.ThrowIfCancellationRequested();
            StaticMeshVegetationCleanup.RemoveExistingTerrainVegetationFallback(parent, terrainTreeInstances, terrainDecorationTerrainLayers, log);
        }

        if (placeRegularInstances)
        {
            context?.ThrowIfCancellationRequested();
            StaticMeshInstancePlacer.PlaceInstances(regularInstances, parent, assetCache, log);
        }

        var shouldPlaceRegularTreeInstances = regularTreeInstances.Length > 0 &&
                                              (placeRegularInstances || placeTreeInstancesAsRegularInstances);
        if (shouldPlaceRegularTreeInstances)
        {
            context?.ThrowIfCancellationRequested();
            StaticMeshInstancePlacer.PlaceInstances(regularTreeInstances, parent, assetCache, log);
        }

        if (populateTerrainVegetation)
        {
            context?.ThrowIfCancellationRequested();
            TerrainGrassDetailBuilder.PopulateTerrainVegetation(
                grassInstances,
                terrainTreeInstances,
                convertTerrainDecorationsToTerrainVegetation ? terrainDecorationTerrainLayers : null,
                parent,
                meshCache,
                materialCatalog,
                clientPath,
                outputDir,
                mapKey,
                log);
        }

        if (placeTerrainDecorations)
        {
            context?.ThrowIfCancellationRequested();
            TerrainDecorationInstancePlacer.PlaceDecorations(terrainDecorationRegularLayers, parent, assetCache, clientPath, log);
        }
        placementStopwatch.Stop();
        log($"[StaticMesh/Pipeline] DONE Instance placement ({placementStopwatch.Elapsed.TotalSeconds:F2}s)");
    }

    private static void EnsureStaticMeshAssetFolders(string meshDir, string prefabDir, string materialDir, string textureDir)
    {
        ClientAssetPaths.EnsureFolderExists(meshDir);
        ClientAssetPaths.EnsureFolderExists(prefabDir);
        ClientAssetPaths.EnsureFolderExists(materialDir);
        ClientAssetPaths.EnsureFolderExists(textureDir);
    }

}
