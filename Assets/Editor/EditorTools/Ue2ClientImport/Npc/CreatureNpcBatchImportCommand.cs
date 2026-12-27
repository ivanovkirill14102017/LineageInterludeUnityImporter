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

public static class CreatureNpcBatchImportCommand
{
    public static void ImportByIdentifier()
    {
        var creatureId = GetArgumentValue("-creatureId");
        if (string.IsNullOrWhiteSpace(creatureId))
        {
            throw new InvalidOperationException("Missing required -creatureId argument for batch creature import.");
        }

        var clientRoot = ConstInfo.L2GameClientPath;
        var visual = new SceneCreatureVisualResolver().Resolve(clientRoot, creatureId);
        var resolved = visual == null
            ? CreatureMeshLocator.ResolveByIdentifier(clientRoot, creatureId, Debug.Log)
            : new CreatureMeshLocator.ResolvedCreaturePackage(
                visual.MeshResource.PackagePath,
                new SceneSkeletalMeshResolver().ResolveAssetNamed(visual.MeshResource.PackagePath, visual.MeshResource.ObjectName));
        var characterName = visual != null
            ? visual.MeshResource.ObjectName
            : string.IsNullOrWhiteSpace(creatureId)
            ? resolved.SharedAsset.MeshObjectName
            : CreatureIdentifierUtility.NormalizeCreatureIdentifier(creatureId);
        characterName = string.IsNullOrWhiteSpace(characterName)
            ? resolved.SharedAsset.MeshObjectName
            : characterName;

        var referenceText = ClientAssetPaths.BuildReferenceText(
            Path.GetFileNameWithoutExtension(resolved.PackagePath),
            resolved.SharedAsset.MeshObjectName ?? characterName,
            characterName);

        CreaturePrefabImportCoordinator.BuildFromResolvedAsset(
            clientRoot,
            resolved.SharedAsset,
            CreatureNpcImportBuilder.PrefabOutputRoot,
            CreatureNpcImportBuilder.AssetOutputRoot,
            referenceText,
            prefabNameSuffix: null,
            displayLabel: characterName,
            Debug.Log,
            attachedEffects: visual?.AttachedEffects);

        AssetDatabase.SaveAssets();
        Debug.Log($"[CreatureNpcBatchImportCommand] Imported '{characterName}'.");
    }

    private static string GetArgumentValue(string argumentName)
    {
        var arguments = Environment.GetCommandLineArgs();
        for (var i = 0; i < arguments.Length - 1; i++)
        {
            if (string.Equals(arguments[i], argumentName, StringComparison.OrdinalIgnoreCase))
            {
                return arguments[i + 1];
            }
        }

        return null;
    }
}

