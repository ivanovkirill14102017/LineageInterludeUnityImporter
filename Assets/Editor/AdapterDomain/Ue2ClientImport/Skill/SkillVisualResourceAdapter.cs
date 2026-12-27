#nullable enable
using System;
using L2Viewer.SceneDomain.Models;
using UnityEngine;

internal static class SkillVisualResourceAdapter
{
    internal static SceneStaticMeshResourceReference? BuildStaticMeshResourceReference(SceneSkillVisualLayerData layer)
    {
        if (layer.StaticMeshResourceReference != null &&
            !string.IsNullOrWhiteSpace(layer.StaticMeshResourceReference.PackageName) &&
            !string.IsNullOrWhiteSpace(layer.StaticMeshResourceReference.ObjectName))
        {
            return new SceneStaticMeshResourceReference(layer.StaticMeshResourceReference.ResourceId);
        }

        if (!TrySplitReference(layer.StaticMeshReference, out var packageName, out var objectName))
        {
            return null;
        }

        return new SceneStaticMeshResourceReference(SceneResourceId.Create(packageName, objectName));
    }

    private static bool TrySplitReference(string? reference, out string packageName, out string objectName)
    {
        packageName = string.Empty;
        objectName = string.Empty;
        if (string.IsNullOrWhiteSpace(reference))
        {
            return false;
        }

        var normalized = reference!.Trim();
        var separatorIndex = normalized.LastIndexOf('.');
        if (separatorIndex <= 0 || separatorIndex >= normalized.Length - 1)
        {
            return false;
        }

        packageName = normalized.Substring(0, separatorIndex);
        objectName = normalized.Substring(separatorIndex + 1);
        return true;
    }

    internal sealed class SkillVisualDependencyContext
    {
        public static readonly SkillVisualDependencyContext Empty = new(null);
        public SkillVisualDependencyContext(ParticleResourceContext resources) => Resources = resources;
        public ParticleResourceContext Resources { get; }
    }
}
