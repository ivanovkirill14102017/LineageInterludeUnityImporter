using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static class CreatureAnimationImportUtility
{
    public static string[] GetAllSequenceNames(L2SkeletalCharacterAsset asset)
    {
        var sequences = asset.AnimationSequences ?? Array.Empty<L2SkeletalAnimationSequenceData>();
        return sequences
            .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name) && x.NumRawFrames > 0)
            .Select(x => x.Name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static float GetFrameTime(L2SkeletalAnimationSequenceData sequence, int frameIndex)
    {
        if (sequence.AnimRate > 0.0001f)
        {
            return frameIndex / sequence.AnimRate;
        }

        if (sequence.NumRawFrames <= 1)
        {
            return 0f;
        }

        return (sequence.TrackTime <= 0.0001f ? 1f : sequence.TrackTime) * (frameIndex / (float)(sequence.NumRawFrames - 1));
    }

    public static string BuildBonePath(L2SkeletalBoneData[] bones, int boneIndex)
    {
        var segments = new Stack<string>();
        var current = boneIndex;
        while (current >= 0 && current < bones.Length)
        {
            segments.Push(string.IsNullOrWhiteSpace(bones[current].Name) ? $"Bone_{current:000}" : bones[current].Name);
            current = bones[current].ParentIndex;
        }

        return $"Skeleton/{string.Join("/", segments)}";
    }

    public static void SetClipLoop(AnimationClip clip, bool enabled)
    {
        if (clip == null)
        {
            return;
        }

        var serializedObject = new SerializedObject(clip);
        var settings = serializedObject.FindProperty("m_AnimationClipSettings");
        if (settings == null)
        {
            return;
        }

        var loopTime = settings.FindPropertyRelative("m_LoopTime");
        if (loopTime != null)
        {
            loopTime.boolValue = enabled;
        }

        var loopBlend = settings.FindPropertyRelative("m_LoopBlend");
        if (loopBlend != null)
        {
            loopBlend.boolValue = enabled;
        }

        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

}
