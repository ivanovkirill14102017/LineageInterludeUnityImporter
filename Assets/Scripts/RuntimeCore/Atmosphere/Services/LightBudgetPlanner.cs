using System;
using System.Collections.Generic;
using UnityEngine;

public static class LightBudgetPlanner
{
    public readonly struct LightSlot
    {
        public LightSlot(Vector3 position, bool originalEnabled, LightShadows originalShadows)
        {
            Position = position;
            OriginalEnabled = originalEnabled;
            OriginalShadows = originalShadows;
        }
        public Vector3 Position { get; }
        public bool OriginalEnabled { get; }
        public LightShadows OriginalShadows { get; }
    }

    public readonly struct LightDecision
    {
        public LightDecision(bool enabled, LightShadows shadows)
        {
            Enabled = enabled;
            Shadows = shadows;
        }
        public bool Enabled { get; }
        public LightShadows Shadows { get; }
    }

    public static LightDecision[] Plan(IReadOnlyList<LightSlot> lights, Vector3 viewer,
        int activeLimit, int shadowLimit, float lightDistance, float shadowDistance)
    {
        if (lights == null) throw new ArgumentNullException(nameof(lights));
        var result = new LightDecision[lights.Count];
        var candidates = new List<(int Index, float Distance)>(lights.Count);
        var maxDistanceSquared = Mathf.Pow(Mathf.Max(0.01f, lightDistance), 2f);
        for (var i = 0; i < lights.Count; i++)
        {
            var deltaX = lights[i].Position.x - viewer.x;
            var deltaZ = lights[i].Position.z - viewer.z;
            var distance = deltaX * deltaX + deltaZ * deltaZ;
            if (distance <= maxDistanceSquared)
                candidates.Add((i, distance));
        }
        candidates.Sort((left, right) => left.Distance.CompareTo(right.Distance));
        var shadowDistanceSquared = Mathf.Pow(Mathf.Max(0.01f, shadowDistance), 2f);
        for (var i = 0; i < candidates.Count && i < Mathf.Max(0, activeLimit); i++)
        {
            var candidate = candidates[i];
            var slot = lights[candidate.Index];
            var shadows = i < Mathf.Max(0, shadowLimit) &&
                          candidate.Distance <= shadowDistanceSquared &&
                          slot.OriginalShadows != LightShadows.None
                ? slot.OriginalShadows : LightShadows.None;
            result[candidate.Index] = new LightDecision(slot.OriginalEnabled, shadows);
        }
        return result;
    }
}
