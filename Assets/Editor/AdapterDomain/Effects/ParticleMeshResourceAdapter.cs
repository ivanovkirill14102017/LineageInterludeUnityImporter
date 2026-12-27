#nullable enable
using System;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using UnityEditor;
using UnityEngine;

internal static class ParticleMeshResourceAdapter
{
    private static string MeshEmitterOutputRoot => ClientAssetPaths.ManagedParticleMeshesRoot;

    internal static bool TryResolveMeshEmitterAsset(string? staticMeshReference, out Mesh? mesh, out Material?[] materials, out string resolvedAssetPath)
    {
        mesh = null;
        materials = Array.Empty<Material?>();
        resolvedAssetPath = string.Empty;

        if (string.IsNullOrWhiteSpace(staticMeshReference))
        {
            return false;
        }

        var prefabPath = ClientAssetPaths.BuildClientPackageAssetPath(
            ClientAssetPaths.ManagedStaticMeshPrefabsRoot,
            staticMeshReference,
            "PF",
            "prefab",
            "StaticMeshPrefabs");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab != null)
        {
            var meshFilter = prefab.GetComponentInChildren<MeshFilter>();
            var meshRenderer = prefab.GetComponentInChildren<MeshRenderer>();
            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                mesh = meshFilter.sharedMesh;
                materials = meshRenderer != null
                    ? meshRenderer.sharedMaterials.Cast<Material?>().ToArray()
                    : Array.Empty<Material?>();
                resolvedAssetPath = prefabPath;
                return true;
            }
        }

        var meshPath = ClientAssetPaths.BuildClientPackageAssetPath(
            ClientAssetPaths.SharedStaticMeshesRoot,
            staticMeshReference,
            "SM",
            "asset",
            "StaticMeshes");
        mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        resolvedAssetPath = meshPath;
        return mesh != null;
    }

    internal static Material CreateOrUpdateMeshEmitterMaterial(
        Material sourceMaterial,
        string staticMeshReference,
        int subMeshIndex,
        SceneParticleDrawStyle drawStyle,
        bool renderTwoSided,
        bool useMeshBlendMode, bool receiveShadows, bool suppressSpecular)
    {
        var materialReference = $"{staticMeshReference}_Submesh{subMeshIndex:D2}_Faces{(renderTwoSided ? "Both" : "Material")}_{(useMeshBlendMode ? "MeshBlend" : "ParticleBlend")}_Shadows{receiveShadows}_SuppressSpecular{suppressSpecular}";
        var materialPath = ParticleMaterialAdapter.BuildMaterialPath(materialReference, drawStyle);
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material != null)
            return material;
        material = new Material(sourceMaterial);

        if (!useMeshBlendMode)
            ParticleMaterialAdapter.ConfigureDrawStyle(material, drawStyle);
        if (suppressSpecular)
            ParticleMaterialAdapter.SuppressSpecular(material);
        ParticleMaterialAdapter.ApplyMeshFaces(material, renderTwoSided);
        ParticleMaterialAdapter.ApplyShadowPolicy(material, receiveShadows);
        material.enableInstancing = true;
        return UnityAssetDatabaseUtility.CreateAssetIfMissing(material, materialPath);
    }

    internal static Material ResolveMeshEmitterMaterial(Material?[] materials, int subMeshIndex, Material fallbackMaterial)
    {
        if (materials != null && subMeshIndex >= 0 && subMeshIndex < materials.Length && materials[subMeshIndex] != null)
        {
            return materials[subMeshIndex]!;
        }

        return materials?.FirstOrDefault(x => x != null) ?? fallbackMaterial;
    }

    internal static Mesh EnsureParticleEmitterMesh(Mesh sourceMesh, string staticMeshReference, int subMeshIndex, Action<string>? log)
    {
        if (sourceMesh.subMeshCount <= 1)
        {
            return sourceMesh;
        }

        var meshPath = ClientAssetPaths.BuildClientPackageAssetPath(
            MeshEmitterOutputRoot,
            staticMeshReference,
            "SME",
            "asset",
            "ParticleMeshEmitters",
            subMeshIndex.ToString("D2"));
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existing != null)
        {
            return existing;
        }

        var particleMesh = CreateSingleSubmeshParticleMesh(sourceMesh, subMeshIndex, $"SME_{sourceMesh.name}_{subMeshIndex:D2}");
        particleMesh = UnityAssetDatabaseUtility.CreateAssetIfMissing(particleMesh, meshPath);
        log?.Invoke($"[Particles] Created single-submesh particle mesh: {meshPath}");
        return particleMesh;
    }

    private static Mesh CreateSingleSubmeshParticleMesh(Mesh sourceMesh, int subMeshIndex, string name)
    {
        var mesh = new Mesh
        {
            name = name,
            indexFormat = sourceMesh.indexFormat,
            vertices = sourceMesh.vertices,
            normals = sourceMesh.normals,
            tangents = sourceMesh.tangents,
            colors = sourceMesh.colors,
            colors32 = sourceMesh.colors32,
            uv = sourceMesh.uv,
            uv2 = sourceMesh.uv2,
            uv3 = sourceMesh.uv3,
            uv4 = sourceMesh.uv4,
            bounds = sourceMesh.bounds
        };

        mesh.subMeshCount = 1;
        mesh.SetTriangles(sourceMesh.GetTriangles(subMeshIndex), 0, calculateBounds: false);
        mesh.RecalculateBounds();
        if (mesh.normals == null || mesh.normals.Length != mesh.vertexCount)
        {
            mesh.RecalculateNormals();
        }

        return mesh;
    }

}
