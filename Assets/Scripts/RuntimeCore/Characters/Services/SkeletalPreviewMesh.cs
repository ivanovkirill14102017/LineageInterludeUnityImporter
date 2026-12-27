using L2Viewer.PackageCore;
using L2Viewer.SceneDomain.Services.CharacterServices;
using UnityEngine;

public sealed class SkeletalPreviewMesh
{
    private readonly MeshFilter _filter;
    private readonly MeshRenderer _renderer;
    private Mesh _runtimeMesh;

    public SkeletalPreviewMesh(MeshFilter filter, MeshRenderer renderer)
    {
        _filter = filter;
        _renderer = renderer;
    }

    public bool IsReady => _runtimeMesh != null;

    public void SetVisible(bool visible)
    {
        if (_renderer != null) _renderer.enabled = visible;
    }

    public void Rebuild(ActorXSkeletalAnimationPreviewSession session, Mesh sourceMesh, bool prefabAsset)
    {
        if (_filter == null) return;
        if (session == null)
        {
            Release(sourceMesh);
            _filter.sharedMesh = null;
            return;
        }

        if (prefabAsset)
        {
            Release(sourceMesh);
            _filter.sharedMesh = sourceMesh;
            return;
        }

        if (_runtimeMesh == null)
        {
            _runtimeMesh = Object.Instantiate(sourceMesh);
            _runtimeMesh.name = $"{sourceMesh.name}_Runtime";
        }
        else
        {
            L2SceneSkeletalAssetBridge.ApplyMeshData(_runtimeMesh, session.BuildBindPoseMesh());
        }

        _filter.sharedMesh = _runtimeMesh;
    }

    public void Apply(MeshData data)
    {
        if (_runtimeMesh != null && data != null)
            L2SceneSkeletalAssetBridge.ApplyMeshData(_runtimeMesh, data);
    }

    public void Release(Mesh sourceMesh)
    {
        if (_runtimeMesh == null) return;
        if (_filter != null && _filter.sharedMesh == _runtimeMesh)
            _filter.sharedMesh = sourceMesh;
        if (Application.isPlaying) Object.Destroy(_runtimeMesh);
        else Object.DestroyImmediate(_runtimeMesh);
        _runtimeMesh = null;
    }
}
