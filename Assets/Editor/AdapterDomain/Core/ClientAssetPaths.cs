using System;
using System.IO;
using System.Linq;
using UnityEditor;

public static class ClientAssetPaths
{
    public static string SharedPackagesRoot => $"{MapImportPaths.OutputRoot}/ClientPackages";
    public static string UnrealTexturesRoot => "Assets/L2Import_Textures";
    public static string UnrealMaterialsRoot => "Assets/L2Import_Materials";
    public static string UnrealMeshesRoot => "Assets/L2Import_Meshes";
    public static string UnrealAnimationsRoot => "Assets/L2Import_Animations";
    public static string SharedAnimationsRoot => UnrealAnimationsRoot;
    public static string SharedStaticMeshesRoot => UnrealMeshesRoot;
    public static string SharedSkeletalMeshesRoot => UnrealMeshesRoot;
    public static string SharedSkeletalCharactersRoot => $"{SharedPackagesRoot}/SkeletalCharacters";
    public static string ManagedStaticMeshPrefabsRoot => $"{MapImportPaths.OutputRoot}/Managed/StaticMeshPrefabs";
    public static string ManagedTerrainDetailPrefabsRoot => $"{MapImportPaths.OutputRoot}/Managed/TerrainDetailPrefabs";
    public static string ManagedTerrainTreePrefabsRoot => $"{MapImportPaths.OutputRoot}/Managed/TerrainTreePrefabs";
    public static string ManagedTerrainTreeMaterialsRoot => $"{MapImportPaths.OutputRoot}/Managed/TerrainTreeMaterials";
    public static string ManagedCreaturePrefabsRoot => $"{MapImportPaths.OutputRoot}/Managed/CreaturePrefabs";
    public static string ManagedPlayerCharacterPrefabsRoot => $"{MapImportPaths.OutputRoot}/Managed/PlayerCharacterPrefabs";
    public static string ManagedParticleMaterialsRoot => $"{MapImportPaths.OutputRoot}/Managed/ParticleMaterials";
    public static string ManagedSkeletalMeshAdaptationsRoot => $"{MapImportPaths.OutputRoot}/Managed/SkeletalMeshAdaptations";
    public static string ManagedSkeletalMaterialsRoot => $"{MapImportPaths.OutputRoot}/Managed/SkeletalMaterials";
    public static string ManagedParticleMeshesRoot => $"{MapImportPaths.OutputRoot}/Managed/ParticleMeshes";
    public static string ManagedStaticMeshCollidersRoot => $"{MapImportPaths.OutputRoot}/Managed/StaticMeshColliders";
    public static string ManagedStaticMeshMaterialsRoot => $"{MapImportPaths.OutputRoot}/Managed/StaticMeshMaterials";
    public static string ManagedFallbackMaterialsRoot => $"{MapImportPaths.OutputRoot}/Managed/FallbackMaterials";
    public static string SharedMaterialsRoot => UnrealMaterialsRoot;
    public static string SharedTexturesRoot => UnrealTexturesRoot;
    public static string SharedTerrainTexturesRoot => $"{SharedPackagesRoot}/Textures";
    public static string SharedTerrainLayersRoot => $"{SharedPackagesRoot}/TerrainLayers";

    public static void EnsureFolderExists(string assetPath)
    {
        if (string.IsNullOrWhiteSpace(assetPath)) 
            return;

        var normalized = assetPath.Replace('\\', '/');
        if (AssetDatabase.IsValidFolder(normalized))
        {
            return;
        }

        var relativePath = normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
            ? normalized.Substring("Assets/".Length)
            : normalized.Equals("Assets", StringComparison.OrdinalIgnoreCase)
                ? string.Empty
                : normalized;
        var absolutePath = Path.Combine(Directory.GetCurrentDirectory(), "Assets", relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(absolutePath))
        {
            Directory.CreateDirectory(absolutePath);
        }
    }

