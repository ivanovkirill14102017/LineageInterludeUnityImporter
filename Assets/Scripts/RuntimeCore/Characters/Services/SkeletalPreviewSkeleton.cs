using System;
using L2Viewer.SceneDomain.Models;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using QuaternionN = System.Numerics.Quaternion;
using Vector3N = System.Numerics.Vector3;

public sealed class SkeletalPreviewSkeleton
{
    private static readonly Quaternion Basis = Quaternion.AngleAxis(-90f, Vector3.right);
    private static readonly Quaternion InverseBasis = Quaternion.Inverse(Basis);
    private readonly Transform _owner;
    private Transform _root;
    private Transform[] _bones = Array.Empty<Transform>();
    private Vector3[] _positions = Array.Empty<Vector3>();
    private Vector3[] _forwards = Array.Empty<Vector3>();

    public SkeletalPreviewSkeleton(Transform owner) => _owner = owner;

    public void SetVisible(bool visible)
    {
        if (_root == null) return;
        _root.localPosition = Vector3.zero;
        _root.localRotation = Quaternion.identity;
        _root.localScale = Vector3.one;
        _root.gameObject.SetActive(visible);
    }

    public void Release()
    {
        _bones = Array.Empty<Transform>();
        _positions = Array.Empty<Vector3>();
        _forwards = Array.Empty<Vector3>();
        if (_root == null) return;
        DestroyObject(_root.gameObject);
        _root = null;
    }

    public void Rebuild(L2SkeletalCharacterAsset asset)
    {
        var count = asset?.Bones?.Length ?? 0;
        if (count <= 0)
        {
            Release();
            return;
        }
        if (_positions.Length != count) _positions = new Vector3[count];
        if (_forwards.Length != count) _forwards = new Vector3[count];
        EnsureObjects(asset, count);
    }

    public void ApplyFrame(L2SkeletalCharacterAsset asset, SkeletalDebugFrameSnapshot frame)
    {
        Rebuild(asset);
        if (frame.Bones == null || frame.Bones.Count == 0) return;
        var count = Mathf.Min(frame.Bones.Count, _positions.Length);
        for (var i = 0; i < count; i++)
        {
            var bone = frame.Bones[i];
            var position = ToUnityPosition(bone.WorldLocation);
            var rotation = ToUnityRotation(bone.WorldRotation);
            if (_bones.Length > i && _bones[i] != null)
            {
                _bones[i].localPosition = position;
                _bones[i].localRotation = rotation;
                _bones[i].localScale = Vector3.one;
                _positions[i] = _bones[i].position;
                _forwards[i] = _bones[i].forward;
            }
            else
            {
                _positions[i] = _owner.TransformPoint(position);
                _forwards[i] = _owner.TransformDirection(rotation * Vector3.forward);
            }
        }
    }

    public void Draw(L2SkeletalCharacterAsset asset, bool visible, bool labels, bool selectedOnly,
        float markerSize, float axisLength, Color boneColor, Color axisColor)
    {
        if (!visible || _positions.Length == 0) return;
        Gizmos.color = boneColor;
        for (var i = 0; i < _positions.Length; i++)
        {
            var position = _positions[i];
            Gizmos.DrawSphere(position, markerSize);
            var parent = asset != null && asset.Bones != null && i < asset.Bones.Length
                ? asset.Bones[i].ParentIndex : -1;
            if (parent >= 0 && parent < _positions.Length)
                Gizmos.DrawLine(position, _positions[parent]);
            if (i < _forwards.Length && _forwards[i].sqrMagnitude > 0.000001f)
            {
                Gizmos.color = axisColor;
                Gizmos.DrawLine(position, position + _forwards[i].normalized * axisLength);
                Gizmos.color = boneColor;
            }
        }
#if UNITY_EDITOR
        if (!selectedOnly || !labels || asset?.Bones == null) return;
        var style = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = boneColor } };
        for (var i = 0; i < _positions.Length; i++)
            Handles.Label(_positions[i], i < asset.Bones.Length ? asset.Bones[i].Name : $"Bone {i}", style);
#endif
    }

    private void EnsureObjects(L2SkeletalCharacterAsset asset, int count)
    {
#if UNITY_EDITOR
        if (PrefabUtility.IsPartOfPrefabAsset(_owner.gameObject) || EditorUtility.IsPersistent(_owner.gameObject))
        {
            Release();
            return;
        }
#endif
        if (_root == null)
        {
            _root = _owner.Find("__SkeletalPreviewSkeleton");
            if (_root == null)
            {
                var rootObject = new GameObject("__SkeletalPreviewSkeleton");
                rootObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
                _root = rootObject.transform;
                _root.SetParent(_owner, false);
            }
        }
        if (_bones.Length == count) return;
        for (var i = _root.childCount - 1; i >= 0; i--)
            DestroyObject(_root.GetChild(i).gameObject);
        _bones = new Transform[count];
        for (var i = 0; i < count; i++)
        {
            var boneObject = new GameObject($"{i:000}_{asset.Bones[i].Name}");
            boneObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            _bones[i] = boneObject.transform;
            _bones[i].SetParent(_root, false);
        }
    }

    private static Quaternion ToUnityRotation(QuaternionN value)
    {
        var raw = new Quaternion(value.X, value.Y, value.Z, value.W);
        var rotation = Basis * raw * InverseBasis;
        var magnitude = Mathf.Sqrt(rotation.x * rotation.x + rotation.y * rotation.y +
                                   rotation.z * rotation.z + rotation.w * rotation.w);
        return magnitude <= 0.000001f ? Quaternion.identity
            : new Quaternion(rotation.x / magnitude, rotation.y / magnitude,
                rotation.z / magnitude, rotation.w / magnitude);
    }

    private static Vector3 ToUnityPosition(Vector3N value) => new Vector3(value.X, value.Z, -value.Y);

    private static void DestroyObject(GameObject target)
    {
        if (Application.isPlaying) UnityEngine.Object.Destroy(target);
        else UnityEngine.Object.DestroyImmediate(target);
    }
}
