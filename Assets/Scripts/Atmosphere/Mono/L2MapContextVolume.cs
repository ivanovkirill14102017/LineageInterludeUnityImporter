using System;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class L2MapContextVolume : MonoBehaviour
{
    [Header("Context")]
    public L2MapAtmosphereContextAsset Context;
    public bool AutoConfigureContextCollider = true;

    [Header("Placement")]
    public bool AutoAlignToTerrainQuadrant = true;

    [Header("Debug")]
    public bool DrawGizmo = true;
    [SerializeField] private string mapKey;
    [SerializeField] private Vector3 boundsCenter;
    [SerializeField] private Vector3 boundsSize;

    private readonly MapContextEvaluator _evaluator = new MapContextEvaluator();
    private BoxCollider _boxCollider;

    public string MapKey { get { return Context != null ? Context.MapKey : mapKey; } }

    private void OnEnable()
    {
        RebuildCaches();
        AlignToTerrainQuadrant();
        EnsureContextColliderSetup();
    }

    private void OnValidate()
    {
        RebuildCaches();
        AlignToTerrainQuadrant();
        EnsureContextColliderSetup();
    }

    public void RefreshContext()
    {
        RebuildCaches();
        AlignToTerrainQuadrant();
        EnsureContextColliderSetup();
    }

    public void ClearConsumer(L2CameraAtmosphereProbe consumer)
    {
        if (consumer != null)
            _evaluator.ClearConsumer(consumer.GetInstanceID());
    }

    public bool ContainsWorldPosition(Vector3 worldPosition)
    {
        EnsureContextColliderSetup();
        return _boxCollider != null && _boxCollider.enabled && _boxCollider.bounds.Contains(worldPosition);
    }

    public bool TryEvaluate(L2CameraAtmosphereProbe consumer, Vector3 worldPosition,
        out MapContextEvaluation result)
    {
        result = default;
        return consumer != null && _evaluator.TryEvaluate(
            consumer.GetInstanceID(), ToEvaluationPosition(worldPosition),
            consumer.GetTransitionResetDistance(), consumer.OutdoorApproachDistance,
            consumer.IndoorDepthDistance, ComputeWorldScaleFactor(), out result);
    }

    private Vector3 ToEvaluationPosition(Vector3 worldPosition)
    {
        return transform.parent != null
            ? transform.parent.InverseTransformPoint(worldPosition)
            : transform.InverseTransformPoint(worldPosition);
    }

    public static bool TryFindContaining(Vector3 worldPosition, out L2MapContextVolume volume)
    {
        var volumes = Resources.FindObjectsOfTypeAll<L2MapContextVolume>();
        for (var i = 0; i < volumes.Length; i++)
        {
            var candidate = volumes[i];
            if (candidate == null || !candidate.isActiveAndEnabled)
            {
                continue;
            }

            if (!candidate.gameObject.scene.IsValid() || candidate.transform.parent == null)
            {
                continue;
            }

            // candidate.RefreshContext();
            if (candidate.ContainsWorldPosition(worldPosition))
            {
                volume = candidate;
                return true;
            }
        }

        volume = null;
        return false;
    }

    private void RebuildCaches()
    {
        _evaluator.SetContext(Context);
        mapKey = Context != null ? Context.MapKey : string.Empty;
        if (Context == null || Context.Zones == null)
        {
            boundsCenter = Vector3.zero;
            boundsSize = Vector3.zero;
            return;
        }
        boundsCenter = (Context.WorldBoundsMinUnity + Context.WorldBoundsMaxUnity) * 0.5f;
        boundsSize = Context.WorldBoundsMaxUnity - Context.WorldBoundsMinUnity;
    }

    private void EnsureContextColliderSetup()
    {
        if (!AutoConfigureContextCollider || Context == null)
        {
            return;
        }

        _boxCollider = GetComponent<BoxCollider>();
        if (_boxCollider == null)
        {
            _boxCollider = gameObject.AddComponent<BoxCollider>();
        }

        _boxCollider.isTrigger = true;
        _boxCollider.center = boundsCenter;
        _boxCollider.size = new Vector3(
            Mathf.Max(0.01f, Mathf.Abs(boundsSize.x)),
            Mathf.Max(0.01f, Mathf.Abs(boundsSize.y)),
            Mathf.Max(0.01f, Mathf.Abs(boundsSize.z)));
    }

    private void AlignToTerrainQuadrant()
    {
        if (!AutoAlignToTerrainQuadrant || Context == null || transform.parent == null)
        {
            return;
        }

        var terrain = FindSiblingTerrain();
        if (terrain == null || terrain.terrainData == null)
        {
            return;
        }

        var terrainSize = terrain.terrainData.size;
        var terrainWorldCenter = terrain.transform.position + new Vector3(terrainSize.x * 0.5f, 0f, terrainSize.z * 0.5f);
        var worldPosition = transform.position;
        worldPosition.x = terrainWorldCenter.x - boundsCenter.x;
        worldPosition.z = terrainWorldCenter.z - boundsCenter.z;

        if ((transform.position - worldPosition).sqrMagnitude > 0.000001f)
        {
            transform.position = worldPosition;
        }
    }

    private Terrain FindSiblingTerrain()
    {
        var mapRoot = transform.parent;
        if (mapRoot == null)
        {
            return null;
        }

        var expectedTerrainName = $"{mapRoot.name}_Terrain";
        var terrains = mapRoot.GetComponentsInChildren<Terrain>(true);
        for (var i = 0; i < terrains.Length; i++)
        {
            var terrain = terrains[i];
            if (terrain != null && terrain.name == expectedTerrainName)
            {
                return terrain;
            }
        }

        return terrains.Length > 0 ? terrains[0] : null;
    }

    private float ComputeWorldScaleFactor()
    {
        var scale = transform.lossyScale;
        var average = (Mathf.Abs(scale.x) + Mathf.Abs(scale.y) + Mathf.Abs(scale.z)) / 3f;
        return Mathf.Max(0.0001f, average);
    }

    private void OnDrawGizmosSelected()
    {
        if (!DrawGizmo || Context == null)
        {
            return;
        }

        EnsureContextColliderSetup();
        Gizmos.color = new Color(0.15f, 0.8f, 1f, 0.18f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(boundsCenter, _boxCollider != null ? _boxCollider.size : boundsSize);
        Gizmos.color = new Color(0.15f, 0.8f, 1f, 0.7f);
        Gizmos.DrawWireCube(boundsCenter, _boxCollider != null ? _boxCollider.size : boundsSize);
    }

}
