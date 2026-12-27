using System;
using System.Linq;
using L2Viewer.SceneDomain.Models;
using L2Viewer.SceneDomain.Services;
using L2Viewer.SceneDomain.Services.CharacterServices;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class SkeletalAnimationPreview : MonoBehaviour
{
    public enum DiagnosticPoseMode
    {
        StaticMesh = 0,
        BindPose = 1,
        Animated = 2,
        AnimatedWithoutInterpolation = 3
    }

    public L2SkeletalCharacterAsset Asset;
    public Mesh SourceMesh;
    public DiagnosticPoseMode PoseMode = DiagnosticPoseMode.BindPose;
    public int SelectedAnimationIndex;
    public bool PlayOnEnable;
    public bool Loop = true;
    public bool PreviewInEditMode = true;
    public float PlaybackSpeed = 1f;
    public bool IsPlaying { get; private set; }
    public float PreviewTimeSeconds;
    public bool ShowMesh = true;
    public bool ShowSkeleton = true;
    public bool DrawBoneLabels;
    public float BoneMarkerSize = 0.03f;
    public float BoneAxisLength = 0.06f;
    public Color BoneColor = new Color(0.15f, 0.95f, 0.85f, 1f);
    public Color BoneAxisColor = new Color(1f, 0.75f, 0.2f, 1f);

    private SkeletalPreviewMesh _mesh;
    private ActorXSkeletalAnimationPreviewSession _session;
    private SkeletalPreviewSkeleton _skeleton;
    private SkeletalPreviewSkeleton Skeleton => _skeleton ??= new SkeletalPreviewSkeleton(transform);
    private double _lastEditorSampleTime;

    public string[] GetAnimationNames()
    {
        if (Asset == null || Asset.AnimationSequences == null || Asset.AnimationSequences.Length == 0)
        {
            return Array.Empty<string>();
        }

        return Asset.AnimationSequences
            .Select((x, i) => string.IsNullOrWhiteSpace(x.Name) ? $"Animation {i}" : x.Name)
            .ToArray();
    }

    public void SetSelectedAnimation(int index, bool resetTime)
    {
        SelectedAnimationIndex = Mathf.Clamp(index, 0, Math.Max(0, (Asset?.AnimationSequences?.Length ?? 1) - 1));
        if (resetTime)
        {
            PreviewTimeSeconds = 0f;
        }

        SampleNow();
    }

    public void SetPoseMode(DiagnosticPoseMode mode, bool stopPlayback)
    {
        PoseMode = mode;
        if (stopPlayback)
        {
            IsPlaying = false;
        }

        SampleNow();
    }

    public void SetVisibility(bool showMesh, bool showSkeleton)
    {
        ShowMesh = showMesh;
        ShowSkeleton = showSkeleton;
        RefreshPresentation();
    }

    public void PlaySelected()
    {
        IsPlaying = true;
        EnsureEditorTimeInitialized();
    }

    public void Pause()
    {
        IsPlaying = false;
    }

    public void SampleStaticMesh()
    {
        PreviewTimeSeconds = 0f;
        PoseMode = DiagnosticPoseMode.StaticMesh;
        IsPlaying = false;
        SampleNow();
    }

    public void SampleBindPose()
    {
        PreviewTimeSeconds = 0f;
        PoseMode = DiagnosticPoseMode.BindPose;
        IsPlaying = false;
        SampleNow();
    }

    public void SampleNow()
    {
        if (_mesh == null || !_mesh.IsReady || _session == null || Asset == null)
        {
            return;
        }

        var sample = SkeletalPreviewPoseSampler.Sample(
            _session, Asset, GetSelectedAnimation(), PoseMode, PreviewTimeSeconds, Loop);
        if (!Loop && sample.Finished) IsPlaying = false;
        ApplyMeshAndBones(sample.Mesh, sample.Frame);
    }

    public float GetSelectedAnimationDuration()
    {
        return SkeletalPreviewPoseSampler.Duration(GetSelectedAnimation());
    }

    private void OnEnable()
    {
        EnsureComponents();
        RebuildSession();
        RebuildRuntimeMesh();
        EnsureEditorTimeInitialized();
        if (PlayOnEnable && (PoseMode == DiagnosticPoseMode.Animated || PoseMode == DiagnosticPoseMode.AnimatedWithoutInterpolation))
        {
            IsPlaying = true;
        }

        RefreshPresentation();
        SampleNow();
    }

    private void OnDisable()
    {
        _mesh?.Release(SourceMesh);
        _skeleton?.Release();
    }

    private void OnValidate()
    {
        PlaybackSpeed = Mathf.Max(0f, PlaybackSpeed);
        SelectedAnimationIndex = Mathf.Max(0, SelectedAnimationIndex);
        BoneMarkerSize = Mathf.Max(0.001f, BoneMarkerSize);
        BoneAxisLength = Mathf.Max(0.001f, BoneAxisLength);
        EnsureComponents();
        RebuildSession();
        RebuildRuntimeMesh();
        RefreshPresentation();
        SampleNow();
    }

    private void Update()
    {
        if (Asset == null || _session == null)
        {
            return;
        }

        if (!Application.isPlaying && !PreviewInEditMode)
        {
            return;
        }

        if (IsPlaying && (PoseMode == DiagnosticPoseMode.Animated || PoseMode == DiagnosticPoseMode.AnimatedWithoutInterpolation))
        {
            var deltaSeconds = GetDeltaSeconds();
            if (deltaSeconds > 0f)
            {
                PreviewTimeSeconds += deltaSeconds * PlaybackSpeed;
            }
        }

        SampleNow();
    }

    private void OnDrawGizmos()
    {
        DrawSkeletonGizmos(false);
    }

    private void OnDrawGizmosSelected()
    {
        DrawSkeletonGizmos(true);
    }

    private void DrawSkeletonGizmos(bool selectedOnly)
    {
        _skeleton?.Draw(Asset, ShowSkeleton, DrawBoneLabels, selectedOnly, BoneMarkerSize, BoneAxisLength, BoneColor, BoneAxisColor);
    }

    private void EnsureComponents()
    {
        _mesh ??= new SkeletalPreviewMesh(GetComponent<MeshFilter>(), GetComponent<MeshRenderer>());
    }

    private void RebuildSession()
    {
        _session = null;
        if (Asset == null)
        {
            return;
        }

        try
        {
            _session = L2SceneSkeletalAssetBridge.CreateSession(Asset);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex, this);
        }
    }

    private bool IsPrefabAssetContext()
    {
#if UNITY_EDITOR
        return PrefabUtility.IsPartOfPrefabAsset(gameObject) || EditorUtility.IsPersistent(gameObject);
#else
        return false;
#endif
    }

    private void RefreshPresentation()
    {
        _mesh?.SetVisible(ShowMesh);
        _skeleton?.SetVisible(ShowSkeleton);
    }

    private void EnsureEditorTimeInitialized()
    {
#if UNITY_EDITOR
        _lastEditorSampleTime = EditorApplication.timeSinceStartup;
#endif
    }

    private float GetDeltaSeconds()
    {
        if (Application.isPlaying)
        {
            return Time.deltaTime;
        }

#if UNITY_EDITOR
        var now = EditorApplication.timeSinceStartup;
        if (_lastEditorSampleTime <= 0d)
        {
            _lastEditorSampleTime = now;
            return 0f;
        }

        var delta = (float)(now - _lastEditorSampleTime);
        _lastEditorSampleTime = now;
        return Mathf.Max(0f, delta);
#else
        return 0f;
#endif
    }

    private L2SkeletalAnimationSequenceData GetSelectedAnimation()
    {
        if (Asset == null || Asset.AnimationSequences == null || Asset.AnimationSequences.Length == 0)
        {
            return null;
        }

        if (SelectedAnimationIndex < 0 || SelectedAnimationIndex >= Asset.AnimationSequences.Length)
        {
            SelectedAnimationIndex = 0;
        }

        return Asset.AnimationSequences[SelectedAnimationIndex];
    }

    private void RebuildRuntimeMesh()
    {
        EnsureComponents();
        Skeleton.Rebuild(Asset);

        if (_session == null)
        {
            _mesh.Rebuild(null, SourceMesh, false);
            return;
        }

        var templateMesh = SourceMesh;
        if (templateMesh == null)
        {
            templateMesh = L2SceneSkeletalAssetBridge.BuildUnityMesh(
                _session.BuildBindPoseMesh(),
                $"{Asset?.CharacterName ?? "L2SkeletalCharacter"}_BindPose");
            SourceMesh = templateMesh;
        }

        _mesh.Rebuild(_session, templateMesh, IsPrefabAssetContext());
        RefreshPresentation();
    }

    private void ApplyMeshAndBones(L2Viewer.PackageCore.MeshData meshData, SkeletalDebugFrameSnapshot debugFrame)
    {
        if (_mesh == null || !_mesh.IsReady || meshData == null || debugFrame == null)
        {
            return;
        }

        _mesh.Apply(meshData);
        ApplyDebugFrame(debugFrame);
    }

    private void ApplyDebugFrame(SkeletalDebugFrameSnapshot debugFrame) => Skeleton.ApplyFrame(Asset, debugFrame);

}
