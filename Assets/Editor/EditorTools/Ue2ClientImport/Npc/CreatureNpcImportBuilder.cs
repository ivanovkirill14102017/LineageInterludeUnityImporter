using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using L2Viewer.SceneDomain.Services.CharacterServices;
using L2Viewer.SceneDomain.Services.MaterialServices;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

internal static class CreatureNpcImportBuilder
{
    public static string PrefabOutputRoot => ClientAssetPaths.ManagedCreaturePrefabsRoot;
    public static string AssetOutputRoot => ClientAssetPaths.SharedSkeletalCharactersRoot;

    internal readonly struct ImportResult
    {
        public ImportResult(string prefabPath)
        {
            PrefabPath = prefabPath;
        }

        public string PrefabPath { get; }
    }

    public static ImportResult Import(string clientRoot, string packageRelativePath, string meshName, Action<string> log)
    {
        var packagePath = Path.Combine(clientRoot ?? string.Empty, packageRelativePath ?? string.Empty);
        if (string.IsNullOrWhiteSpace(packagePath) || !File.Exists(packagePath))
        {
            throw new FileNotFoundException("UKX package was not found.", packagePath);
        }

        if (string.IsNullOrWhiteSpace(meshName))
        {
            throw new InvalidOperationException("Mesh name is required.");
        }

        log($"Reading shared skeletal asset from package: {packagePath}");
        var resolver = new SceneSkeletalMeshResolver();
        var sharedAsset = resolver.ResolveAssetNamed(packagePath, meshName);
        log($"Shared asset loaded. Bones={sharedAsset.Skeleton.Bones.Count}, Points={sharedAsset.Mesh.Points.Count}, Faces={sharedAsset.Mesh.Faces.Count}, Sequences={sharedAsset.AnimationSet.Sequences.Count}.");

        var characterName = string.IsNullOrWhiteSpace(meshName) ? sharedAsset.MeshObjectName : meshName;
        var referenceText = ClientAssetPaths.BuildReferenceText(
            Path.GetFileNameWithoutExtension(packagePath),
            sharedAsset.MeshObjectName ?? characterName,
            characterName);
        var result = CreaturePrefabImportCoordinator.BuildFromResolvedAsset(
            clientRoot,
            sharedAsset,
            PrefabOutputRoot,
            AssetOutputRoot,
            referenceText,
            prefabNameSuffix: null,
            displayLabel: characterName,
            log);
        log($"Prefab ready: {result.PrefabPath}");

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(result.PrefabPath);
        if (prefab != null)
        {
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance != null)
            {
                instance.name = prefab.name;
                Selection.activeObject = instance;
                log("Prefab instantiated into the current scene and selected.");
            }
        }

        return new ImportResult(result.PrefabPath);
    }

    public static ImportResult ImportByIdentifier(string clientRoot, string creatureIdentifier, Action<string> log)
    {
        var visual = new SceneCreatureVisualResolver().Resolve(clientRoot, creatureIdentifier);
        var resolved = visual == null
            ? CreatureMeshLocator.ResolveByIdentifier(clientRoot, creatureIdentifier, log)
            : new CreatureMeshLocator.ResolvedCreaturePackage(
                visual.MeshResource.PackagePath,
                new SceneSkeletalMeshResolver().ResolveAssetNamed(visual.MeshResource.PackagePath, visual.MeshResource.ObjectName));
        var characterName = visual != null
            ? visual.MeshResource.ObjectName
            : string.IsNullOrWhiteSpace(creatureIdentifier)
            ? resolved.SharedAsset.MeshObjectName
            : CreatureIdentifierUtility.NormalizeCreatureIdentifier(creatureIdentifier);
        characterName = string.IsNullOrWhiteSpace(characterName)
            ? resolved.SharedAsset.MeshObjectName
            : characterName;

        log?.Invoke($"Resolved '{characterName}' in package: {resolved.PackagePath}");

        var referenceText = ClientAssetPaths.BuildReferenceText(
            Path.GetFileNameWithoutExtension(resolved.PackagePath),
            resolved.SharedAsset.MeshObjectName ?? characterName,
            characterName);
        var result = CreaturePrefabImportCoordinator.BuildFromResolvedAsset(
            clientRoot,
            resolved.SharedAsset,
            PrefabOutputRoot,
            AssetOutputRoot,
            referenceText,
            prefabNameSuffix: null,
            displayLabel: characterName,
            log,
            attachedEffects: visual?.AttachedEffects);
        log?.Invoke($"Prefab ready: {result.PrefabPath}");

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(result.PrefabPath);
        if (prefab != null)
        {
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance != null)
            {
                instance.name = prefab.name;
                Selection.activeObject = instance;
                log?.Invoke("Prefab instantiated into the current scene and selected.");
            }
        }

        return new ImportResult(result.PrefabPath);
    }
}

