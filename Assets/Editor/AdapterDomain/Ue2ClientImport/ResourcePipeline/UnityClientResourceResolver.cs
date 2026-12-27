using System;
using L2Viewer.PackageCore;
using L2Viewer.SceneDomain.Models;
using UnityEditor;
using UnityEngine;

internal sealed class UnityClientResourceResolver
{
    public Texture2D ResolveTexture(SceneResourceLocation source, TextureData data)
    {
        var path = ClientResourceAssetPath.Build(source, ClientAssetPaths.SharedTexturesRoot, "TEX", "png");
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path)
            ?? TextureAssetWriter.CreateTextureAsset(data, path, false);
    }

    public Material ResolveMaterial(SceneResourceLocation source, string variant, Func<Material> create)
    {
        var path = ClientResourceAssetPath.Build(source, ClientAssetPaths.SharedMaterialsRoot,
            "MAT", "mat", variant);
        return UnityAssetDatabaseUtility.CreateOrReplaceAsset(create(), path);
    }

    public Mesh ResolveMesh(SceneResourceLocation source, string variant, Func<Mesh> create)
    {
        var path = ClientResourceAssetPath.Build(source, ClientAssetPaths.UnrealMeshesRoot,
            "MESH", "asset", variant);
        return UnityAssetDatabaseUtility.CreateOrReplaceAsset(create(), path);
    }
}
