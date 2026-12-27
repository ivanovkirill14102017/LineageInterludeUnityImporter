using System;
using System.Collections.Generic;
using L2Viewer.SceneDomain.Models;
using UnityEditor;
using UnityEngine;

internal static class StaticMeshGeometryAssetBuilder
{
    internal static Dictionary<string, Mesh> BuildCollisionMeshAssets(
        IReadOnlyDictionary<string, SceneStaticMeshDefinition> meshDefinitions,
        string meshDir,
        string mapKey,
        MapImportExecutionContext context = null)
    {
        var meshCache = new Dictionary<string, Mesh>(StringComparer.OrdinalIgnoreCase);

        UnityAssetDatabaseUtility.RunAssetEditingBatch(() =>
        {
            foreach (var pair in meshDefinitions)
            {
                context?.ThrowIfCancellationRequested();
                var meshReference = pair.Key;
                var definition = pair.Value;
                if (definition.CollisionGeometry == null ||
                    definition.CollisionGeometry.Triangles == null ||
                    definition.CollisionGeometry.Triangles.Count == 0)
                {
                    continue;
                }

                var meshAssetPath = ClientAssetPaths.BuildClientPackageAssetPath(
                    ClientAssetPaths.ManagedStaticMeshCollidersRoot,
                    meshReference,
                    "SMC",
                    "asset",
                    $"{mapKey}/StaticMeshColliders");

                var mesh = LoadOrCreateMeshAsset(definition.CollisionGeometry, meshAssetPath);
                if (mesh == null || mesh.vertexCount == 0 || mesh.subMeshCount == 0)
                {
                    continue;
                }

                meshCache[meshReference] = mesh;
            }
        });

        return meshCache;
    }

    internal static Dictionary<string, Mesh> BuildMeshAssets(
        IReadOnlyDictionary<string, SceneStaticMeshDefinition> meshDefinitions,
        string meshDir,
        string mapKey,
        MapImportExecutionContext context = null)
    {
        var meshCache = new Dictionary<string, Mesh>(StringComparer.OrdinalIgnoreCase);

        UnityAssetDatabaseUtility.RunAssetEditingBatch(() =>
        {
            foreach (var pair in meshDefinitions)
            {
                context?.ThrowIfCancellationRequested();
                var meshReference = pair.Key;
                var definition = pair.Value;
                if (definition.RenderGeometry == null || definition.RenderGeometry.Triangles == null || definition.RenderGeometry.Triangles.Count == 0)
                {
                    continue;
                }

                var meshAssetPath = ClientAssetPaths.BuildClientPackageAssetPath(
                    meshDir,
                    meshReference,
                    "SM",
                    "asset",
                    $"{mapKey}/StaticMeshes");

                var mesh = LoadOrCreateMeshAsset(definition.RenderGeometry, meshAssetPath);
                if (mesh == null || mesh.vertexCount == 0 || mesh.subMeshCount == 0)
                {
                    continue;
                }

                meshCache[meshReference] = mesh;
            }
        });

        return meshCache;
    }

    private struct VertexKey : IEquatable<VertexKey>
    {
        public Vector3 Position;
        public Vector3 Normal;
        public Vector2 UV;

        public bool Equals(VertexKey other)
        {
            return Position == other.Position && Normal == other.Normal && UV == other.UV;
        }

        public override bool Equals(object obj) => obj is VertexKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = hash * 23 + Position.GetHashCode();
                hash = hash * 23 + Normal.GetHashCode();
                hash = hash * 23 + UV.GetHashCode();
                return hash;
            }
        }
    }

    private static Mesh LoadOrCreateMeshAsset(SceneTriangleMeshData meshData, string assetPath)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing != null)
        {
            return existing;
        }

        return CreateMeshAsset(meshData, assetPath);
    }

    private static Mesh CreateMeshAsset(SceneTriangleMeshData meshData, string assetPath)
    {
        var unityMesh = new Mesh
        {
            name = meshData.Name ?? "StaticMesh",
            indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
        };

        var subMeshIndices = new Dictionary<int, List<int>>();
        var materialIds = StaticMeshMaterialIndex.CollectMaterialIds(meshData);
        foreach (var materialId in materialIds)
        {
            subMeshIndices[materialId] = new List<int>();
        }

        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var vertexCache = new Dictionary<VertexKey, int>();

        int GetOrAddVertex(Vector3 pos, Vector3 norm, Vector2 uv)
        {
            var key = new VertexKey { Position = pos, Normal = norm, UV = uv };
            if (vertexCache.TryGetValue(key, out var index))
            {
                return index;
            }

            index = vertices.Count;
            vertices.Add(pos);
            normals.Add(norm);
            uvs.Add(uv);
            vertexCache[key] = index;
            return index;
        }

        foreach (var triangle in meshData.Triangles)
        {
            var indices = subMeshIndices[triangle.MaterialId];

            var pA = ConvertPosition(triangle.A.Position);
            var nA = ConvertPosition(triangle.A.Normal);
            var uvA = new Vector2(triangle.A.UV.X, 1.0f - triangle.A.UV.Y);
            indices.Add(GetOrAddVertex(pA, nA, uvA));

            var pC = ConvertPosition(triangle.C.Position);
            var nC = ConvertPosition(triangle.C.Normal);
            var uvC = new Vector2(triangle.C.UV.X, 1.0f - triangle.C.UV.Y);
            indices.Add(GetOrAddVertex(pC, nC, uvC));

            var pB = ConvertPosition(triangle.B.Position);
            var nB = ConvertPosition(triangle.B.Normal);
            var uvB = new Vector2(triangle.B.UV.X, 1.0f - triangle.B.UV.Y);
            indices.Add(GetOrAddVertex(pB, nB, uvB));
        }

        unityMesh.vertices = vertices.ToArray();
        unityMesh.normals = normals.ToArray();
        unityMesh.uv = uvs.ToArray();
        unityMesh.subMeshCount = materialIds.Count;

        for (var i = 0; i < materialIds.Count; i++)
        {
            unityMesh.SetTriangles(subMeshIndices[materialIds[i]].ToArray(), i);
        }

        unityMesh.RecalculateBounds();
        ClientAssetPaths.EnsureParentFolderExists(assetPath);
        AssetDatabase.CreateAsset(unityMesh, assetPath);
        return unityMesh;
    }

    private static Vector3 ConvertPosition(System.Numerics.Vector3 raw)
    {
        return new Vector3(raw.X * L2WorldScale.BakeUnrealToUnityScale, raw.Z * L2WorldScale.BakeUnrealToUnityScale, raw.Y * L2WorldScale.BakeUnrealToUnityScale);
    }}
