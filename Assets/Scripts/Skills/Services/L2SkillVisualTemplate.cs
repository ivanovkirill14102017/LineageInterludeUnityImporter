using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal static class L2SkillVisualTemplate
{
    public static Transform EnsureChild(Transform owner, Transform current, string name)
    {
        if (current != null)
            return current;
        var child = owner.Find(name);
        if (child != null)
            return child;
        child = new GameObject(name).transform;
        child.SetParent(owner, false);
        return child;
    }

    public static void Deactivate(L2SkillVisualStageBinding[] bindings)
    {
        foreach (var binding in bindings ?? Array.Empty<L2SkillVisualStageBinding>())
            if (binding?.StageRoot != null)
                binding.StageRoot.SetActive(false);
    }

    public static void Clear(Transform stageContainer)
    {
        if (stageContainer == null)
            return;
        for (var i = stageContainer.childCount - 1; i >= 0; i--)
            L2SkillVisualInstances.DestroyObject(stageContainer.GetChild(i).gameObject);
    }

    public static L2SkillVisualStageBinding[] ReadChildren(Transform root)
    {
        return root.Cast<Transform>()
            .Select(child =>
            {
                var source = child.GetComponent<L2SkillVisualStageSource>();
                if (source == null)
                    throw new InvalidOperationException($"Stage '{child.name}' has no L2SkillVisualStageSource metadata. Reimport the skill visual before rebuilding bindings.");
                return new L2SkillVisualStageBinding
                {
                    StageOrder = source.StageOrder,
                    StageName = source.ObjectName,
                    Role = L2SkillVisualStageBinding.ResolveRole(source.IsProjectile, source.Placement, source.ObjectName),
                    Placement = source.Placement,
                    StageRoot = child.gameObject
                };
            })
            .OrderBy(x => x.StageOrder)
            .ThenBy(x => x.StageName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static L2SkillVisualStageBinding[] ReadAsset(L2SkillVisualAsset skill)
    {
        return (skill.Stages ?? Array.Empty<L2SkillVisualStageData>())
            .OrderBy(x => x.StageOrder)
            .ThenBy(x => x.ObjectName, StringComparer.OrdinalIgnoreCase)
            .Select(x => new L2SkillVisualStageBinding
            {
                StageOrder = x.StageOrder,
                StageName = x.ObjectName ?? string.Empty,
                Role = L2SkillVisualStageBinding.ResolveRole(x.IsProjectile, x.Placement, x.ObjectName),
                Placement = x.Placement,
                StageRoot = null
            })
            .ToArray();
    }

    public static L2SkillVisualStageBinding[] CopyPrefab(
        L2SkillVisualController source,
        Transform castPoint,
        Transform targetPoint,
        Transform stageContainer)
    {
        CopyTransform(source.CastPoint, castPoint);
        CopyTransform(source.TargetPoint, targetPoint);

        var bindings = new List<L2SkillVisualStageBinding>();
        foreach (var binding in source.StageBindings ?? Array.Empty<L2SkillVisualStageBinding>())
        {
            GameObject stageRoot = null;
            if (binding?.StageRoot != null && stageContainer != null)
            {
                stageRoot = UnityEngine.Object.Instantiate(binding.StageRoot, stageContainer);
                stageRoot.name = binding.StageRoot.name;
                stageRoot.SetActive(false);
            }
            bindings.Add(new L2SkillVisualStageBinding
            {
                StageOrder = binding?.StageOrder ?? bindings.Count,
                StageName = binding?.StageName ?? (stageRoot != null ? stageRoot.name : string.Empty),
                Role = binding?.Role ?? L2SkillVisualStagePlaybackRole.Auto,
                Placement = binding?.Placement,
                StageRoot = stageRoot
            });
        }
        return bindings.ToArray();
    }

    private static void CopyTransform(Transform source, Transform destination)
    {
        if (source == null || destination == null)
            return;
        destination.localPosition = source.localPosition;
        destination.localRotation = source.localRotation;
        destination.localScale = source.localScale;
    }
}
