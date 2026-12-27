using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class MapSceneSelection
{
    public readonly struct MapSlot
    {
        public MapSlot(string scenePath, int gridX, int gridZ, Vector3 center, Vector3 size)
        {
            ScenePath = scenePath;
            GridX = gridX;
            GridZ = gridZ;
            Center = center;
            Size = size;
        }

        public string ScenePath { get; }
        public int GridX { get; }
        public int GridZ { get; }
        public Vector3 Center { get; }
        public Vector3 Size { get; }
    }

    public static bool ShouldStream(IReadOnlyList<MapSlot> slots, int ownIndex,
        Vector3 viewerPosition, int neighborRadius)
    {
        if (slots == null || slots.Count == 0 || ownIndex < 0 || ownIndex >= slots.Count)
            return false;
        var nearestIndex = 0;
        var nearestDistance = HorizontalDistanceSquared(slots[0], viewerPosition);
        for (var i = 1; i < slots.Count; i++)
        {
            var distance = HorizontalDistanceSquared(slots[i], viewerPosition);
            if (distance < nearestDistance)
            {
                nearestIndex = i;
                nearestDistance = distance;
            }
        }
        var own = slots[ownIndex];
        var nearest = slots[nearestIndex];
        return Mathf.Abs(ResolveGridX(own) - ResolveGridX(nearest)) <= neighborRadius &&
               Mathf.Abs(ResolveGridZ(own) - ResolveGridZ(nearest)) <= neighborRadius;
    }

    private static float HorizontalDistanceSquared(MapSlot scene, Vector3 position)
    {
        if (scene.Size.x <= 0f || scene.Size.z <= 0f)
            return float.PositiveInfinity;
        var dx = Mathf.Max(Mathf.Abs(position.x - scene.Center.x) - scene.Size.x * 0.5f, 0f);
        var dz = Mathf.Max(Mathf.Abs(position.z - scene.Center.z) - scene.Size.z * 0.5f, 0f);
        return dx * dx + dz * dz;
    }

    private static int ResolveGridX(MapSlot slot) =>
        TryParseGrid(slot.ScenePath, out var x, out _) ? x : slot.GridX;

    private static int ResolveGridZ(MapSlot slot) =>
        TryParseGrid(slot.ScenePath, out _, out var z) ? z : slot.GridZ;

    private static bool TryParseGrid(string scenePath, out int x, out int z)
    {
        x = 0;
        z = 0;
        if (string.IsNullOrWhiteSpace(scenePath))
            return false;
        var parts = Path.GetFileNameWithoutExtension(scenePath).Split('_');
        return parts.Length == 2 && int.TryParse(parts[0], out x) && int.TryParse(parts[1], out z);
    }
}
