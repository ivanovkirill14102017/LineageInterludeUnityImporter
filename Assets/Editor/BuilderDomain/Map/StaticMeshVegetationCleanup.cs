using System;
using System.Collections.Generic;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using UnityEngine;

internal static class StaticMeshVegetationCleanup
{
    internal static void RemoveExistingTerrainVegetationFallback(
        GameObject parent,
        IReadOnlyList<SceneStaticMeshInstance> terrainTreeInstances,
        IReadOnlyList<SceneTerrainDecorationLayer> terrainDecorationTerrainLayers,
        Action<string> log)
    {
        var staticMeshRoot = FindExistingStaticMeshRoot(parent);
        if (staticMeshRoot == null)
        {
            return;
        }

        var removedTreeCount = RemoveChildrenByExactName(
            staticMeshRoot.transform,
            terrainTreeInstances?
                .Where(instance => instance != null && !string.IsNullOrWhiteSpace(instance.StableName))
                .Select(instance => instance.StableName));
        var removedDecorationCount = RemoveTerrainDecorationChildren(staticMeshRoot.transform, terrainDecorationTerrainLayers);

        if (removedTreeCount > 0 || removedDecorationCount > 0)
        {
            log?.Invoke($"[Terrain/Vegetation] Removed {removedTreeCount} terrain-tree fallback instances and {removedDecorationCount} terrain-decoration fallback instances from '{staticMeshRoot.name}'.");
        }
    }

    private static GameObject FindExistingStaticMeshRoot(GameObject parent)
    {
        if (parent == null)
        {
            return null;
        }

        if (parent.name.EndsWith("_StaticMeshes", StringComparison.OrdinalIgnoreCase))
        {
            return parent;
        }

        var root = parent.transform.root;
        if (root == null)
        {
            return null;
        }

        var expectedRoot = root.Find($"{root.name}_StaticMeshes");
        return expectedRoot != null ? expectedRoot.gameObject : null;
    }

    private static int RemoveChildrenByExactName(Transform parent, IEnumerable<string> names)
    {
        if (parent == null || names == null)
        {
            return 0;
        }

        var targets = new HashSet<string>(names.Where(name => !string.IsNullOrWhiteSpace(name)), StringComparer.Ordinal);
        if (targets.Count == 0)
        {
            return 0;
        }

        var toRemove = new List<GameObject>();
        foreach (Transform child in parent)
        {
            if (child != null && targets.Contains(child.name))
            {
                toRemove.Add(child.gameObject);
            }
        }

        for (var i = 0; i < toRemove.Count; i++)
        {
            UnityEngine.Object.DestroyImmediate(toRemove[i]);
        }

        return toRemove.Count;
    }

    private static int RemoveTerrainDecorationChildren(Transform staticMeshRoot, IReadOnlyList<SceneTerrainDecorationLayer> layers)
    {
        if (staticMeshRoot == null || layers == null || layers.Count == 0)
        {
            return 0;
        }

        var terrainDecorationRoot = staticMeshRoot.Find("TerrainDecorations");
        if (terrainDecorationRoot == null)
        {
            return 0;
        }

        var prefixes = layers
            .Where(layer => layer != null && !string.IsNullOrWhiteSpace(layer.TerrainActorName))
            .Select(layer => $"{layer.TerrainActorName}:Deco{layer.LayerIndex:D2}:")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (prefixes.Length == 0)
        {
            return 0;
        }

        var toRemove = new List<GameObject>();
        foreach (Transform child in terrainDecorationRoot)
        {
            if (child == null)
            {
                continue;
            }

            if (prefixes.Any(prefix => child.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                toRemove.Add(child.gameObject);
            }
        }

        for (var i = 0; i < toRemove.Count; i++)
        {
            UnityEngine.Object.DestroyImmediate(toRemove[i]);
        }

        if (terrainDecorationRoot.childCount == 0)
        {
            UnityEngine.Object.DestroyImmediate(terrainDecorationRoot.gameObject);
        }

        return toRemove.Count;
    }

}