    public static void EnsureParentFolderExists(string assetPath)
    {
        var normalized = assetPath.Replace('\\', '/');
        var slashIndex = normalized.LastIndexOf('/');
        if (slashIndex <= 0)
        {
            return;
        }

        EnsureFolderExists(normalized.Substring(0, slashIndex));
    }

    public static string BuildClientPackageObjectRoot(string root, string packageName, string objectName, string fallbackCategory)
    {
        var normalizedRoot = root.Replace('\\', '/');
        var sanitizedPackage = SanitizePathSegment(packageName);
        var sanitizedObject = SanitizePathSegment(objectName);

        string directory;
        if (string.IsNullOrWhiteSpace(sanitizedPackage) && string.IsNullOrWhiteSpace(sanitizedObject))
        {
            directory = $"{normalizedRoot}/{fallbackCategory}";
        }
        else if (string.IsNullOrWhiteSpace(sanitizedPackage))
        {
            directory = $"{normalizedRoot}/{fallbackCategory}/{sanitizedObject}";
        }
        else if (string.IsNullOrWhiteSpace(sanitizedObject))
        {
            directory = $"{normalizedRoot}/{sanitizedPackage}";
        }
        else
        {
            directory = $"{normalizedRoot}/{sanitizedPackage}/{sanitizedObject}";
        }

        EnsureFolderExists(directory);
        return directory;
    }

    public static string BuildAssetPathInFolder(string folder, string prefix, string fileStem, string extension, string suffix = null)
    {
        var normalizedFolder = folder.Replace('\\', '/');
        var normalizedStem = SanitizePathSegment(fileStem);
        if (string.IsNullOrWhiteSpace(normalizedStem))
        {
            normalizedStem = prefix;
        }

        EnsureFolderExists(normalizedFolder);
        var suffixPart = string.IsNullOrWhiteSpace(suffix) ? string.Empty : $"_{SanitizePathSegment(suffix)}";
        return $"{normalizedFolder}/{prefix}_{normalizedStem}{suffixPart}.{extension.TrimStart('.')}";
    }

    public static string BuildClientPackageAssetPath(string root, string referenceText, string prefix, string extension, string fallbackCategory, string suffix = null)
    {
        var normalizedRoot = root.Replace('\\', '/');
        var parts = (referenceText ?? string.Empty)
            .Split(new[] { '.', '/', '\\', ':' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray();

        string fileStem;
        string directory = normalizedRoot;
        if (parts.Length == 0)
        {
            directory = $"{normalizedRoot}/{fallbackCategory}";
            fileStem = prefix;
        }
        else
        {
            if (parts.Length > 1)
            {
                directory = $"{normalizedRoot}/{string.Join("/", parts.Take(parts.Length - 1))}";
            }

            fileStem = parts[parts.Length - 1];
        }

        EnsureFolderExists(directory);
        var suffixPart = string.IsNullOrWhiteSpace(suffix) ? string.Empty : $"_{SanitizePathSegment(suffix)}";
        return $"{directory}/{prefix}_{fileStem}{suffixPart}.{extension.TrimStart('.')}";
    }

    public static string BuildReferenceText(string packageName, string objectName, string fallback = null)
    {
        if (!string.IsNullOrWhiteSpace(packageName) && !string.IsNullOrWhiteSpace(objectName))
        {
            return $"{packageName}.{objectName}";
        }

        if (!string.IsNullOrWhiteSpace(objectName))
        {
            return objectName;
        }

        if (!string.IsNullOrWhiteSpace(packageName))
        {
            return packageName;
        }

        return fallback ?? "ImportedAsset";
    }

    internal static string SanitizePathSegment(string value, string emptyValue = "")
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return emptyValue;
        }

        return ReplaceInvalidPathCharacters(value.Trim());
    }

    internal static string ReplaceInvalidPathCharacters(string value)
    {
        var sanitized = value.Replace('\\', '_').Replace('/', '_').Replace(':', '_');
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            sanitized = sanitized.Replace(invalidChar, '_');
        }

        return sanitized;
    }

}
