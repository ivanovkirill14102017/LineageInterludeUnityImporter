using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class MapContextEvaluator
{
    private const float UnityToUnrealScale = 1f / L2WorldScale.BakeUnrealToUnityScale;

    private readonly Dictionary<int, ConsumerState> _consumers = new Dictionary<int, ConsumerState>();
    private readonly Dictionary<int, L2MapAtmosphereContextAsset.ZoneData> _zones =
        new Dictionary<int, L2MapAtmosphereContextAsset.ZoneData>();
    private L2MapAtmosphereContextAsset _context;

    public void SetContext(L2MapAtmosphereContextAsset context)
    {
        if (_context != context)
            _consumers.Clear();
        _context = context;
        _zones.Clear();
        if (context?.Zones == null)
            return;
        foreach (var zone in context.Zones)
            _zones[zone.ZoneNumber] = zone;
    }

    public void ClearConsumer(int consumerId) => _consumers.Remove(consumerId);

    public bool TryEvaluate(int consumerId, Vector3 localPosition, float resetDistance,
        float outdoorApproachDistance, float indoorDepthDistance, float worldScale,
        out MapContextEvaluation result)
    {
        result = default;
        if (_context?.Nodes == null || _context.Nodes.Length == 0)
            return false;

        var probe = Probe(ToUnrealPosition(localPosition), _context.Nodes);
        var hasZone = _zones.TryGetValue(probe.ZoneNumber, out var zone);
        var observedIndoor = hasZone && !zone.SunAffect;
        var sunShouldAffect = !hasZone || zone.SunAffect;
        if (IsForcedOutdoorZone(probe.ZoneNumber))
        {
            observedIndoor = false;
            sunShouldAffect = true;
        }

        _consumers.TryGetValue(consumerId, out var state);
        if (!state.HasPreviousProbePosition)
        {
            state.HasPreviousProbePosition = true;
            state.PreviousProbeLocalPosition = localPosition;
            state.PreviousZone = probe.ZoneNumber;
            state.PreviousObservedIndoor = observedIndoor;
            state.HasTransitionPoint = false;
        }
        else
        {
            var jumpDistance = Vector3.Distance(state.PreviousProbeLocalPosition, localPosition);
            if (jumpDistance >= resetDistance)
                state.HasTransitionPoint = false;
            else if (state.PreviousZone != probe.ZoneNumber || state.PreviousObservedIndoor != observedIndoor)
            {
                state.TransitionPointLocalPosition = FindTransitionPoint(
                    state.PreviousProbeLocalPosition, localPosition, state.PreviousZone, probe.ZoneNumber);
                state.HasTransitionPoint = true;
            }
        }

        var weight = ComputeIndoorWeight(state, localPosition, observedIndoor,
            outdoorApproachDistance, indoorDepthDistance, out var signedDepth);
        state.PreviousProbeLocalPosition = localPosition;
        state.PreviousZone = probe.ZoneNumber;
        state.PreviousObservedIndoor = observedIndoor;
        _consumers[consumerId] = state;

        result = new MapContextEvaluation
        {
            MapKey = _context.MapKey,
            ZoneNumber = probe.ZoneNumber,
            LeafIndex = probe.LeafIndex,
            CurrentZoneHasInfo = hasZone,
            DistanceFogEnabled = hasZone && zone.DistanceFogEnabled,
            HasDistanceFogEnd = hasZone && zone.HasDistanceFogEnd,
            ObservedIndoor = observedIndoor,
            IsIndoor = weight >= 0.5f,
            IndoorWeight = weight,
            SignedTransitionDepth = signedDepth,
            SunShouldAffect = sunShouldAffect,
            ZoneTag = hasZone ? zone.ZoneTag ?? string.Empty : string.Empty,
            MapAverageIndoorFogEnd = _context.MapAverageIndoorFogEnd,
            ActiveSourceFogEnd = ResolveActiveSourceFogEnd(hasZone, zone),
            WorldScaleFactor = worldScale,
            HasMapSunRotation = _context.HasSunRotation,
            MapSunEulerDegrees = _context.MapSunEulerDegrees,
            HasMapMoonRotation = _context.HasMoonRotation,
            MapMoonEulerDegrees = _context.MapMoonEulerDegrees
        };
        return true;
    }

    private float ResolveActiveSourceFogEnd(bool hasZone,
        L2MapAtmosphereContextAsset.ZoneData zone)
    {
        if (hasZone && zone.HasDistanceFogEnd && zone.DistanceFogEnd > 0f)
            return zone.DistanceFogEnd;
        if (_context.LevelDistanceFogEnd > 0f)
            return _context.LevelDistanceFogEnd;
        return _context.MapAverageIndoorFogEnd;
    }

    private bool IsForcedOutdoorZone(int zoneNumber)
    {
        if (_context.ForcedOutdoorZoneNumbers == null)
            return false;
        foreach (var forced in _context.ForcedOutdoorZoneNumbers)
            if (forced == zoneNumber) return true;
        return false;
    }

    private static float ComputeIndoorWeight(ConsumerState state, Vector3 position,
        bool indoor, float outdoorDistance, float indoorDistance, out float signedDepth)
    {
        if (!state.HasTransitionPoint)
        {
            signedDepth = indoor ? Mathf.Max(0.0001f, indoorDistance)
                : -Mathf.Max(0.0001f, outdoorDistance);
            return indoor ? 1f : 0f;
        }

        signedDepth = Vector3.Distance(position, state.TransitionPointLocalPosition);
        if (!indoor) signedDepth = -signedDepth;
        outdoorDistance = Mathf.Max(0.0001f, outdoorDistance);
        indoorDistance = Mathf.Max(0.0001f, indoorDistance);
        if (signedDepth <= 0f)
            return Mathf.SmoothStep(0f, 0.5f, Mathf.InverseLerp(-outdoorDistance, 0f, signedDepth));
        return Mathf.SmoothStep(0.5f, 1f, Mathf.InverseLerp(0f, indoorDistance, signedDepth));
    }

    private Vector3 FindTransitionPoint(Vector3 start, Vector3 end, int startZone, int endZone)
    {
        if (startZone == endZone)
            return end;
        for (var i = 0; i < 14; i++)
        {
            var mid = Vector3.Lerp(start, end, 0.5f);
            if (Probe(ToUnrealPosition(mid), _context.Nodes).ZoneNumber == startZone)
                start = mid;
            else
                end = mid;
        }
        return end;
    }

    private static ProbeResult Probe(Vector3 point, L2MapAtmosphereContextAsset.ProbeNodeData[] nodes)
    {
        var found = ProbeNodeRecursive(0, point, nodes, 0);
        return found ?? new ProbeResult(0, -1);
    }

    private static ProbeResult? ProbeNodeRecursive(int index, Vector3 point,
        L2MapAtmosphereContextAsset.ProbeNodeData[] nodes, int depth)
    {
        if (index < 0 || index >= nodes.Length || depth > nodes.Length * 2)
            return null;
        var node = nodes[index];
        var distance = Vector3.Dot(node.NormalUnreal, point) - node.PlaneWUnreal;
        if (Mathf.Abs(distance) <= 0.01f && node.PlaneNodeIndex >= 0)
        {
            var plane = ProbeNodeRecursive(node.PlaneNodeIndex, point, nodes, depth + 1);
            if (plane.HasValue) return plane.Value;
        }
        var front = distance >= 0f;
        var child = front ? node.FrontNodeIndex : node.BackNodeIndex;
        if (child >= 0)
        {
            var childResult = ProbeNodeRecursive(child, point, nodes, depth + 1);
            if (childResult.HasValue) return childResult.Value;
        }
        return front ? new ProbeResult(node.Zone1, node.LeafIndex1)
            : new ProbeResult(node.Zone0, node.LeafIndex0);
    }

    private static Vector3 ToUnrealPosition(Vector3 position) => new Vector3(
        position.x * UnityToUnrealScale,
        position.z * UnityToUnrealScale,
        position.y * UnityToUnrealScale);

    private struct ProbeResult
    {
        public ProbeResult(int zone, int leaf) { ZoneNumber = zone; LeafIndex = leaf; }
        public int ZoneNumber;
        public int LeafIndex;
    }

    private struct ConsumerState
    {
        public bool HasPreviousProbePosition;
        public Vector3 PreviousProbeLocalPosition;
        public int PreviousZone;
        public bool PreviousObservedIndoor;
        public bool HasTransitionPoint;
        public Vector3 TransitionPointLocalPosition;
    }
}
