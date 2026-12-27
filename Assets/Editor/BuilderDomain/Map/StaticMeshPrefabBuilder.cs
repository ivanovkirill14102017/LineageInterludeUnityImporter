using System;
using System.Collections.Generic;
using System.IO;
using L2Viewer.SceneDomain.Models;
using UnityEditor;
using UnityEngine;

internal static class StaticMeshPrefabBuilder
{
    internal static Dictionary<string, StaticMeshPlacementAsset> BuildPlacementAssets(
        IReadOnlyDictionary<string, Mesh> meshCache,
        IReadOnlyDictionary<string, Mesh> collisionMeshCache,
        StaticMeshMaterialCatalog materialCatalog,
        string prefabDir,
        MapImportExecutionContext context = null)
    {
        var assetCache = new Dictionary<string, StaticMeshPlacementAsset>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in meshCache)
        {
            context?.ThrowIfCancellationRequested();
            var meshReference = pair.Key;
            var mesh = pair.Value;
            if (mesh == null || mesh.vertexCount == 0 || mesh.subMeshCount == 0)
            {
                continue;
            }

            var materials = StaticMeshRendererMaterialUtility.BuildRendererMaterials(meshReference, mesh, materialCatalog);
            if (materials == null || materials.Length == 0)
            {
                continue;
            }

            var prefabPath = ClientAssetPaths.BuildClientPackageAssetPath(
                prefabDir,
                meshReference,
                "PF",
                "prefab",
                "StaticMeshPrefabs");

            materialCatalog.FlipbooksByMeshReference.TryGetValue(meshReference, out var flipbooks);
            collisionMeshCache.TryGetValue(meshReference, out var collisionMesh);
            GameObject prefab = null;
            if (collisionMesh != null)
            {
                prefab = LoadOrCreatePrefab(prefabPath, mesh, materials, flipbooks, collisionMesh);
            }

            assetCache[meshReference] = new StaticMeshPlacementAsset(mesh, materials, flipbooks, prefab);
        }

        return assetCache;
    }

    private static GameObject LoadOrCreatePrefab(
        string prefabPath,
        Mesh mesh,
        Material[] materials,
        Texture2D[][] flipbooks,
        Mesh collisionMesh)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null)
        {
            return existing;
        }

        return CreatePrefab(prefabPath, mesh, materials, flipbooks, collisionMesh);
    }

    private static GameObject CreatePrefab(
        string prefabPath,
        Mesh mesh,
        Material[] materials,
        Texture2D[][] flipbooks,
        Mesh collisionMesh)
    {
        var prefabRoot = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
        try
        {
            prefabRoot.transform.localScale = Vector3.one;
            prefabRoot.isStatic = true;

            var geometryRoot = new GameObject("Geometry");
            geometryRoot.isStatic = true;
            geometryRoot.transform.SetParent(prefabRoot.transform, false);
            geometryRoot.transform.localPosition = Vector3.zero;
            geometryRoot.transform.localRotation = Quaternion.identity;
            geometryRoot.transform.localScale = Vector3.one;

            var filter = geometryRoot.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = geometryRoot.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            StaticMeshFlipbookUtility.ApplyFlipbooks(geometryRoot, renderer, flipbooks);

            if (collisionMesh != null)
            {
                var colliderRoot = new GameObject("Collider");
                colliderRoot.isStatic = true;
                colliderRoot.transform.SetParent(prefabRoot.transform, false);
                colliderRoot.transform.localPosition = Vector3.zero;
                colliderRoot.transform.localRotation = Quaternion.identity;
                colliderRoot.transform.localScale = Vector3.one;

                var collider = colliderRoot.AddComponent<MeshCollider>();
                collider.sharedMesh = collisionMesh;
            }

            ClientAssetPaths.EnsureParentFolderExists(prefabPath);
            var prefab = PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            return prefab;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(prefabRoot);
        }
    }

}
