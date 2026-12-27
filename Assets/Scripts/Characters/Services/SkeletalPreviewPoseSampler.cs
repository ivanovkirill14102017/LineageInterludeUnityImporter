using System;
using L2Viewer.PackageCore;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services.CharacterServices;
using UnityEngine;

internal readonly struct SkeletalPreviewSample
{
    public SkeletalPreviewSample(MeshData mesh, SkeletalDebugFrameSnapshot frame, bool finished = false)
    {
        Mesh = mesh;
        Frame = frame;
        Finished = finished;
    }

    public MeshData Mesh { get; }
    public SkeletalDebugFrameSnapshot Frame { get; }
    public bool Finished { get; }
}

internal static class SkeletalPreviewPoseSampler
{
    public static SkeletalPreviewSample Sample(
        ActorXSkeletalAnimationPreviewSession session,
        L2SkeletalCharacterAsset asset,
        L2SkeletalAnimationSequenceData sequence,
        SkeletalAnimationPreview.DiagnosticPoseMode mode,
        float time,
        bool loop)
    {
        switch (mode)
        {
            case SkeletalAnimationPreview.DiagnosticPoseMode.StaticMesh:
                return new SkeletalPreviewSample(
                    L2SceneSkeletalAssetBridge.BuildRawMeshData(asset), session.CaptureBindPoseDebugFrame());
            case SkeletalAnimationPreview.DiagnosticPoseMode.BindPose:
                return BindPose(session);
            case SkeletalAnimationPreview.DiagnosticPoseMode.Animated:
                if (sequence == null) return BindPose(session);
                var mesh = session.BuildAnimatedMesh(sequence.Name, time, loop, out var finished);
                var frame = session.CaptureAnimatedDebugFrameAtElapsed(sequence.Name, time, loop);
                return new SkeletalPreviewSample(mesh, frame, finished);
            case SkeletalAnimationPreview.DiagnosticPoseMode.AnimatedWithoutInterpolation:
                if (sequence == null) return BindPose(session);
                var index = ComputeFrameIndex(sequence, time, loop);
                return new SkeletalPreviewSample(
                    session.BuildAnimatedMeshFrame(sequence.Name, index),
                    session.CaptureAnimatedDebugFrame(sequence.Name, index));
            default:
                throw new ArgumentOutOfRangeException(nameof(mode), mode, null);
        }
    }

    public static float Duration(L2SkeletalAnimationSequenceData sequence)
    {
        if (sequence == null) return 0f;
        return sequence.AnimRate > 0.0001f && sequence.NumRawFrames > 0
            ? sequence.NumRawFrames / sequence.AnimRate
            : Math.Max(0.001f, sequence.TrackTime);
    }

    private static SkeletalPreviewSample BindPose(ActorXSkeletalAnimationPreviewSession session) =>
        new SkeletalPreviewSample(session.BuildBindPoseMesh(), session.CaptureBindPoseDebugFrame());

    private static int ComputeFrameIndex(L2SkeletalAnimationSequenceData sequence, float elapsedSeconds, bool loop)
    {
        var duration = Duration(sequence);
        var localTime = loop
            ? (elapsedSeconds < 0f ? 0f : elapsedSeconds % duration)
            : Mathf.Min(Mathf.Max(0f, elapsedSeconds), duration);
        var index = sequence.AnimRate > 0.0001f
            ? Mathf.RoundToInt(localTime * sequence.AnimRate)
            : sequence.NumRawFrames <= 1 ? 0 : Mathf.RoundToInt(localTime / duration * (sequence.NumRawFrames - 1));
        return Mathf.Clamp(index, 0, Math.Max(0, sequence.NumRawFrames - 1));
    }
}
